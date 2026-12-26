#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Unity.Profiling;
using UnityEditor.Profiling;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.TestTools;

namespace ARLaserTag.Tests.PlayMode
{
    /// <summary>
    /// Đếm tải vẽ và bộ nhớ cấp phát của ván chơi trong Editor, để biết khi nào một thay đổi làm game nặng lên.
    /// Đây không phải hiệu năng trên điện thoại.
    /// </summary>
    [TestFixture]
    public class PerformanceTests : VersusPlayTestBase
    {
        private const int k_Frames = 90;

        // Gồm cả phần vẽ căn phòng giả lập, thứ không có trên điện thoại.
        private const int k_MaxDrawCalls = 80;
        private const int k_MaxTriangles = 60000;

        // Mọi script của dự án cộng lại, lấy trung vị: khung hình bình thường không được cấp phát gì.
        private const int k_MaxTypicalAllocation = 0;

        // Mỗi lần gửi, NGO đổi tên gói thành mảng byte (41 B); bắn liên tục thì khung hình nào cũng có một lần gửi.
        private const int k_PacketAllocation = 48;

        private RenderTexture _screen;

        [UnityTearDown]
        public IEnumerator ReleaseScreen()
        {
            Profiler.enabled = false;
            ProfilerDriver.enabled = false;
            ProfilerDriver.ClearAllFrames();
            DrawToScreen();
            UnityEngine.Object.Destroy(_screen);
            yield return null;
        }

        [UnityTest]
        [Timeout(180000)]
        public IEnumerator Match_StaysWithinRenderAndMemoryBudget()
        {
            var problems = new List<string>();
            yield return StartMatch();
            yield return WaitForCountdown();
            _screen = new RenderTexture(2400, 1080, 24);

            yield return Measure("Đứng yên giữa ván", problems, null);
            Finger.Press(_hud, "FireButton");
            yield return Measure("Đang bắn mục tiêu", problems, null);
            Finger.Release();

            yield return WaitForBoss();
            Finger.Press(_hud, "FireButton");
            yield return Measure("Đang bắn boss", problems, () => LookAt(_boss.Boss.Center));
            Finger.Release();
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [UnityTest]
        [Timeout(180000)]
        public IEnumerator FullRoom_StaysWithinRenderAndMemoryBudget()
        {
            var problems = new List<string>();
            yield return OpenGame();
            yield return CreateRoom();
            var guests = new[]
            {
                MakePlayer("An", k_InFront, 180f),
                MakePlayer("Bình", k_InFront + Vector3.left, 180f),
                MakePlayer("Chi", k_InFront + Vector3.right, 180f),
            };
            foreach (TestPlayer guest in guests) yield return JoinApp(guest);
            yield return CalibrateFromLobby();
            foreach (TestPlayer guest in guests) yield return MakeReady(guest);
            yield return StartVersus();
            yield return WaitUntilOrFail(() => Other(1) != null && Other(2) != null && Other(3) != null, 3f, "Phải thấy cả ba người");
            _screen = new RenderTexture(2400, 1080, 24);
            yield return Measure("Phòng đủ bốn người", problems, null);
            Finger.Press(_hud, "FireButton");
            yield return Measure("Đang bắn người khác", problems, null, k_PacketAllocation);
            Finger.Release();
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        // Batchmode không tự vẽ camera, nên phải gọi Render và cho cả giao diện vẽ vào một ảnh cỡ điện thoại.
        private void DrawToTexture()
        {
            Camera camera = Camera.main;
            camera.targetTexture = _screen;
            foreach (Canvas canvas in RootCanvases())
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = camera.nearClipPlane * 1.5f;
            }
        }

        // Nút bấm chỉ nhận chạm đúng chỗ khi giao diện nằm trên màn hình.
        private static void DrawToScreen()
        {
            if (Camera.main != null) Camera.main.targetTexture = null;
            foreach (Canvas canvas in RootCanvases()) canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        }

        private static IEnumerable<Canvas> RootCanvases() =>
            UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.isRootCanvas);

