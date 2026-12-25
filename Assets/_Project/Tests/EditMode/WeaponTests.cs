using System.Collections.Generic;
using System.Linq;
using ARLaserTag.Weapons;
using NUnit.Framework;
using TMPro;
using UnityEditor;

namespace ARLaserTag.Tests.EditMode
{
    /// <summary>Nhịp bắn, nạp đạn và đổi súng, dùng đúng thông số súng đang phát hành.</summary>
    [TestFixture]
    public class WeaponTests
    {
        private const int k_Pistol = 0;
        private const int k_Sniper = 4;

        private WeaponSettings _settings;

        [SetUp]
        public void SetUp()
        {
            _settings = AssetDatabase.LoadAssetAtPath<WeaponSettings>(
                "Assets/_Project/ScriptableObjects/WeaponSettings.asset");
            Assert.IsNotNull(_settings);
        }

        private WeaponState NewState(int index) => new WeaponState(_settings.Weapons[index]);
        private WeaponInventory NewInventory() => new WeaponInventory(_settings.Weapons, _settings.SwitchSeconds);

        // ── Thông số ─────────────────────────────────────────────────────────

        // Bảng cân bằng trong M0_PROJECT_AUDIT.md.
        [TestCase(0, "laser_pistol", WeaponFireMode.Raycast, 18f, 4f, 15f, 12, 1.2f, 51f)]
        [TestCase(1, "laser_rifle", WeaponFireMode.Raycast, 11f, 9f, 20f, 30, 2f, 62f)]
        [TestCase(2, "plasma_gun", WeaponFireMode.Projectile, 30f, 2.5f, 15f, 10, 2f, 50f)]
        [TestCase(3, "energy_cannon", WeaponFireMode.Projectile, 90f, 0.6f, 15f, 4, 3f, 37f)]
        [TestCase(4, "laser_sniper", WeaponFireMode.Raycast, 75f, 0.8f, 40f, 5, 2.5f, 43f)]
        [TestCase(5, "dual_lasers", WeaponFireMode.Raycast, 9f, 12f, 10f, 40, 2.4f, 63f)]
        public void ShippedWeapon_MatchesBalanceTable(
            int index, string id, WeaponFireMode mode, float damage, float rate, float range, int magazine,
            float reload, float sustainedDps)
        {
            WeaponDefinition w = _settings.Weapons[index];
            Assert.AreEqual(id, w.Id);
            Assert.AreEqual(mode, w.FireMode);
            Assert.AreEqual(damage, w.Damage);
            Assert.AreEqual(rate, w.ShotsPerSecond);
            Assert.AreEqual(range, w.RangeMeters);
            Assert.AreEqual(magazine, w.MagazineSize);
            Assert.AreEqual(reload, w.ReloadSeconds);

            foreach (int fps in new[] { 30, 60, 120 })
                Assert.AreEqual(sustainedDps, MeasureSustainedDps(w, fps), sustainedDps * 0.03f, $"{w.DisplayName}, {fps} FPS");
        }

        // Giữ cò suốt 20 băng đạn, tính cả thời gian nạp.
        private static float MeasureSustainedDps(WeaponDefinition weapon, int fps)
        {
            const int k_Magazines = 20;
            var state = new WeaponState(weapon);
            int shots = 0, frames = 0;
            while (shots < weapon.MagazineSize * k_Magazines || state.IsReloading || state.Ammo == 0)
            {
                shots += state.Tick(1f / fps, true);
                frames++;
                Assert.Less(frames, 100000);
            }
            return weapon.Damage * weapon.MagazineSize * k_Magazines * fps / frames;
        }

        [Test]
        public void ShippedWeapons_HaveUniqueIdsAndDrawableNames()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Project/Art/Fonts/ARLaserTag_Vi.asset");
            Assert.AreEqual(6, _settings.Weapons.Count);
            Assert.AreEqual(6, _settings.Weapons.Select(w => w.Id).Distinct().Count());
            Assert.AreEqual(6, _settings.Weapons.Select(w => w.DisplayName).Distinct().Count());
            foreach (WeaponDefinition w in _settings.Weapons)
            {
                Assert.IsNotEmpty(w.DisplayName);
                foreach (char c in w.DisplayName) Assert.IsTrue(font.HasCharacter(c), $"Font thiếu '{c}'");
            }
        }

        // ── Nhịp bắn ─────────────────────────────────────────────────────────

        [Test]
        public void HoldingTrigger_KeepsRate_AtAnyFrameRate(
            [Values(0, 1, 2, 3, 4, 5)] int index, [Values(15, 30, 60, 144)] int fps)
        {
            WeaponState state = NewState(index);
            WeaponDefinition w = state.Definition;
            int shots = 0, frames = 0;
            while (shots < w.MagazineSize)
            {
                shots += state.Tick(1f / fps, true);
                frames++;
                Assert.Less(frames, 10000);
            }
            Assert.AreEqual(w.MagazineSize, shots);
            float expected = (w.MagazineSize - 1) * w.ShotInterval;
            Assert.AreEqual(expected, (frames - 1) / (float)fps, 1.01f / fps);
        }

