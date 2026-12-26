using System;
using System.Collections;
using System.IO;
using System.Linq;
using ARLaserTag.Bootstrap;
using ARLaserTag.Core;
using ARLaserTag.Multiplayer;
using ARLaserTag.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ARLaserTag.Tests.PlayMode
{
    /// <summary>
    /// Một trận giữa nhiều bản game chạy trong các tiến trình riêng trên cùng máy tính.
    /// Chỉ chạy khi được gọi đích danh, mỗi tiến trình nhận vai qua biến môi trường (xem TEST_PLAN.md).
    /// </summary>
    [TestFixture]
    [Explicit("Cần nhiều tiến trình Unity chạy cùng lúc.")]
    public class MultiProcessTests : VersusPlayTestBase
    {
        private const float k_OrbitRadius = 1.2f;
        private const float k_OrbitSpeed = 0.6f;
        private const float k_WalkSeconds = 6f;
        private const float k_MaxAverageErrorMeters = 0.15f;

        private string _folder;
        private int _index;
        private int _count;
        private RoomMode _mode;
        private string _savedSurvival;

        [UnityTearDown]
        public IEnumerator RestoreSurvival()
        {
            if (_savedSurvival != null) JsonUtility.FromJsonOverwrite(_savedSurvival, _settings.Survival);
            yield break;
        }

        [UnityTest]
        [Timeout(280000)]
        public IEnumerator SeparateProcesses_PlayOneMatch_AndAgreeOnEverything()
        {
            _folder = Variable("ARLT_VERSUS_FOLDER");
            _index = int.Parse(Variable("ARLT_VERSUS_INDEX"));
            _count = int.Parse(Variable("ARLT_VERSUS_COUNT"));
            string mode = Environment.GetEnvironmentVariable("ARLT_VERSUS_MODE");
            _mode = string.IsNullOrEmpty(mode) ? RoomMode.FreeForAll : (RoomMode)Enum.Parse(typeof(RoomMode), mode);
            yield return OpenGame();
            // Ít robot, bắn dày nhưng nhẹ để trận ngắn mà vẫn có người trúng cầu năng lượng.
            _savedSurvival = JsonUtility.ToJson(_settings.Survival);
            JsonUtility.FromJsonOverwrite("{\"_firstWaveCount\":2,\"_countPerWave\":0.5,\"_breakSeconds\":2,\"_spawnSeconds\":0.4," +
                "\"_firstShotSeconds\":0.5,\"_orbDamage\":5}", _settings.Survival);
            JsonUtility.FromJsonOverwrite($"{{\"_gamePort\":{Variable("ARLT_VERSUS_PORT")}}}", _settings);
            LogAssert.ignoreFailingMessages = true;

            if (_index == 0)
            {
                yield return CreateRoom(_mode, create =>
                {
                    if (_mode == RoomMode.Survival) Finger.Tap(create.Waves.Buttons[0].transform);
                });
                Tell("room", "");
            }
            else
            {
                yield return WaitUntilOrFail(() => Told("room", 0), 120f, "Chủ phòng phải mở phòng");
                yield return MenuDriver.TapTo("VersusButton", "JoinRoom");
                ((JoinRoomScreen)MenuDriver.Menu.Current).CodeInput.text = "127.0.0.1";
                yield return null;
                MenuDriver.Tap("JoinButton");
                yield return WaitUntilOrFail(() => MenuDriver.Screen == "Lobby", 10f, "Phải vào được phòng chờ");
                yield return null;
            }

            // Mỗi máy đặt marker một kiểu nên có một hệ tọa độ AR riêng, như điện thoại thật.
            float turn = 50f * _index;
            yield return CalibrateFromLobby(() =>
            {
                Transform marker = FindSimulatedMarker("Marker A").transform;
                marker.Rotate(Vector3.up, turn, Space.World);
                marker.position += new Vector3(0.12f * _index, 0f, -0.08f * _index);
            });
            Assert.AreEqual(k_MarkerAYaw + turn, _view.ArenaRoot.eulerAngles.y, 1f, "[ARLT] Gốc sân phải theo marker của máy này.");

            if (_index == 0)
            {
                yield return WaitUntilOrFail(() => App.State.Players.Count == _count && App.State.CanStart, 120f,
                    "Mọi người phải vào phòng và sẵn sàng");
                yield return null;
                MenuDriver.Tap("StartButton");
            }
            else
            {
                MenuDriver.Tap("ReadyButton");
                yield return WaitUntilOrFail(() => App.State.Phase == RoomPhase.Countdown, 120f, "Chủ phòng phải bắt đầu trận");
            }
            yield return WaitUntilPlaying();

            yield return WalkAndCompare();
            yield return Fight();

            Assert.AreEqual("RoomResult", MenuDriver.Screen);
            string table = $"{_mode}, đội thắng {App.State.WinningTeam}, đợt đã qua {App.State.WavesCleared}\n" +
                string.Join("\n", App.State.Players.OrderBy(p => p.Slot)
                    .Select(p => $"{p.Slot} {p.Name}: đội {p.Team}, hạ {p.Kills}, bị hạ {p.Deaths}"));
            Tell("result", table);
            yield return WaitUntilOrFail(() => Enumerable.Range(0, _count).All(i => Told("result", i)), 20f,
                "Mọi máy phải có kết quả");
            for (int i = 0; i < _count; i++) Assert.AreEqual(table, File.ReadAllText(Path("result", i)), "[ARLT] Bảng điểm các máy phải giống nhau.");
            AssertScores();
            Debug.Log($"[ARLT] Số đo: máy {_index} vị trí {App.Slot}\n{table}");

            if (_index == 0)
            {
                yield return MenuDriver.TapTo("LobbyButton", "RoomResult");
            }
            yield return WaitUntilOrFail(() => MenuDriver.Screen == "Lobby", 20f, "Phải cùng về phòng chờ");
            Tell("done", "");
            // Chủ phòng rời sau cùng để không làm khách bị đứt giữa chừng.
            yield return WaitUntilOrFail(() => Enumerable.Range(0, _count).All(i => Told("done", i)), 20f, "Mọi máy phải về phòng chờ");
            yield return new WaitForSecondsRealtime(_index == 0 ? 1f : 0f);
        }

        private void AssertScores()
        {
            if (_mode == RoomMode.Survival)
            {
                Assert.AreEqual(5, App.State.WavesCleared, "[ARLT] Cả đội phải vượt qua năm đợt.");
                return;
            }
            Assert.AreEqual(k_KillLimit, _mode == RoomMode.Teams
                ? App.State.TeamScore(App.State.WinningTeam)
                : App.State.Players.Max(p => p.Kills));
            Assert.AreEqual(App.State.Players.Sum(p => p.Kills), App.State.Players.Sum(p => p.Deaths));
        }

        // Mọi người đi vòng tròn theo giờ chung của phòng, nên máy nào cũng tính được người khác phải ở đâu.
        private Vector3 PathOf(int slot, double hostTime)
        {
            float angle = slot * 2f * Mathf.PI / _count + (float)(hostTime * k_OrbitSpeed % (2.0 * Math.PI));
            return new Vector3(Mathf.Cos(angle) * k_OrbitRadius, 1.5f, 2.5f + Mathf.Sin(angle) * k_OrbitRadius);
        }

        private IEnumerator Walk(Vector3 lookAtWorld)
        {
            Vector3 eye = _view.ArenaRoot.TransformPoint(PathOf(App.Slot, App.HostTime(NetSession.Now)));
            yield return SetCameraWorldPose(eye, Quaternion.LookRotation(lookAtWorld - eye));
        }

        private IEnumerator WalkAndCompare()
        {
            Vector3 middle = _view.ArenaRoot.TransformPoint(new Vector3(0f, 1.3f, 2.5f));
            float until = Time.realtimeSinceStartup + 1f + k_WalkSeconds, from = until - k_WalkSeconds;
            double sum = 0;
            float worst = 0f;
            int samples = 0;
            while (Time.realtimeSinceStartup < until)
            {
                yield return Walk(middle);
                if (Time.realtimeSinceStartup < from) continue;
                double now = NetSession.Now;
                foreach (RoomPlayer player in App.State.Players)
                {
                    if (player.Slot == App.Slot) continue;
                    Assert.IsTrue(App.TryGetPose(player.Slot, now, out Pose seen), $"[ARLT] Phải thấy người ở vị trí {player.Slot}.");
                    float error = Vector3.Distance(seen.position, PathOf(player.Slot, App.ViewTime(now)));
                    sum += error;
                    worst = Mathf.Max(worst, error);
                    samples++;
                }
            }
            Debug.Log($"[ARLT] Số đo: máy {_index} thấy người khác lệch trung bình {sum / samples:F3} m, nhiều nhất {worst:F3} m, " +
                $"{samples} mẫu, ping {_room.Session.PingMilliseconds} ms.");
            Assert.Less(sum / samples, k_MaxAverageErrorMeters);
        }

        private IEnumerator Fight()
        {
            float start = Time.realtimeSinceStartup;
            Finger.Press(_hud, "FireButton");
            while (App.State.Phase == RoomPhase.Playing)
            {
                Assert.Less(Time.realtimeSinceStartup - start, 120f, "[ARLT] Trận phải kết thúc.");
                Vector3 aim = _view.ArenaRoot.TransformPoint(new Vector3(0f, 1.3f, 2.5f));
                yield return Walk(FindAim() ?? aim);
            }
            Finger.Release();
            yield return null;
        }

        private Vector3? FindAim()
        {
            if (_mode == RoomMode.Survival)
            {
                // Mỗi người một robot, để máy nào cũng phải tự hạ được.
                for (int i = 0; i < App.Enemies.Count; i++)
                {
                    SurvivalEnemy body = _versus.Survival.BodyOf(App.Enemies[(App.Slot + i) % App.Enemies.Count].Id);
                    if (body != null) return body.transform.position;
                }
                return null;
            }
            for (int step = 1; step < _count; step++)
            {
                int slot = (App.Slot + step) % _count;
                RemotePlayer other = Other(slot);
                if (other == null || App.State.AreAllies(App.Me, App.State.Find(slot))) continue;
                return other.Center;
            }
            return null;
        }

        private static string Variable(string name)
        {
            string value = Environment.GetEnvironmentVariable(name);
            Assert.IsNotEmpty(value, $"[ARLT] Thiếu biến môi trường {name}.");
            return value;
        }

        // Các tiến trình báo nhau đã xong bước nào bằng tệp trong một thư mục chung.
        private string Path(string step, int index) => System.IO.Path.Combine(_folder, $"{step}{index}.txt");

        private bool Told(string step, int index) => File.Exists(Path(step, index));

        private void Tell(string step, string text)
        {
            string path = Path(step, _index);
            File.WriteAllText(path + ".tmp", text);
            File.Move(path + ".tmp", path);
        }
    }
}
