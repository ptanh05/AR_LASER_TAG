#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using ARLaserTag.Gameplay;
using ARLaserTag.UI;
using ARLaserTag.Weapons;
using UnityEditor;
using UnityEngine;

namespace ARLaserTag.Editor
{
    /// <summary>
    /// Ghi giới hạn điểm của từng chế độ chơi ra file JSON để máy chủ bảng xếp hạng loại điểm vô lý.
    /// Chạy lại sau khi đổi thông số súng, mục tiêu, boss hoặc chế độ chơi, rồi đưa máy chủ lên lại.
    /// </summary>
    public static class ServerLimitsExporter
    {
        public const string OutputPath = "Backend/src/limits.json";

        const string k_Data = "Assets/_Project/ScriptableObjects/";

        /// <summary>Phần dư cho sai số nhịp khung hình.</summary>
        const float k_RateMargin = 1.1f;

        [Serializable]
        class Limits
        {
            public float pointsPerDamage;
            public int maxMultiplier;
            public int maxTargetsPerShot;
            public float maxDamagePerShot;
            public int maxTargetPoints;
            public int bossPoints;
            public int avatarCount;
            public List<ModeLimits> modes = new List<ModeLimits>();
        }

        [Serializable]
        class ModeLimits
        {
            public string id;
            public int durationSeconds;
            public int maxShots;
            public int maxKills;
            public int maxDamage;
        }

        [MenuItem("AR Laser Tag/Xuất giới hạn điểm cho máy chủ")]
        public static void Export()
        {
            File.WriteAllText(OutputPath, BuildJson());
            Debug.Log($"[ARLT] Đã ghi giới hạn điểm vào {OutputPath}.");
        }

        public static string BuildJson()
        {
            var match = Load<MatchSettings>("MatchSettings.asset");
            var layout = Load<TargetLayout>("PracticeTargetLayout.asset");
            var boss = Load<BossSettings>("Targets/BossSettings.asset");
            var limits = new Limits
            {
                pointsPerDamage = match.PointsPerDamage,
                maxMultiplier = match.MaxMultiplier,
                maxTargetsPerShot = layout.Spots.Count + 1 + boss.MaxOrbs,
                maxTargetPoints = boss.OrbPoints,
                bossPoints = boss.Points,
                avatarCount = Load<AvatarSet>("AvatarSet.asset").Count,
            };
            foreach (TargetLayout.Spot spot in layout.Spots)
                limits.maxTargetPoints = Mathf.Max(limits.maxTargetPoints, spot.Prefab.Settings.Points);

            float shotsPerSecond = 0f;
            foreach (string guid in AssetDatabase.FindAssets("t:WeaponDefinition", new[] { k_Data + "Weapons" }))
            {
                var weapon = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                int targets = weapon.BlastRadiusMeters > 0f ? limits.maxTargetsPerShot : 1;
                shotsPerSecond = Mathf.Max(shotsPerSecond, weapon.ShotsPerSecond);
                limits.maxDamagePerShot = Mathf.Max(limits.maxDamagePerShot, weapon.Damage * targets);
            }

            foreach (MatchMode mode in match.Modes)
                if (mode.IsTimed) limits.modes.Add(LimitsOf(mode, layout, boss, shotsPerSecond));

            return JsonUtility.ToJson(limits, prettyPrint: true).Replace("\r\n", "\n") + "\n";
        }

        /// <summary>Máu bị trừ không vượt quá máu của mục tiêu, nên sát thương bị chặn bởi số lần mục tiêu kịp xuất hiện.</summary>
        static ModeLimits LimitsOf(MatchMode mode, TargetLayout layout, BossSettings boss, float shotsPerSecond)
        {
            int kills = 0;
            float damage = 0f;
            foreach (TargetLayout.Spot spot in layout.Spots)
            {
                PracticeTargetSettings target = spot.Prefab.Settings;
                int lives = 1 + Mathf.FloorToInt(mode.DurationSeconds / target.RespawnSeconds);
                kills += lives;
                damage += lives * target.MaxHealth;
            }
            if (mode.HasBoss)
            {
                int orbs = 1 + Mathf.FloorToInt(mode.BossSeconds / Mathf.Min(boss.FireSeconds, boss.EnragedFireSeconds));
                kills += 1 + orbs;
                damage += boss.MaxHealth + orbs * boss.OrbHealth;
            }
            return new ModeLimits
            {
                id = mode.Id,
                durationSeconds = Mathf.RoundToInt(mode.DurationSeconds),
                maxShots = Mathf.CeilToInt(shotsPerSecond * mode.DurationSeconds * k_RateMargin),
                maxKills = kills,
                maxDamage = Mathf.CeilToInt(damage),
            };
        }

        static T Load<T>(string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(k_Data + path);
            if (asset == null) throw new FileNotFoundException($"Không tìm thấy {k_Data + path}.");
            return asset;
        }
    }
}
#endif
