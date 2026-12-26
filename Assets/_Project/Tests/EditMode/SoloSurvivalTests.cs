using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ARLaserTag.Gameplay;
using ARLaserTag.Multiplayer;
using ARLaserTag.Weapons;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ARLaserTag.Tests.EditMode
{
    /// <summary>Ván Sinh Tồn một mình: đồng hồ, robot, chữa máu, Rejoin và số liệu.</summary>
    [TestFixture]
    public class SoloSurvivalTests
    {
        // Robot không bắn.
        private const string k_Peaceful = "{\"_firstShotSeconds\":10000}";

        private const int k_Pistol = 0;

        private static IReadOnlyList<WeaponDefinition> LoadWeapons() =>
            AssetDatabase.LoadAssetAtPath<WeaponSettings>(
                "Assets/_Project/ScriptableObjects/WeaponSettings.asset").Weapons;

        private static SurvivalSettings LoadSurvival(string name) =>
            AssetDatabase.LoadAssetAtPath<SurvivalSettings>($"Assets/_Project/ScriptableObjects/{name}.asset");

        /// <param name="mpJson">JSON ghi đè MultiplayerSettings; mặc định đếm ngược 0.1 s.</param>
        private static SoloSession MakeSolo(SurvivalSettings survival = null, int seed = 1,
            string mpJson = null)
        {
            var settings = ScriptableObject.CreateInstance<MultiplayerSettings>();
            JsonUtility.FromJsonOverwrite(mpJson ?? "{\"_countdownSeconds\":0.1}", settings);
            survival ??= ScriptableObject.CreateInstance<SurvivalSettings>();
            settings.Survival = survival;
            var me = new JoinRequest("1", Guid.NewGuid(), "Test", 0, k_Pistol, 1);
            return new SoloSession(settings, survival, LoadWeapons(), me,
                new ArenaSize(4f, 5f), 100.0, new System.Random(seed));
        }

        /// <summary>Tạo ván đã vào Playing, người chơi đã gửi vị trí.</summary>
        private static SoloSession Playing(SurvivalSettings survival = null, int seed = 1,
            string mpJson = null)
        {
            SoloSession session = MakeSolo(survival, seed, mpJson);
            var eye = new Vector3(0f, 1.4f, 0f);
            session.Tick(session.Settings.CountdownSeconds + 0.05f);
            session.Client.SendPose(new Pose(eye, Quaternion.identity), true, session.Now);
            session.Tick(session.Settings.PoseInterval + 0.01f);
            return session;
        }

        private static SurvivalDirector GetDirector(SoloSession session) =>
            (SurvivalDirector)typeof(RoomServer)
                .GetField("_survival", BindingFlags.NonPublic | BindingFlags.Instance)
                .GetValue(session.Server);

        private static void Until(SoloSession session, double seconds, Func<bool> done)
        {
            double end = session.Now + seconds;
            while (!done())
            {
                Assert.Less(session.Now, end, "chờ quá lâu");
                session.Tick(1f / 60f);
            }
        }

        /// <summary>Hạ nhanh mọi robot trong đợt hiện tại bằng Strike của chủ phòng.</summary>
        private static void ClearWave(SoloSession session)
        {
            SurvivalDirector director = GetDirector(session);
            int cleared = session.Client.State.WavesCleared;
            Until(session, 60, () =>
            {
                foreach (RoomEnemy enemy in session.Client.Enemies.ToArray())
                    if (director.Strike(enemy.Id, 0, k_Pistol, 10000f))
                        session.Server.State.Find(0).Kills++;
                return session.Client.State.WavesCleared > cleared;
            });
        }

        // ---- Kiểm tra cơ bản ----

        [Test]
        public void BeginSolo_HasMeAndCountdownThenPlaying()
        {
            SoloSession session = MakeSolo(mpJson: "{\"_countdownSeconds\":0.5}");
            Assert.IsNotNull(session.Client.Me, "Client.Me phải có ngay sau khi khởi tạo");
            Assert.AreEqual(RoomPhase.Countdown, session.Client.State.Phase, "bắt đầu bằng đếm ngược");
            Assert.IsTrue(session.Client.State.Rules.IsEndless, "chế độ vô tận");

            session.Tick(0.6f); // 0.5 s đếm ngược + 0.1 s dư
            Assert.AreEqual(RoomPhase.Playing, session.Client.State.Phase, "vào trận sau khi đếm ngược xong");
            Assert.AreEqual(1, session.Client.State.Wave, "đợt đầu ra ngay");
        }

        [Test]
        public void NoTick_NothingChanges()
        {
            SoloSession session = MakeSolo();
            double now0 = session.Now;
            RoomPhase phase0 = session.Client.State.Phase;

            // Không gọi Tick — không có gì thay đổi.
            Assert.AreEqual(now0, session.Now, 1e-9, "Now không thay đổi");
            Assert.AreEqual(phase0, session.Client.State.Phase, "Phase không thay đổi");
            Assert.AreEqual(0, session.Client.Enemies.Count, "không có robot trong đếm ngược");
        }

        // ---- Robot và đợt ----

        [Test]
        public void ClearWaves_ByRealShooting_IsEndless_IsNeverWon()
        {
            var survival = ScriptableObject.CreateInstance<SurvivalSettings>();
            JsonUtility.FromJsonOverwrite(k_Peaceful, survival);
            SoloSession session = Playing(survival);
            var eye = new Vector3(0f, 1.4f, 0f);
            var pose = new Pose(eye, Quaternion.identity);

            Assert.IsTrue(session.Client.State.Rules.IsEndless);

            // Vượt 3 đợt bằng bắn thật — đảm bảo bộ đếm đợt và hạ hoạt động.
            for (int wave = 1; wave <= 3; wave++)
            {
                int cleared = session.Client.State.WavesCleared;
                Until(session, 120, () =>
                {
                    session.Client.SendPose(pose, true, session.Now);
                    foreach (RoomEnemy enemy in session.Client.Enemies.ToArray())
                    {
                        if (session.Client.TryGetPose(enemy, session.Now, out Pose target))
                            session.Client.SendShot(k_Pistol, eye,
                                (target.position - eye).normalized, session.Now);
                    }
                    return session.Client.State.WavesCleared > cleared;
                });
                Assert.AreEqual(wave, session.Client.State.WavesCleared, $"đợt {wave} đã vượt");
            }

            Assert.AreEqual(RoomPhase.Playing, session.Client.State.Phase,
                "trận vô tận vẫn tiếp tục");
            Assert.IsFalse(session.Client.State.IsWinner(session.Client.Me),
                "IsWinner luôn false trong chế độ vô tận");
            Assert.Greater(session.Client.Me.Kills, 0, "số hạ phải tăng khi bắn thật");
        }

        [Test]
        public void LaterWaves_HaveMoreRobots_AndFasterFire()
        {
            var settings = ScriptableObject.CreateInstance<SurvivalSettings>();
            for (int wave = 2; wave <= 12; wave++)
            {
                Assert.Greater(settings.CountFor(wave, 1), settings.CountFor(wave - 1, 1),
                    $"đợt {wave} phải có nhiều robot hơn đợt {wave - 1}");
                Assert.LessOrEqual(settings.FireSecondsFor(0, wave), settings.FireSecondsFor(0, wave - 1),
                    $"đợt {wave} robot bắn nhanh hơn hoặc bằng đợt {wave - 1}");
            }
        }

        // ---- Chữa máu ----

        [Test]
        public void WaveEnd_HealsPlayerByHealPerWave()
        {
            // HealPerWave=0.2: trúng 1 cầu (mất 50 HP) → kết đợt → min(100, 50+20)=70 HP, không phải đầy.
            var survival = ScriptableObject.CreateInstance<SurvivalSettings>();
            JsonUtility.FromJsonOverwrite(
                "{\"_healPerWave\":0.2,\"_orbDamage\":50,\"_firstShotSeconds\":0.1," +
                "\"_orbMetersPerSecond\":100,\"_firstWaveCount\":1,\"_countPerWave\":0}", survival);
            // Tắt bảo vệ hồi sinh để cầu có thể gây sát thương ngay.
            SoloSession session = Playing(survival,
                mpJson: "{\"_countdownSeconds\":0.1,\"_spawnProtectionSeconds\":0}");
            var eye = new Vector3(0f, 1.4f, 0f);

            // Chờ người chơi mất máu do cầu.
            Until(session, 10, () =>
            {
                session.Client.SendPose(new Pose(eye, Quaternion.identity), true, session.Now);
                return session.Client.Me.Health < 100f;
            });
            float healthBefore = session.Client.Me.Health;
            Assert.Less(healthBefore, 100f, "phải mất máu trước khi kết đợt");

            // Hạ robot để kết đợt.
            ClearWave(session);

            float maxHealth = session.Settings.Health;
            float expected = Mathf.Min(maxHealth, healthBefore + maxHealth * survival.HealPerWave);
            Assert.AreEqual(expected, session.Client.Me.Health, 1f,
                $"máu sau kết đợt: min({maxHealth}, {healthBefore}+{maxHealth}×{survival.HealPerWave})");
            Assert.Less(session.Client.Me.Health, maxHealth, "không phục hồi về đầy");
        }

        // ---- Người chơi không bắn bao giờ ----

        [Test]
        public void NeverShoot_AlwaysLoses()
        {
            var eye = new Vector3(0f, 1.4f, 0f);
            var pose = new Pose(eye, Quaternion.identity);

            for (int seed = 1; seed <= 5; seed++)
            {
                SoloSession session = Playing(seed: seed);
                // Người chơi gửi vị trí để robot nhắm, nhưng không bao giờ bắn.
                Until(session, 300, () =>
                {
                    session.Client.SendPose(pose, true, session.Now);
                    return session.Client.State.Phase == RoomPhase.Ended;
                });
                Assert.AreEqual(RoomPhase.Ended, session.Client.State.Phase,
                    $"seed={seed}: trận kết thúc khi gục");
                Assert.AreEqual(0, session.Client.State.WavesCleared,
                    $"seed={seed}: chưa vượt được đợt nào");
                Assert.IsFalse(session.Client.State.IsWinner(session.Client.Me),
                    $"seed={seed}: không thắng");
            }
        }

        // ---- Chỉ huy và cầu năng lượng ----

        [Test]
        public void SoloAsset_LeaderComesLast_WithHalfTheEscort()
        {
            var survival = UnityEngine.Object.Instantiate(LoadSurvival("SurvivalSolo"));
            JsonUtility.FromJsonOverwrite("{\"_firstShotSeconds\":10000,\"_breakSeconds\":0.5}", survival);
            Assert.AreEqual(4, survival.CountFor(4, 1));
            Assert.AreEqual(2, survival.EscortFor(4, 1));

            SoloSession session = Playing(survival);
            for (int i = 0; i < 3; i++) ClearWave(session);
            Until(session, 10, () => session.Client.State.Wave == 4);

            // Không hạ con nào, nên thứ tự Id chính là thứ tự ra sân.
            for (int i = 0; i < 600; i++) session.Tick(1f / 60f);
            RoomEnemy[] order = session.Client.Enemies.OrderBy(e => e.Id).ToArray();
            Assert.AreEqual(3, order.Length, "2 robot thường và 1 Chỉ Huy");
            Assert.IsFalse(survival.Enemies[order[0].Kind].IsLeader);
            Assert.IsFalse(survival.Enemies[order[1].Kind].IsLeader);
            Assert.IsTrue(survival.Enemies[order[2].Kind].IsLeader, "Chỉ Huy ra sau cùng");
        }

        [Test]
        public void BreakingAnOrb_HealsTheShooter_NeverPastFull_NeverADeadPlayer()
        {
            var survival = ScriptableObject.CreateInstance<SurvivalSettings>();
            JsonUtility.FromJsonOverwrite(
                "{\"_orbHeal\":10,\"_firstShotSeconds\":0.1,\"_orbMetersPerSecond\":0.2,\"_orbSeconds\":1000}", survival);
            SoloSession session = Playing(survival);
            SurvivalDirector director = GetDirector(session);
            RoomPlayer me = session.Server.State.Find(0);

            void Break(float health, float expected)
            {
                Until(session, 60, () => director.Orbs.Count > 0);
                me.Health = health;
                director.Strike(director.Orbs[0].Id, 0, k_Pistol, 1f);
                Assert.AreEqual(expected, me.Health, 1e-3f);
            }

            Break(50f, 60f);
            Break(session.Settings.Health - 4f, session.Settings.Health);
            Break(0f, 0f);
        }

        [Test]
        public void RoomSurvivalAsset_KeepsItsOwnRules()
        {
            SurvivalSettings room = LoadSurvival("SurvivalSettings");
            Assert.IsFalse(room.LeadersLast);
            Assert.AreEqual(0f, room.OrbHeal);
            for (int wave = 1; wave <= 12; wave++)
                for (int players = 1; players <= 4; players++)
                    Assert.AreEqual(room.CountFor(wave, players), room.EscortFor(wave, players));
        }

        // ---- Rejoin ----

        // Màn hướng dẫn không được kết thúc bằng thua, thắng hay một đàn robot che mất bài học.
        [Test]
        public void TutorialAsset_OneHarmlessRobotAtATime_Endless()
        {
            SurvivalSettings tutorial = LoadSurvival("SurvivalTutorial");
            SoloSession session = Playing(tutorial);
            Assert.IsTrue(session.Client.State.Rules.IsEndless);
            for (int wave = 1; wave <= 6; wave++)
            {
                double end = session.Now + 20;
                while (session.Now < end)
                {
                    session.Tick(1f / 60f);
                    Assert.LessOrEqual(session.Client.Enemies.Count, 1, $"đợt {wave}");
                }
                Assert.AreEqual(1, session.Client.Enemies.Count, $"đợt {wave} phải có robot để tập bắn");
                Assert.AreEqual(100f, session.Client.Me.Health, "đứng yên cho robot bắn cũng không mất máu");
                ClearWave(session);
                Assert.AreEqual(RoomPhase.Playing, session.Client.State.Phase);
            }
        }

        [Test]
        public void Rejoin_KeepsStats_ReloadsAmmo_UsesNewArena_GrantsSpawnProtection()
        {
            var survival = ScriptableObject.CreateInstance<SurvivalSettings>();
            JsonUtility.FromJsonOverwrite(k_Peaceful, survival);
            SoloSession session = Playing(survival);
            var eye = new Vector3(0f, 1.4f, 0f);

            // Vượt đợt 1 để có số đợt và hạ trên bảng.
            ClearWave(session);
            int wavesCleared = session.Client.State.WavesCleared;
            int killsBefore = session.Server.State.Find(0).Kills;
            Assert.AreEqual(1, wavesCleared, "cần ít nhất 1 đợt trước khi Rejoin");

            // Bắn hết băng (Pistol có MagazineSize hữu hạn).
            IReadOnlyList<WeaponDefinition> weapons = LoadWeapons();
            WeaponDefinition pistol = weapons[session.Server.State.Find(0).Primary];
            for (int i = 0; i <= pistol.MagazineSize; i++)
            {
                session.Client.SendShot(k_Pistol, eye, Vector3.forward, session.Now);
                session.Tick(1f / pistol.ShotsPerSecond + 0.05f);
            }

            // Rejoin với sân mới.
            double rejoinNow = session.Now;
            var newArena = new ArenaSize(6f, 8f);
            session.Rejoin(newArena);
            session.Tick(0.1f);

            // Số đợt và số hạ được giữ nguyên.
            Assert.AreEqual(wavesCleared, session.Client.State.WavesCleared,
                "số đợt vẫn còn sau Rejoin");
            Assert.AreEqual(killsBefore, session.Server.State.Find(0).Kills,
                "số hạ vẫn còn sau Rejoin");

            // Sân mới được áp dụng (máy khách nhận được sau khi tick).
            Assert.AreEqual(newArena.Width, session.Client.State.Arena.Width, 1e-4f,
                "chiều rộng sân mới");
            Assert.AreEqual(newArena.Length, session.Client.State.Arena.Length, 1e-4f,
                "chiều dài sân mới");

            // Băng đạn được nạp đầy: bắn ngay được.
            var rejected = new List<ShotVerdict>();
            session.Server.ShotRejected += (_, v) => rejected.Add(v);
            session.Client.SendShot(k_Pistol, eye, Vector3.forward, session.Now);
            session.Tick(0.1f);
            Assert.IsFalse(rejected.Any(v => v == ShotVerdict.EmptyMagazine),
                "băng đạn đầy ngay sau Rejoin");

            // Bảo vệ hồi sinh được kích hoạt.
            Assert.AreEqual(rejoinNow + session.Settings.SpawnProtectionSeconds,
                session.Server.State.Find(0).ProtectedUntil, 0.01,
                "ProtectedUntil = rejoinNow + SpawnProtectionSeconds");
        }

        [Test]
        public void Rejoin_KeepsEveryFlyingOrb_WithoutDuplicates()
        {
            var survival = ScriptableObject.CreateInstance<SurvivalSettings>();
            JsonUtility.FromJsonOverwrite("{\"_firstShotSeconds\":0.2}", survival);
            SoloSession session = Playing(survival);
            Until(session, 30, () => session.Client.Orbs.Count >= 2);

            session.Rejoin(new ArenaSize(6f, 8f));
            session.Tick(1f / 60f);

            CollectionAssert.AreEquivalent(
                GetDirector(session).Orbs.Select(o => o.Id), session.Client.Orbs.Select(o => o.Id),
                "Mỗi viên đạn còn bay trong luật phải được vẽ đúng một lần, nếu không người chơi trúng đạn vô hình.");
            Assert.IsNotEmpty(session.Client.Orbs);
        }

        // ---- Số hạ ----

        [Test]
        public void KillsOfMe_CountCorrectly()
        {
            var survival = ScriptableObject.CreateInstance<SurvivalSettings>();
            JsonUtility.FromJsonOverwrite(k_Peaceful, survival);
            SoloSession session = Playing(survival);
            var eye = new Vector3(0f, 1.4f, 0f);
            var pose = new Pose(eye, Quaternion.identity);

            Assert.AreEqual(0, session.Client.Me.Kills, "bắt đầu với 0 hạ");

            int killedCount = 0;
            session.Client.EnemyHitConfirmed += h => { if (h.Killed) killedCount++; };
            int cleared = session.Client.State.WavesCleared;
            Until(session, 120, () =>
            {
                session.Client.SendPose(pose, true, session.Now);
                foreach (RoomEnemy enemy in session.Client.Enemies.ToArray())
                {
                    if (session.Client.TryGetPose(enemy, session.Now, out Pose target))
                        session.Client.SendShot(k_Pistol, eye,
                            (target.position - eye).normalized, session.Now);
                }
                return session.Client.State.WavesCleared > cleared;
            });

            Assert.Greater(killedCount, 0, "phải hạ ít nhất 1 robot");
            Assert.AreEqual(killedCount, session.Client.Me.Kills,
                "Me.Kills bằng số robot bị hạ");
        }
    }
}
