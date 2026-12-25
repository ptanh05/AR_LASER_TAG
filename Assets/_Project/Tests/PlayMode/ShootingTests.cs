using System.Collections;
using System.Collections.Generic;
using ARLaserTag.Bootstrap;
using ARLaserTag.Combat;
using ARLaserTag.Core;
using ARLaserTag.Gameplay;
using ARLaserTag.Weapons;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;

namespace ARLaserTag.Tests.PlayMode
{
    /// <summary>
    /// Luồng M4 đầu cuối: đặt sân, bấm "Bắt đầu tập bắn" rồi bắn bằng các nút trên màn hình.
    /// Nút được bấm qua EventSystem tại đúng vị trí của nó, nên nút bị che hoặc nằm ngoài màn hình sẽ làm bài hỏng.
    /// </summary>
    [TestFixture]
    public class ShootingTests : ArenaPlayTestBase
    {
        private const int k_CenterTarget = 2;
        private const float k_ShotTimeout = 5f;

        private ShootingHud _hud;
        private PlayerWeapons _weapons;
        private PracticeTarget _target;
        private PointerEventData _finger;
        private GameObject _pressed;

        private WeaponState Weapon => _weapons.Inventory.Current;

        private IEnumerator StartShooting()
        {
            yield return CalibrateAndOpenSetup();
            _hud = FindInScene<ShootingHud>();
            _weapons = FindInScene<PlayerWeapons>();
            Assert.IsNull(FindVisibleContent(_hud), "[ARLT] Chưa bắt đầu thì chưa hiện giao diện bắn.");

            Click(_setupPanel, "Xác nhận sân");
            yield return null;
            Click(_setupPanel, "Bắt đầu tập bắn");
            Assert.IsNotNull(FindVisibleContent(_hud));
            Assert.IsNull(FindVisibleContent(_setupPanel), "[ARLT] Hai bảng không được chồng lên nhau.");

            _target = _view.Targets[k_CenterTarget];
            yield return AimAt(_target.BoardPosition);
        }

        // Đứng cách điểm ngắm 2 m về phía gốc sân, ngang tầm với nó.
        private static IEnumerator AimAt(Vector3 point)
        {
            Vector3 toOrigin = ArenaToWorld(Vector3.zero) - point;
            toOrigin.y = 0f;
            Vector3 eye = point + toOrigin.normalized * 2f;
            yield return SetCameraWorldPose(eye, Quaternion.LookRotation(point - eye));
        }

