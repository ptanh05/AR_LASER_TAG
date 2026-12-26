using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ARLaserTag.Bootstrap;
using ARLaserTag.Core;
using ARLaserTag.Gameplay;
using ARLaserTag.Player;
using ARLaserTag.UI;
using ARLaserTag.Weapons;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

namespace ARLaserTag.Tests.PlayMode
{
    /// <summary>Bắt đầu một ván 60 giây và chơi nó bằng các nút trên màn hình.</summary>
    public abstract class MatchPlayTestBase : ArenaPlayTestBase
    {
        protected const int k_CenterTarget = 2;
        protected const float k_CountdownTimeout = 6f;
        protected const float k_MatchTimeout = 30f;

        protected ShootingHud _hud;
        protected PlayerWeapons _weapons;
        protected PracticeTarget _target;
        protected BossEncounter _boss;

        protected PlayerDataService Saved() => new PlayerDataService(new SaveStore(SaveFolder));

        protected PlayerProgressData SavedProgress() => new SaveStore(SaveFolder).Load(out _).progress;

        // Dải kinh nghiệm ở màn hình kết quả phải khớp với file lưu.
        protected void AssertXpStripMatchesSave(int xpBefore)
        {
            XpStrip strip = MenuDriver.Menu.Current.GetComponentInChildren<XpStrip>(false);
            Assert.IsNotNull(strip, "[ARLT] Hết ván phải thấy kinh nghiệm vừa nhận.");
            int gained = SavedProgress().xp - xpBefore;
            Assert.Greater(gained, 0, "[ARLT] Chơi hết ván phải có kinh nghiệm.");
            Assert.IsTrue(ResultShows($"+{gained.ToString("N0", TextCatalog.Numbers)} kinh nghiệm"));
        }

        protected string HudText(string name) => _hud.GetComponentsInChildren<TMP_Text>(true).Single(t => t.name == name).text;

        protected bool CountdownShown() => IsShown(_hud.GetComponentsInChildren<TMP_Text>(true).Single(t => t.name == "CountdownText"));

        protected static bool ResultShows(string text) =>
            MenuDriver.Menu.Current.GetComponentsInChildren<TMP_Text>(false).Any(t => t.text == text);

        protected static void PressBack() => FindInScene<AppBootstrap>().SendMessage("HandleBack");

        protected IEnumerator StartMatch()
        {
            yield return CalibrateAndOpenSetup("timed_60");
            _hud = FindInScene<ShootingHud>();
            _weapons = FindInScene<PlayerWeapons>();
            _boss = FindInScene<BossEncounter>();
            _target = _view.Targets[k_CenterTarget];
            Vector3 toOrigin = ArenaToWorld(Vector3.zero) - _target.BoardPosition;
            toOrigin.y = 0f;
            Vector3 eye = _target.BoardPosition + toOrigin.normalized * 2f;
            yield return SetCameraWorldPose(eye, Quaternion.LookRotation(_target.BoardPosition - eye));
            Click(_setupPanel, "Xác nhận sân");
            yield return null;
            Click(_setupPanel, "Bắt đầu tập bắn");
            yield return null;
        }

        protected IEnumerator WaitForCountdown()
        {
            Assert.IsTrue(CountdownShown(), "[ARLT] Phải đếm ngược trước khi được bắn.");
            Assert.IsFalse(_weapons.CanShoot);
            yield return WaitUntilOrFail(() => _weapons.CanShoot, k_CountdownTimeout, "Đếm ngược phải kết thúc");
            yield return null;
            Assert.IsFalse(CountdownShown());
        }

        protected IEnumerator KillTarget()
        {
            Finger.Press(_hud, "FireButton");
            yield return WaitUntilOrFail(() => !_target.IsAlive, k_CountdownTimeout, "Mục tiêu phải bị hạ");
            Finger.Release();
            yield return null;
        }

        // Chạy nhanh cho hết giờ; MatchController tự trả tốc độ về 1.
        protected static IEnumerator RunOutTheClock()
        {
            Time.timeScale = 20f;
            yield return WaitUntilOrFail(() => MenuDriver.Screen == "Result", k_MatchTimeout, "Hết giờ phải hiện kết quả");
            Assert.AreEqual(1f, Time.timeScale);
        }

        protected bool HudShows(string name) => IsShown(_hud.GetComponentsInChildren<Transform>(true).Single(t => t.name == name));

        protected int Score() => int.Parse(HudText("ScoreText"), System.Globalization.NumberStyles.AllowThousands, TextCatalog.Numbers);

        // Đứng ở gần gốc sân, như người chơi thật khi đánh boss.
        protected static IEnumerator LookAt(Vector3 point)
        {
            Vector3 eye = ArenaToWorld(new Vector3(0f, 1.5f, 0.5f));
            yield return SetCameraWorldPose(eye, Quaternion.LookRotation(point - eye));
        }

        protected IEnumerator WaitForBoss()
        {
            Time.timeScale = 20f;
            yield return WaitUntilOrFail(() => _boss.Brain != null, k_MatchTimeout, "Boss phải xuất hiện gần cuối ván");
            Time.timeScale = 1f;
        }

        // Giữ nút bắn và luôn ngắm vào một điểm đang di chuyển.
        protected IEnumerator ShootAt(System.Func<Vector3> point, System.Func<bool> done, float timeout, string what)
        {
            float start = Time.time;
            Finger.Press(_hud, "FireButton");
            while (!done())
            {
                Assert.Less(Time.time - start, timeout, $"[ARLT] {what}");
                yield return LookAt(point());
            }
            Finger.Release();
            yield return null;
        }
    }
}