        private IEnumerator Measure(string title, List<string> problems, Func<IEnumerator> everyFrame,
            int maxTypicalAllocation = k_MaxTypicalAllocation)
        {
            using ProfilerRecorder drawCalls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count", k_Frames);
            using ProfilerRecorder passes = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count", k_Frames);
            using ProfilerRecorder triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count", k_Frames);
            DrawToTexture();
            yield return null;
            ProfilerDriver.ClearAllFrames();
            ProfilerDriver.enabled = true;
            Profiler.enabled = true;
            for (int frame = 0; frame < k_Frames; frame++)
            {
                if (everyFrame != null) yield return everyFrame();
                else yield return null;
                Camera.main.Render();
            }
            Profiler.enabled = false;
            DrawToScreen();
            yield return null;

            var perFrame = new List<long>();
            var byScript = new Dictionary<string, long>();
            for (int frame = ProfilerDriver.firstFrameIndex + 1; frame <= ProfilerDriver.lastFrameIndex; frame++)
                perFrame.Add(AllocatedByGame(frame, byScript));
            ProfilerDriver.enabled = false;

            long typical = Median(perFrame), maxCalls = Max(drawCalls), maxTriangles = Max(triangles);
            var report = new StringBuilder($"[ARLT] Số đo trong Editor, {title}: trung vị {Median(Values(drawCalls))}, tối đa {maxCalls} draw call, {Max(passes)} SetPass, " +
                $"{maxTriangles} tam giác; script cấp phát trung vị {typical} B, tối đa {perFrame.Max()} B trong {perFrame.Count} khung hình.");
            foreach (KeyValuePair<string, long> script in byScript.OrderByDescending(s => s.Value))
                report.Append($"\n    {script.Value} B: {script.Key}");
            Debug.Log(report.ToString());

            Assert.Greater(maxTriangles, 1000, "[ARLT] Camera chưa vẽ nên số đo không có nghĩa.");
            if (maxCalls > k_MaxDrawCalls) problems.Add($"{title}: {maxCalls} draw call");
            if (maxTriangles > k_MaxTriangles) problems.Add($"{title}: {maxTriangles} tam giác");
            if (typical > maxTypicalAllocation) problems.Add($"{title}: script cấp phát {typical} B mỗi khung hình");
        }

        // Bộ mô phỏng AR và test runner cấp phát nhiều, nên chỉ tính phần nằm trong script của dự án.
        private static long AllocatedByGame(int frame, Dictionary<string, long> byScript)
        {
            using RawFrameDataView view = ProfilerDriver.GetRawFrameDataView(frame, 0);
            if (!view.valid) return 0;
            int allocation = view.GetMarkerId("GC.Alloc");
            long total = 0;
            var open = new Stack<(int End, string Script)>();
            for (int i = 0; i < view.sampleCount; i++)
            {
                while (open.Count > 0 && i > open.Peek().End) open.Pop();
                string script = open.Count > 0 ? open.Peek().Script : null;
                if (view.GetSampleMarkerId(i) == allocation)
                {
                    if (script == null) continue;
                    long bytes = view.GetSampleMetadataAsLong(i, 0);
                    total += bytes;
                    byScript[script] = byScript.TryGetValue(script, out long sum) ? sum + bytes : bytes;
                    continue;
                }
                string name = view.GetSampleName(i);
                if (name.Contains("ARLaserTag.") && !name.Contains("ARLaserTag.Tests")) script = name;
                open.Push((i + view.GetSampleChildrenCountRecursive(i), script));
            }
            return total;
        }

        private static List<long> Values(ProfilerRecorder recorder) =>
            Enumerable.Range(0, recorder.Count).Select(i => recorder.GetSample(i).Value).ToList();

        private static long Max(ProfilerRecorder recorder) => Values(recorder).Max();


        private static long Median(List<long> values) => values.OrderBy(v => v).ElementAt(values.Count / 2);
    }
}
#endif