        private void Press(string buttonName)
        {
            Transform button = null;
            foreach (Transform t in _hud.GetComponentsInChildren<Transform>(false))
                if (t.name == buttonName) button = t;
            Assert.IsNotNull(button, $"[ARLT] Nút {buttonName} phải đang hiện.");

            Canvas.ForceUpdateCanvases();
            var rect = (RectTransform)button;
            _finger = new PointerEventData(EventSystem.current)
            {
                button = PointerEventData.InputButton.Left,
                position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center)),
            };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(_finger, hits);
            Assert.IsNotEmpty(hits, $"[ARLT] Không chạm được vào {buttonName} tại {_finger.position}.");
            Assert.IsTrue(hits[0].gameObject.transform.IsChildOf(button),
                $"[ARLT] {buttonName} bị {hits[0].gameObject.name} che.");
            _pressed = ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, _finger, ExecuteEvents.pointerDownHandler);
        }

        private void Release() => ExecuteEvents.Execute(_pressed, _finger, ExecuteEvents.pointerUpHandler);

        private void Tap(string buttonName)
        {
            Press(buttonName);
            Release();
            ExecuteEvents.Execute(_pressed, _finger, ExecuteEvents.pointerClickHandler);
        }

        // Giữ nút bắn tới khi súng nhả ít nhất một phát; trả về số phát qua số đạn đã mất.
        private IEnumerator ShootOnce()
        {
            int before = Weapon.Ammo;
            Press("FireButton");
            yield return WaitUntilOrFail(() => Weapon.Ammo < before, k_ShotTimeout, "Súng phải bắn");
            Release();
        }

        private string HudText(string objectName)
        {
            foreach (TMP_Text text in _hud.GetComponentsInChildren<TMP_Text>(true))
                if (text.name == objectName) return text.text;
            return null;
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator EveryWeapon_HitsAimedTarget_WithItsDamage()
        {
            yield return StartShooting();
            var names = new HashSet<string>();
            for (int i = 0; i < _weapons.Inventory.Count; i++)
            {
                WeaponDefinition definition = Weapon.Definition;
                yield return null;
                Assert.AreEqual(definition.DisplayName, HudText("WeaponText"));
                names.Add(definition.DisplayName);

                foreach (PracticeTarget t in _view.Targets) t.Restore();
                int before = Weapon.Ammo;
                yield return ShootOnce();
                int shots = before - Weapon.Ammo;
                yield return WaitUntilOrFail(() => _target.CurrentHealth < 100f, k_ShotTimeout,
                    $"{definition.DisplayName} phải trúng mục tiêu");
                Assert.AreEqual(Mathf.Max(100f - shots * definition.Damage, 0f), _target.CurrentHealth, 0.01f,
                    definition.DisplayName);
                yield return null;
                Assert.AreEqual($"{Weapon.Ammo} / {definition.MagazineSize}", HudText("AmmoText"));
                Tap("NextWeaponButton");
            }
            Assert.AreEqual(6, names.Count);
            Assert.AreEqual(0, _weapons.Inventory.CurrentIndex);
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator HoldingFire_KillsTarget_WhichComesBack()
        {
            yield return StartShooting();
            int kills = 0;
            _weapons.TargetHit += s => kills += s.Kills;
            Collider board = _target.GetComponentInChildren<Collider>();

            Press("FireButton");
            yield return WaitUntilOrFail(() => !_target.IsAlive, k_ShotTimeout, "Mục tiêu phải bị hạ");
            Assert.AreEqual(1, kills);
            Assert.IsFalse(board.gameObject.activeInHierarchy, "[ARLT] Bia đã vỡ thì không chặn đạn nữa.");
            Release();

            yield return WaitUntilOrFail(() => _target.IsAlive, k_ShotTimeout, "Mục tiêu phải xuất hiện lại");
            Assert.AreEqual(100f, _target.CurrentHealth);
            Assert.IsTrue(board.gameObject.activeInHierarchy);
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Miss_CostsAmmo_HurtsNobody()
        {
            yield return StartShooting();
            yield return AimAt(_target.BoardPosition + Vector3.up * 1.5f);
            yield return ShootOnce();
            yield return null;
            Assert.Less(Weapon.Ammo, Weapon.Definition.MagazineSize);
            foreach (PracticeTarget t in _view.Targets) Assert.AreEqual(100f, t.CurrentHealth);
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator ReloadButton_FillsMagazine()
        {
            yield return StartShooting();
            yield return ShootOnce();
            yield return null;
            Tap("ReloadButton");
            yield return null;
            Assert.IsTrue(Weapon.IsReloading);
            Assert.AreEqual("Đang nạp đạn", HudText("AmmoText"));
            yield return WaitUntilOrFail(() => !Weapon.IsReloading, k_ShotTimeout, "Phải nạp xong");
            Assert.AreEqual(12, Weapon.Ammo);
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator TrackingLost_LocksFireAndRemovesProjectiles()
        {
            yield return StartShooting();
            while (Weapon.Definition.Id != "energy_cannon") Tap("NextWeaponButton");
            yield return ShootOnce();
            int ammo = Weapon.Ammo;

            _tracking.SetStatus(TrackingStatus.Lost(TrackingIssue.InsufficientFeatures));
            yield return WaitUntilOrFail(() => !_weapons.CanShoot, k_TimeoutPhase, "Phải khóa bắn");
            yield return null;
            Transform message = _hud.transform.Find("Content/Message");
            Assert.IsTrue(message.gameObject.activeInHierarchy, "[ARLT] Phải báo lý do không bắn được.");
            Press("FireButton");
            yield return new WaitForSeconds(2f);
            Assert.AreEqual(ammo, Weapon.Ammo);
            Release();

            _tracking.SetStatus(TrackingStatus.Good);
            yield return WaitUntilOrFail(() => _weapons.CanShoot, k_TimeoutPhase, "Phải bắn lại được");
            yield return new WaitForSeconds(0.5f);
            Assert.IsFalse(message.gameObject.activeInHierarchy);
            Assert.AreEqual(ammo, Weapon.Ammo, "[ARLT] Đã nhả nút thì không tự bắn khi phục hồi.");
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Stop_ReturnsToSetup_NextRoundStartsFresh()
        {
            yield return StartShooting();
            yield return ShootOnce();
            yield return null;
            Assert.Less(_target.CurrentHealth, 100f);

            Press("FireButton");
            Click(_hud, "Dừng");
            Assert.IsNull(FindVisibleContent(_hud));
            Assert.IsNotNull(FindVisibleContent(_setupPanel));
            int ammo = Weapon.Ammo;
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(ammo, Weapon.Ammo, "[ARLT] Dừng rồi thì không bắn nữa dù còn giữ nút.");

            Click(_setupPanel, "Bắt đầu tập bắn");
            yield return null;
            Assert.AreEqual(Weapon.Definition.MagazineSize, Weapon.Ammo);
            Assert.AreEqual(100f, _target.CurrentHealth);
        }

        // ── Mô hình súng và hiệu ứng (M5) ────────────────────────────────────

        private static WeaponView[] VisibleGuns() =>
            Object.FindObjectsByType<WeaponView>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);

        private static WeaponView OnlyGun()
        {
            WeaponView[] guns = VisibleGuns();
            Assert.AreEqual(1, guns.Length, "[ARLT] Mỗi lúc chỉ hiện một khẩu súng.");
            return guns[0];
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator GunModel_FollowsWeapon_AndOnlyShowsWhileShooting()
        {
            yield return StartShooting();
            Camera cam = Camera.main;
            for (int i = 0; i < _weapons.Inventory.Count; i++)
            {
                yield return null;
                WeaponView gun = OnlyGun();
                StringAssert.StartsWith(Weapon.Definition.Presentation.ViewPrefab.name, gun.name);
                Vector3 muzzle = cam.WorldToViewportPoint(gun.MuzzlePosition(false));
                Assert.IsTrue(muzzle.x > 0f && muzzle.x < 1f && muzzle.y > 0f && muzzle.y < 0.5f && muzzle.z > cam.nearClipPlane,
                    $"[ARLT] Đầu nòng {gun.name} phải thấy được và không che tâm ngắm: {muzzle}");

                Tap("NextWeaponButton");
                yield return null;
                Assert.AreSame(gun, OnlyGun(), "[ARLT] Khẩu cũ phải hạ xuống trước khi khẩu mới hiện.");
                yield return WaitUntilOrFail(() => !_weapons.Inventory.IsSwitching, k_ShotTimeout, "Phải đổi xong");
            }
            Click(_hud, "Dừng");
            Assert.IsEmpty(VisibleGuns());
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Beam_LeavesFromMuzzle_AndGunKicksThenSettles()
        {
            yield return StartShooting();
            yield return null;
            WeaponView gun = OnlyGun();
            float restZ = gun.transform.localPosition.z;
            Vector3 muzzle = gun.MuzzlePosition(false);

            yield return ShootOnce();
            Assert.Less(gun.transform.localPosition.z, restZ - 0.005f, "[ARLT] Súng phải giật về sau.");
            LineRenderer beam = null;
            foreach (LineRenderer line in _weapons.GetComponentsInChildren<LineRenderer>())
                if (line.enabled) beam = line;
            Assert.IsNotNull(beam, "[ARLT] Phải thấy tia laser.");
            Assert.Less(Vector3.Distance(muzzle, beam.GetPosition(0)), 0.01f, "[ARLT] Tia phải xuất phát từ đầu nòng.");
            Assert.Less(Vector3.Distance(_target.BoardPosition, beam.GetPosition(1)), 0.05f);

            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(restZ, gun.transform.localPosition.z, 1e-3f, "[ARLT] Súng phải về chỗ cũ.");
            Assert.IsFalse(beam.enabled);
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Reload_TakesMagazineOut_ThenPutsItBack()
        {
            yield return StartShooting();
            Transform magazine = OnlyGun().transform.Find("Magazine");
            Vector3 seated = magazine.localPosition;
            yield return ShootOnce();
            yield return null;
            Tap("ReloadButton");
            yield return WaitUntilOrFail(() => !magazine.gameObject.activeSelf, k_ShotTimeout, "Băng đạn phải rời súng");
            Assert.IsTrue(Weapon.IsReloading);
            yield return WaitUntilOrFail(() => !Weapon.IsReloading, k_ShotTimeout, "Phải nạp xong");
            yield return null;
            Assert.IsTrue(magazine.gameObject.activeSelf);
            Assert.Less(Vector3.Distance(seated, magazine.localPosition), 1e-4f);
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator SustainedFire_StaysWithinParticleBudget_AndMakesSound()
        {
            yield return StartShooting();
            var effects = FindInScene<ShotEffects>();
            AudioSource[] voices = _weapons.GetComponentsInChildren<AudioSource>();
            int most = 0;
            for (int i = 0; i < _weapons.Inventory.Count; i++)
            {
                bool heard = false;
                Press("FireButton");
                for (float t = 0f; t < 1.5f; t += Time.deltaTime)
                {
                    yield return null;
                    most = Mathf.Max(most, effects.LiveParticles);
                    foreach (AudioSource voice in voices)
                        heard |= voice.isPlaying && voice.clip == Weapon.Definition.Presentation.Fire.Clip;
                }
                Release();
                Assert.IsTrue(heard, $"[ARLT] {Weapon.Definition.DisplayName} phải phát tiếng súng.");
                Tap("NextWeaponButton");
            }
            Assert.Greater(most, 0);
            Assert.Less(most, 300);
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator TrackingLost_ClearsEffects_KeepsGun()
        {
            yield return StartShooting();
            var effects = FindInScene<ShotEffects>();
            yield return ShootOnce();
            yield return null;
            Assert.Greater(effects.LiveParticles, 0);
            _tracking.SetStatus(TrackingStatus.Lost(TrackingIssue.InsufficientFeatures));
            yield return WaitUntilOrFail(() => !_weapons.CanShoot, k_TimeoutPhase, "Phải khóa bắn");
            yield return null;
            Assert.AreEqual(0, effects.LiveParticles);
            Assert.AreEqual(0, effects.VisibleBeams);
            OnlyGun();
        }
    }
}
