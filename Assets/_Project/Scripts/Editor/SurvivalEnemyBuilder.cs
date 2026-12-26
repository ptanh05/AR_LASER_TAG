#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using ARLaserTag.Bootstrap;
using UnityEditor;
using UnityEngine;

namespace ARLaserTag.Editor
{
    /// <summary>
    /// Ghép hình robot của chế độ Sinh Tồn từ các mô hình mục tiêu đã có. Prefab được dựng lại mỗi lần chạy.
    /// </summary>
    public static class SurvivalEnemyBuilder
    {
        private const string k_PrefabDir = "Assets/_Project/Prefabs/Survival";
        // Mô hình cầu có bán kính 0,17 m, phóng cho vừa vùng trúng đạn của Hộ Vệ.
        private const float k_GuardScale = 1.5f;

        /// <summary>Trả về theo đúng thứ tự robot trong SurvivalSettings.</summary>
        internal static List<UnityEngine.Object> Rebuild() => new List<UnityEngine.Object>
        {
            Build("Scout", "SM_Target_Drone", 1f, 0.26f, visual =>
            {
                TargetArtBuilder.Spin(visual, "Rotor_L", 1100f);
                TargetArtBuilder.Spin(visual, "Rotor_R", -1100f);
            }),
            Build("Guard", "SM_Target_Orb", k_GuardScale, 0.38f, visual => TargetArtBuilder.Spin(visual, "Ring", 70f)),
            Build("Leader", "SM_Target_Boss", 1f, 0.62f, visual => TargetArtBuilder.Spin(visual, "Ring", 60f))
        };

        private static SurvivalEnemy Build(
            string file, string model, float scale, float barHeight, Action<Transform> decorate)
        {
            ArenaArtBuilder.EnsureFolder(k_PrefabDir);
            var root = new GameObject(file);
            try
            {
                var hitbox = root.AddComponent<SphereCollider>();
                Transform visual = WeaponArtBuilder.PlaceModel(model, "Visual", root.transform);
                decorate(visual);
                visual.localScale *= scale;
                (Transform bar, Transform fill) = ArenaArtBuilder.BuildHealthBar(root.transform, barHeight);
                UiKit.Wire(root.AddComponent<SurvivalEnemy>(),
                    ("_collider", hitbox), ("_healthBar", bar.gameObject), ("_healthFill", fill));
                return WeaponArtBuilder.SavePrefab(root, k_PrefabDir, file).GetComponent<SurvivalEnemy>();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }
    }
}
#endif
