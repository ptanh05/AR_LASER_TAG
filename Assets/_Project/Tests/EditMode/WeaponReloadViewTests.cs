using System.Collections.Generic;
using ARLaserTag.Weapons;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ARLaserTag.Tests.EditMode
{
    /// <summary>
    /// Kiểm tra rằng khi nạp đạn (tilt cao nhất), không có đỉnh lưới nào của súng
    /// che vùng tâm ngắm trên màn hình, với cả tỉ lệ 16:9 lẫn 20:9.
    /// </summary>
    [TestFixture]
    public class WeaponReloadViewTests
    {
        // Góc nhìn dọc (độ); camera AR phone thường 65–75°.
        private const float k_FovY = 70f;

        // Bán kính vùng loại trừ tính theo viewport [0,1]×[0,1], đo từ tâm (0.5, 0.5).
        // Tâm ngắm rộng ~38 canvas px trên canvas 1080 px; ở đây dùng 0.08 (thoáng hơn).
        private const float k_CrosshairRadius = 0.08f;

        private static readonly float[] s_Aspects = { 16f / 9f, 20f / 9f };

        private static WeaponSettings LoadSettings() =>
            AssetDatabase.LoadAssetAtPath<WeaponSettings>(
                "Assets/_Project/ScriptableObjects/WeaponSettings.asset");

        // Sinh test-case từ danh sách súng × tỉ lệ màn hình.
        public static IEnumerable<TestCaseData> Cases()
        {
            WeaponSettings settings = LoadSettings();
            foreach (WeaponDefinition weapon in settings.Weapons)
                foreach (float aspect in s_Aspects)
                    yield return new TestCaseData(weapon.Id, aspect)
                        .SetName($"{weapon.Id} @ {aspect:F2}");
        }

        [TestCaseSource(nameof(Cases))]
        public void AtPeakReload_NoBulkCoversCenter(string weaponId, float aspect)
        {
            WeaponSettings settings = LoadSettings();
            WeaponPresentation pres = null;
            foreach (WeaponDefinition w in settings.Weapons)
                if (w.Id == weaponId) { pres = w.Presentation; break; }
            Assert.IsNotNull(pres, $"Súng '{weaponId}' không có trong WeaponSettings.");

            // Dựng camera tạm.
            var camGo = new GameObject("_TestCam");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = k_FovY;
            cam.aspect = aspect;
            cam.nearClipPlane = 0.01f;
            camGo.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

            // Dựng súng là con của camera tại tư thế nạp đạn cao nhất (tilt = 1).
            Vector3 pos = pres.HoldPosition;
            Vector3 angles = pres.HoldAngles + settings.ReloadAngles; // tilt = 1
            var weaponGo = Object.Instantiate(pres.ViewPrefab.gameObject, camGo.transform);
            weaponGo.transform.SetLocalPositionAndRotation(pos, Quaternion.Euler(angles));

            int offenders = 0;
            string firstOffender = "";
            foreach (MeshFilter mf in weaponGo.GetComponentsInChildren<MeshFilter>(true))
            {
                Vector3[] verts = mf.sharedMesh.vertices;
                for (int i = 0; i < verts.Length; i++)
                {
                    Vector3 world = mf.transform.TransformPoint(verts[i]);
                    Vector3 vp = cam.WorldToViewportPoint(world);
                    if (vp.z <= 0f) continue; // sau lưng camera
                    float dx = vp.x - 0.5f;
                    float dy = vp.y - 0.5f;
                    if (dx * dx + dy * dy < k_CrosshairRadius * k_CrosshairRadius)
                    {
                        if (offenders == 0)
                            firstOffender = $"đỉnh {i} vp=({vp.x:F3},{vp.y:F3})";
                        offenders++;
                    }
                }
            }

            Object.DestroyImmediate(camGo);

            Assert.AreEqual(0, offenders,
                $"[{weaponId}] {offenders} đỉnh che tâm ngắm khi nạp đạn " +
                $"(aspect {aspect:F2}). Đỉnh đầu tiên: {firstOffender}. " +
                $"ReloadAngles hiện tại = {settings.ReloadAngles}.");
        }
    }
}
