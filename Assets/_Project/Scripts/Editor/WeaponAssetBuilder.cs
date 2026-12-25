#if UNITY_EDITOR
using ARLaserTag.Weapons;
using UnityEditor;
using UnityEngine;

namespace ARLaserTag.Editor
{
    /// <summary>
    /// Tạo sáu file thông số súng theo bảng cân bằng của M0 và danh sách súng. File đã có thì giữ nguyên,
    /// nên chỉnh thông số trong Inspector không bị ghi đè.
    /// </summary>
    public static class WeaponAssetBuilder
    {
        private const string k_Dir = "Assets/_Project/ScriptableObjects/Weapons";
        private const string k_SettingsPath = "Assets/_Project/ScriptableObjects/WeaponSettings.asset";

        private static readonly Color s_Cyan = new Color32(0x00, 0xE5, 0xFF, 0xFF);
        private static readonly Color s_Blue = new Color32(0x33, 0x80, 0xFF, 0xFF);
        private static readonly Color s_Purple = new Color32(0xB0, 0x26, 0xFF, 0xFF);
        private static readonly Color s_Orange = new Color32(0xFF, 0x8A, 0x00, 0xFF);
        private static readonly Color s_PaleCyan = new Color32(0xB0, 0xF6, 0xFF, 0xFF);

        public static WeaponSettings GetOrCreateSettings()
        {
            var existing = AssetDatabase.LoadAssetAtPath<WeaponSettings>(k_SettingsPath);
            if (existing != null) return existing;

            if (!AssetDatabase.IsValidFolder(k_Dir))
                AssetDatabase.CreateFolder("Assets/_Project/ScriptableObjects", "Weapons");

            var weapons = new[]
            {
                Create("LaserPistol", "laser_pistol", "Súng Lục Laser", 18f, 4f, 15f, 12, 1.2f, s_Cyan),
                Create("LaserRifle", "laser_rifle", "Súng Trường Laser", 11f, 9f, 20f, 30, 2f, s_Blue),
                CreateProjectile("PlasmaGun", "plasma_gun", "Súng Plasma", 30f, 2.5f, 15f, 10, 2f, s_Purple,
                    speed: 12f, radius: 0.05f, blast: 0.5f),
                CreateProjectile("EnergyCannon", "energy_cannon", "Đại Bác Năng Lượng", 90f, 0.6f, 15f, 4, 3f, s_Orange,
                    speed: 8f, radius: 0.1f, blast: 1.5f),
                Create("LaserSniper", "laser_sniper", "Súng Bắn Tỉa Laser", 75f, 0.8f, 40f, 5, 2.5f, s_PaleCyan),
                Create("DualLasers", "dual_lasers", "Song Súng Laser", 9f, 12f, 10f, 40, 2.4f, s_Purple, dual: true),
            };

            var settings = ArenaArtBuilder.GetOrCreateScriptableObject<WeaponSettings>(k_SettingsPath);
            var so = new SerializedObject(settings);
            SerializedProperty list = so.FindProperty("_weapons");
            list.arraySize = weapons.Length;
            for (int i = 0; i < weapons.Length; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = weapons[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            return settings;
        }

        private static WeaponDefinition Create(
            string file, string id, string displayName, float damage, float shotsPerSecond, float range,
            int magazine, float reload, Color color, bool dual = false)
        {
            string path = $"{k_Dir}/{file}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(path);
            if (existing != null) return existing;

            var weapon = ArenaArtBuilder.GetOrCreateScriptableObject<WeaponDefinition>(path);
            var so = new SerializedObject(weapon);
            so.FindProperty("_id").stringValue = id;
            so.FindProperty("_displayName").stringValue = displayName;
            so.FindProperty("_damage").floatValue = damage;
            so.FindProperty("_shotsPerSecond").floatValue = shotsPerSecond;
            so.FindProperty("_rangeMeters").floatValue = range;
            so.FindProperty("_magazineSize").intValue = magazine;
            so.FindProperty("_reloadSeconds").floatValue = reload;
            so.FindProperty("_effectColor").colorValue = color;
            so.FindProperty("_alternatesMuzzles").boolValue = dual;
            so.ApplyModifiedPropertiesWithoutUndo();
            return weapon;
        }

        private static WeaponDefinition CreateProjectile(
            string file, string id, string displayName, float damage, float shotsPerSecond, float range,
            int magazine, float reload, Color color, float speed, float radius, float blast)
        {
            bool isNew = AssetDatabase.LoadAssetAtPath<WeaponDefinition>($"{k_Dir}/{file}.asset") == null;
            WeaponDefinition weapon =
                Create(file, id, displayName, damage, shotsPerSecond, range, magazine, reload, color);
            if (!isNew) return weapon;

            var so = new SerializedObject(weapon);
            so.FindProperty("_fireMode").enumValueIndex = (int)WeaponFireMode.Projectile;
            so.FindProperty("_projectileSpeed").floatValue = speed;
            so.FindProperty("_projectileRadiusMeters").floatValue = radius;
            so.FindProperty("_blastRadiusMeters").floatValue = blast;
            so.ApplyModifiedPropertiesWithoutUndo();
            return weapon;
        }
    }
}
#endif
