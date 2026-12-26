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
    /// <summary>Năm loại mục tiêu và trận đánh boss trong ván thật.</summary>
    [TestFixture]
    public class TargetAndBossTests : MatchPlayTestBase
    {
        [UnityTest]
        [Timeout(180000)]
        public IEnumerator EveryTargetKind_CanBeKilled_AndGivesItsPoints()
        {
            yield return StartMatch();
            yield return WaitForCountdown();
            var problems = new List<string>();
            foreach (PracticeTarget target in _view.Targets)
            {
                // Chờ hết chuỗi để điểm không bị nhân.
                Time.timeScale = 10f;
                yield return new WaitForSeconds(4.2f);
                Time.timeScale = 1f;
                int before = Score();
                float health = target.CurrentHealth;
                Finger.Press(_hud, "FireButton");
                float start = Time.time;
                while (target.IsAlive)
                {
                    if (Time.time - start > 12f) { problems.Add($"{target.name}: không hạ được, còn {target.CurrentHealth} máu"); break; }
                    Vector3 toOrigin = ArenaToWorld(Vector3.zero) - target.BoardPosition;
                    toOrigin.y = 0f;
                    Vector3 eye = target.BoardPosition + toOrigin.normalized * 0.9f;
                    yield return SetCameraWorldPose(eye, Quaternion.LookRotation(target.BoardPosition - eye));
                }
                Finger.Release();
                yield return null;
                int gained = Score() - before, expected = Mathf.RoundToInt(health) + target.Settings.Points;
                if (!target.IsAlive && gained != expected) problems.Add($"{target.name}: được {gained} điểm, phải là {expected}");
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [UnityTest]
        [Timeout(180000)]
        public IEnumerator Boss_ShieldBlocks_OrbsHurtOrBreak_LeavingRemovesIt()
        {
            yield return StartMatch();
            yield return WaitForCountdown();
            yield return KillTarget();
            int score = Score();
            yield return WaitForBoss();
            yield return LookAt(_boss.Boss.Center);
            Assert.IsTrue(HudShows("BossBar"));
            Assert.IsTrue(HudShows("ArrivedBanner"));
            AssertStacked("MatchBar", "BossBar", "BoundaryBanner", "ArrivedBanner", "Crosshair");
            foreach (PracticeTarget t in _view.Targets) Assert.IsFalse(t.gameObject.activeInHierarchy, "[ARLT] Boss tới thì mục tiêu thường phải rút.");

            // Khiên bật cả lúc bay vào nên bắn không mất máu.
            yield return ShootAt(() => _boss.Boss.Center, () =>
            {
                if (_boss.Brain.Phase == BossPhase.Exposed) return true;
                Assert.AreEqual(1f, _boss.Brain.HealthRatio, "[ARLT] Khiên phải chặn hết sát thương.");
                Assert.AreEqual(score, Score(), "[ARLT] Bắn vào khiên không có điểm.");
                return false;
            }, 5f, "Boss phải vào sân xong");
            score = Score(); // Phát bắn ngay lúc khiên vừa tắt có thể đã trúng.

            // Để một quả cầu chạm tới người chơi.
            int penalties = 0;
            _boss.PlayerHit += p => penalties += p;
            yield return WaitUntilOrFail(() => penalties > 0, 15f, "Cầu năng lượng phải bay tới người chơi");
            yield return null;
            Assert.AreEqual(score - penalties, Score());
            Assert.IsTrue(HudShows("PenaltyText"));
            AssertScreenIsRed(_boss.Boss.Center);

            // Bắn vỡ một quả khác.
            score = Score();
            penalties = 0;
            int destroyed = 0;
            _boss.OrbDestroyed += p => destroyed += p;
            yield return WaitUntilOrFail(() => _boss.Orbs.Any(o => o.IsFlying), 10f, "Boss phải bắn tiếp");
            BossOrb orb = _boss.Orbs.First(o => o.IsFlying);
            yield return ShootAt(() => orb.transform.position, () => destroyed > 0, 6f, "Cầu năng lượng phải bắn vỡ được");
            Assert.Greater(Score(), score - penalties);

            // Quay lưng lại thì có mũi tên chỉ đường.
            Vector3 eye = ArenaToWorld(new Vector3(0f, 1.5f, 0.5f));
            yield return SetCameraWorldPose(eye, Quaternion.LookRotation(eye - _boss.Boss.Center));
            yield return null;
            Assert.IsTrue(HudShows("ThreatArrow"), "[ARLT] Boss ở sau lưng thì phải có mũi tên.");

            // Bỏ ván giữa trận rồi chơi lại: không còn boss, mục tiêu trở lại.
            Finger.Tap(_hud, "PauseButton");
            Vector3 frozen = _boss.Boss.transform.localPosition;
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual(frozen, _boss.Boss.transform.localPosition, "[ARLT] Tạm dừng thì boss đứng yên.");
            yield return MenuDriver.TapTo("RestartButton", null);
            Assert.IsNull(_boss.Brain);
            Assert.IsFalse(HudShows("BossBar"));
            Assert.IsFalse(_boss.Boss.gameObject.activeSelf);
            Assert.IsFalse(_boss.Orbs.Any(o => o.gameObject.activeSelf));
            foreach (PracticeTarget t in _view.Targets) Assert.IsTrue(t.gameObject.activeInHierarchy);
        }

        // Boss hay tới lúc người chơi đang lùi sát biên, nên các dải này hiện cùng lúc.
        private static void AssertStacked(params string[] names)
        {
            float bottom = float.MaxValue;
            var corners = new Vector3[4];
            foreach (string name in names)
            {
                RectTransform rect = Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .Single(r => r.name == name);
                rect.GetWorldCorners(corners);
                Assert.LessOrEqual(corners[1].y, bottom + 0.5f, $"[ARLT] {name} che phần nằm trên nó.");
                bottom = corners[0].y;
            }
        }
    }
}