        [Test]
        public void TappingFasterThanRate_DoesNotShootFaster()
        {
            WeaponState pistol = NewState(k_Pistol);
            int shots = 0;
            for (int frame = 0; frame < 120; frame++) shots += pistol.Tick(1f / 60f, frame % 2 == 0);
            Assert.LessOrEqual(shots, 8, "Hai giây, bốn phát mỗi giây");
            Assert.GreaterOrEqual(shots, 7);
        }

        [Test]
        public void WaitingDoesNotStoreShots()
        {
            WeaponState pistol = NewState(k_Pistol);
            pistol.Tick(10f, false);
            Assert.AreEqual(1, pistol.Tick(0.016f, true));
            Assert.AreEqual(0, pistol.Tick(0.016f, true));
        }

        // ── Nạp đạn ──────────────────────────────────────────────────────────

        [Test]
        public void Reload_BlocksShooting_ThenFillsMagazine()
        {
            WeaponState pistol = NewState(k_Pistol);
            Assert.IsFalse(pistol.StartReload(), "Băng đầy thì không nạp");
            pistol.Tick(0.016f, true);
            Assert.IsTrue(pistol.StartReload());
            Assert.IsFalse(pistol.StartReload(), "Đang nạp thì không nạp lại từ đầu");

            Assert.AreEqual(0, pistol.Tick(0.6f, true));
            Assert.AreEqual(0.5f, pistol.ReloadProgress, 1e-3f);
            Assert.AreEqual(11, pistol.Ammo);
            pistol.Tick(0.61f, false);
            Assert.IsFalse(pistol.IsReloading);
            Assert.AreEqual(12, pistol.Ammo);
            Assert.AreEqual(0f, pistol.ReloadProgress);
        }

        [Test]
        public void EmptyMagazine_ReloadsWithoutPressingAnything()
        {
            WeaponState sniper = NewState(k_Sniper);
            for (int i = 0; i < 1000 && sniper.Ammo > 0; i++) sniper.Tick(0.02f, true);
            Assert.AreEqual(0, sniper.Ammo);
            for (int i = 0; i < 1000 && sniper.Ammo == 0; i++) sniper.Tick(0.02f, false);
            Assert.AreEqual(5, sniper.Ammo);
        }

        // ── Đổi súng ─────────────────────────────────────────────────────────

        [Test]
        public void Cycle_WrapsBothWays()
        {
            WeaponInventory inventory = NewInventory();
            inventory.Cycle(-1);
            Assert.AreEqual(5, inventory.CurrentIndex);
            inventory.Cycle(1);
            Assert.AreEqual(0, inventory.CurrentIndex);
        }

        [Test]
        public void Switching_DelaysShooting()
        {
            WeaponInventory inventory = NewInventory();
            inventory.Cycle(1);
            Assert.IsFalse(inventory.Reload());
            Assert.AreEqual(0, inventory.Tick(_settings.SwitchSeconds - 0.01f, true));
            Assert.IsTrue(inventory.IsSwitching);
            inventory.Tick(0.02f, true);
            Assert.AreEqual(1, inventory.Tick(0.016f, true));
        }

        [Test]
        public void Switching_CancelsReload_KeepsAmmo()
        {
            WeaponInventory inventory = NewInventory();
            inventory.Tick(0.016f, true);
            Assert.IsTrue(inventory.Reload());
            inventory.Tick(1f, false);
            inventory.Cycle(1);
            inventory.Tick(5f, false);
            inventory.Cycle(-1);
            inventory.Tick(5f, false);
            Assert.AreEqual(11, inventory.Current.Ammo);
            Assert.IsFalse(inventory.Current.IsReloading);
        }

        // Bắn tỉa phải chờ 1,25 giây giữa hai phát; cất đi rồi rút ra không được bỏ qua thời gian đó.
        [Test]
        public void SwitchingAwayAndBack_DoesNotSkipCooldown()
        {
            WeaponInventory inventory = NewInventory();
            for (int i = 0; i < k_Sniper; i++) inventory.Cycle(1);
            const float k_Step = 0.01f;
            while (inventory.Tick(k_Step, true) == 0) { }

            inventory.Cycle(1);
            inventory.Cycle(-1);
            float waited = 0f;
            do waited += k_Step;
            while (inventory.Tick(k_Step, true) == 0);
            Assert.AreEqual(1.25f, waited, 0.03f);
        }

        [Test]
        public void RefillAll_FillsEveryWeapon_KeepsSelection()
        {
            WeaponInventory inventory = NewInventory();
            inventory.Tick(0.016f, true);
            inventory.Cycle(1);
            inventory.Tick(1f, false);
            inventory.Tick(0.016f, true);
            inventory.RefillAll();
            Assert.AreEqual(1, inventory.CurrentIndex);
            for (int i = 0; i < inventory.Count; i++)
            {
                Assert.AreEqual(inventory.Current.Definition.MagazineSize, inventory.Current.Ammo);
                inventory.Cycle(1);
            }
        }

        [Test]
        public void EmptyInventory_IsRejected()
        {
            Assert.Throws<System.ArgumentException>(
                () => new WeaponInventory(new List<WeaponDefinition>(), 0.35f));
        }
    }
}
