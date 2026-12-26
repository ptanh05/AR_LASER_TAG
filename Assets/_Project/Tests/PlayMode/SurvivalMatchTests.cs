using System.Collections;
using System.Linq;
using ARLaserTag.Multiplayer;
using ARLaserTag.Player;
using ARLaserTag.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ARLaserTag.Tests.PlayMode
{
    /// <summary>Sinh Tồn Đồng Đội từ trang chủ tới kết quả: một trận thắng trọn và một trận cả đội bị hạ.</summary>
    [TestFixture]
    public class SurvivalMatchTests : VersusPlayTestBase
    {
        private string _savedSurvival;

        [UnityTearDown]
        public IEnumerator RestoreSurvival()
        {
            if (_savedSurvival != null) JsonUtility.FromJsonOverwrite(_savedSurvival, _settings.Survival);
            yield break;
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator Team_ClearsEveryWave_GetsGold_AndItIsSaved()
        {
            yield return OpenGame();
            Tune("{\"_firstWaveCount\":1,\"_countPerWave\":0,\"_countPerExtraPlayer\":1,\"_breakSeconds\":1.5," +
                "\"_spawnSeconds\":0.3,\"_firstShotSeconds\":100}");
            PlayerStats before = Saved().Stats;
            yield return CreateRoom(RoomMode.Survival, create => Finger.Tap(create.Waves.Buttons[0].transform));
            var lobby = (LobbyScreen)MenuDriver.Menu.Current;
            AssertNoProblems(lobby);
            TestPlayer guest = MakePlayer("Bình", new Vector3(1f, 1.5f, 0.3f), 0f);
            yield return JoinApp(guest);
            yield return CalibrateFromLobby();
            yield return MakeReady(guest);
            yield return StartVersus();
            AssertNoProblems(_hud);

            yield return WaitUntilOrFail(() => App.State.Wave == 1 && App.State.EnemiesLeft == 2, 3f, "Đợt 1 phải có hai robot");
            yield return null;
            Assert.AreEqual("1/5", HudText("VersusTimeText"));
            Assert.AreEqual("2", HudText("VersusKillsText"));
            Assert.AreEqual("2/2", HudText("VersusRankText"));
            Assert.AreEqual("Robot còn lại", HudText("VersusKillsCaption"));

            // Quay lưng lại sân thì phải có mũi tên chỉ về phía robot.
            yield return WaitUntilOrFail(() => App.Enemies.Count > 0, 3f, "Phải có robot bay ra");
            yield return LookAt(ArenaToWorld(new Vector3(0f, 1.5f, -5f)));
            yield return WaitUntilOrFail(ArrowIsShown, 1f, "Robot ở sau lưng thì phải có mũi tên chỉ hướng");

            yield return ShootRobots(() => App.State.WavesCleared == 1, 30f, "Phải hạ hết đợt 1");
            yield return null;
            Assert.IsFalse(ArrowIsShown(), "[ARLT] Hết robot thì mũi tên phải tắt.");
            Assert.AreEqual("ĐÃ VƯỢT QUA ĐỢT 1", _versus.Hud.BannerTitle);
            AssertNoProblems(_hud, "FireButton");
            Assert.IsEmpty(App.Enemies);
            yield return WaitUntilOrFail(() => App.State.Wave == 2, 3f, "Hết giờ nghỉ thì đợt 2 phải bắt đầu");
            yield return null;
            Assert.IsNull(_versus.Hud.BannerTitle);

            yield return ShootRobots(() => App.State.Phase == RoomPhase.Ended, 120f, "Phải vượt qua cả năm đợt, có Chỉ Huy");
            Assert.AreEqual("RoomResult", MenuDriver.Screen);
            var result = (RoomResultScreen)MenuDriver.Menu.Current;
            Assert.AreEqual("HUY CHƯƠNG VÀNG  ·  5/5 ĐỢT", result.Headline);
            AssertNoProblems(result);
            Assert.IsFalse(_versus.Hud.IsShown);
            Assert.AreEqual(5, guest.Client.State.WavesCleared, "[ARLT] Mọi máy phải thấy cùng một kết quả.");
            Assert.AreEqual(12, App.Me.Kills, "[ARLT] Năm đợt hai robot, cộng hai Chỉ Huy.");
            PlayerStats after = Saved().Stats;
            Assert.AreEqual(before.survivalMatches + 1, after.survivalMatches);
            Assert.AreEqual(before.survivalGold + 1, after.survivalGold);
            Assert.AreEqual(Mathf.Max(5, before.survivalBestWave), after.survivalBestWave);
            Assert.AreEqual(before.versusMatches, after.versusMatches);

            yield return MenuDriver.TapTo("LobbyButton", "RoomResult");
            yield return WaitUntilOrFail(() => MenuDriver.Screen == "Lobby", 3f, "Phải về phòng chờ");
            yield return StartAgain(guest);
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator Orbs_CanBeShot_AndMatchEndsOnlyWhenEveryoneHasFallen()
        {
            yield return OpenGame();
            Tune("{\"_firstWaveCount\":3,\"_countPerExtraPlayer\":0,\"_firstShotSeconds\":0.5,\"_orbDamage\":0.01," +
                "\"_spawnSeconds\":0.3}");
            PlayerStats before = Saved().Stats;
            yield return CreateRoom(RoomMode.Survival);
            TestPlayer guest = MakePlayer("Bình", new Vector3(1f, 1.5f, 0.3f), 0f);
            yield return JoinApp(guest);
            yield return CalibrateFromLobby();
            yield return MakeReady(guest);
            int shotOrbs = 0;
            App.OrbEnded += gone => shotOrbs += gone.End == OrbEnd.Shot && gone.Slot == App.Slot ? 1 : 0;
            yield return StartVersus();

            Vector3 aim = ArenaToWorld(k_InFront);
            yield return ShootAt(() =>
            {
                if (App.Orbs.Count > 0) aim = ArenaToWorld(App.Orbs[0].At(App.HostTime(NetSession.Now)));
                return aim;
            }, () => shotOrbs > 0, 30f, "Phải bắn vỡ được cầu năng lượng");

            // Từ đây không bắn nữa, để robot hạ cả hai người.
            Tune("{\"_orbDamage\":30,\"_fasterPerWave\":0}");
            Vector3? source = null;
            App.HitConfirmed += hit => source ??= hit.Victim == App.Slot ? _versus.Survival.LastOrbSource : null;
            yield return WaitUntilOrFail(() => App.State.StandingCount == 1, 60f, "Phải có một người gục trước");
            yield return null;
            Assert.AreEqual(RoomPhase.Playing, App.State.Phase, "[ARLT] Còn một người đứng thì trận chưa kết thúc.");
            Assert.AreEqual("1/2", HudText("VersusRankText"));
            StringAssert.EndsWith("đã gục", HudText("Line0"));
            if (!App.Me.IsAlive)
            {
                Assert.AreEqual("BẠN ĐÃ GỤC", _versus.Hud.BannerTitle);
                Assert.IsFalse(_weapons.CanShoot);
            }
            yield return WaitUntilOrFail(() => App.State.Phase == RoomPhase.Ended, 60f, "Cả hai gục thì trận phải kết thúc");
            yield return null;
            Assert.IsTrue(App.State.Players.All(p => !p.IsAlive));
            Assert.IsNotNull(source, "[ARLT] Trúng cầu năng lượng thì phải biết robot nào bắn.");
            AssertScreenIsClear();
            Assert.AreEqual("RoomResult", MenuDriver.Screen);
            var result = (RoomResultScreen)MenuDriver.Menu.Current;
            Assert.AreEqual("CHƯA VƯỢT QUA ĐỢT NÀO", result.Headline);
            AssertNoProblems(result);
            PlayerStats after = Saved().Stats;
            Assert.AreEqual(before.survivalMatches + 1, after.survivalMatches);
            Assert.AreEqual(before.survivalGold, after.survivalGold);
        }

        // ---- Trợ giúp

        private bool ArrowIsShown() =>
            IsShown(_versus.Hud.GetComponentsInChildren<RectTransform>(true).Single(t => t.name == "VersusThreatArrow"));

        // Đây là asset thật nên phải trả lại giá trị cũ sau mỗi bài.
        private void Tune(string json)
        {
            _savedSurvival ??= JsonUtility.ToJson(_settings.Survival);
            JsonUtility.FromJsonOverwrite(json, _settings.Survival);
        }

        private IEnumerator ShootRobots(System.Func<bool> done, float timeout, string what)
        {
            Vector3 aim = ArenaToWorld(k_InFront);
            yield return ShootAt(() =>
            {
                Bootstrap.SurvivalEnemy body = App.Enemies.Select(e => _versus.Survival.BodyOf(e.Id)).FirstOrDefault(b => b != null);
                if (body != null) aim = body.transform.position;
                return aim;
            }, done, timeout, what);
        }

        /// <summary>Ván sau phải bắt đầu lại từ đợt 1, không sót gì của ván trước.</summary>
        private IEnumerator StartAgain(TestPlayer guest)
        {
            guest.Client.SendReady(true);
            yield return StartVersus();
            yield return WaitUntilOrFail(() => App.State.Wave == 1 && App.Enemies.Count > 0, 3f, "Ván mới phải có robot");
            yield return null;
            Assert.AreEqual(0, App.State.WavesCleared);
            Assert.AreEqual(0, App.Me.Kills);
            Assert.AreEqual("1/5", HudText("VersusTimeText"));
        }
    }
}
