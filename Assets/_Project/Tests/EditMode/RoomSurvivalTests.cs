using System;
using System.Collections.Generic;
using System.Linq;
using ARLaserTag.Gameplay;
using ARLaserTag.Multiplayer;
using NUnit.Framework;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace ARLaserTag.Tests.EditMode
{
    public class RoomSurvivalTests
    {
        // Robot không bắn, để thử riêng phần bắn robot.
        private const string k_Peaceful = "{\"_firstShotSeconds\":10000}";

        // Một phát là gục.
        private const string k_Deadly = "{\"_orbDamage\":1000}";

        private static RoomRig Playing(int players = 1, int waves = 5, string settings = "{}", int seed = 1,
            int primary = RoomRig.Pistol)
        {
            var rig = new RoomRig(180, 0, RoomMode.Survival, waves, settings, seed);
            for (int i = 0; i < players; i++) rig.Join((ulong)i, "P" + i, primary);
            rig.Play(Enumerable.Range(0, players).Select(i => (ulong)i).ToArray());
            return rig;
        }

        /// <summary>Bắn vào chỗ màn hình của người 0 đang hiện robot.</summary>
        private static void ShootEnemy(RoomRig rig, RoomEnemy enemy, int weapon = RoomRig.Pistol)
        {
            RoomClient me = rig.Clients[0];
            Assert.IsTrue(me.TryGetPose(enemy, rig.Now, out Pose target));
            var eye = new Vector3(0f, 1.4f, 0f);
            me.SendShot(weapon, eye, (target.position - eye).normalized, rig.Now);
        }

        /// <summary>Hạ mọi robot của đợt bằng tay chủ phòng, bỏ qua tốc độ bắn.</summary>
        private static void ClearWave(RoomRig rig)
        {
            int wave = rig.Server.State.Wave;
            Until(rig, 60, () =>
            {
                foreach (RoomEnemy enemy in rig.Clients[0].Enemies.ToArray())
                    if (Director(rig).Strike(enemy.Id, 0, RoomRig.Pistol, 10000f)) rig.Player(0).Kills++;
                return rig.Server.State.WavesCleared == wave;
            });
        }

        private static void Until(RoomRig rig, double seconds, Func<bool> done)
        {
            double end = rig.Now + seconds;
            while (!done())
            {
                Assert.Less(rig.Now, end, "chờ quá lâu");
                rig.Run(1.0 / 60);
            }
        }

        private static SurvivalDirector Director(RoomRig rig) => (SurvivalDirector)typeof(RoomServer)
            .GetField("_survival", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
            .GetValue(rig.Server);

        [Test]
        public void HostAlone_CanStart_AndTheFirstWaveComesAtOnce()
        {
            RoomRig rig = Playing(settings: k_Peaceful);
            RoomState seen = rig.Clients[0].State;
            Assert.AreEqual(RoomPhase.Playing, seen.Phase);
            Assert.AreEqual(5, seen.Rules.Waves);
            Assert.AreEqual(1, seen.Wave);
            Assert.AreEqual(3, seen.EnemiesLeft);
            Assert.AreEqual(0, seen.NextWaveAt);
            Assert.AreEqual(1, seen.StandingCount);

            rig.Run(3);
            Assert.AreEqual(3, rig.Clients[0].Enemies.Count, "robot xuất hiện lần lượt cho đủ đợt");
            Assert.IsTrue(rig.Clients[0].Enemies.All(e => e.HealthRatio == 1f && e.Kind == 0));
            rig.Run(400);
            Assert.AreEqual(RoomPhase.Playing, rig.Server.State.Phase, "không giới hạn giờ");
        }

        [Test]
        public void Waves_GrowWithProgressAndPlayers()
        {
            var settings = ScriptableObject.CreateInstance<SurvivalSettings>();
            Assert.AreEqual(3, settings.CountFor(1, 1));
            Assert.AreEqual(5, settings.CountFor(1, 2));
            Assert.AreEqual(6, settings.CountFor(3, 1));
            Assert.AreEqual(34, settings.CountFor(8, 4));
            for (int wave = 2; wave <= 12; wave++)
            {
                Assert.Greater(settings.CountFor(wave, 1), settings.CountFor(wave - 1, 1));
                Assert.LessOrEqual(settings.FireSecondsFor(0, wave), settings.FireSecondsFor(0, wave - 1));
            }
            CollectionAssert.AreEqual(new[] { 4, 8 }, Enumerable.Range(1, 8).Where(w => settings.HasLeader(w, 8)));
            CollectionAssert.AreEqual(new[] { 4, 5 }, Enumerable.Range(1, 5).Where(w => settings.HasLeader(w, 5)));
            Assert.AreEqual(new[] { SurvivalMedal.None, SurvivalMedal.Bronze, SurvivalMedal.Silver, SurvivalMedal.Gold },
                new[] { 0, 3, 4, 8 }.Select(cleared => settings.MedalFor(cleared, 8)).ToArray());
        }

        [Test]
        public void Shots_WearRobotsDown_AndALatePacketDoesNotReviveThem()
        {
            RoomRig rig = Playing(2, settings: k_Peaceful);
            var hits = new List<EnemyHit>();
            rig.Clients[1].EnemyHitConfirmed += hits.Add;
            rig.Run(1);
            RoomEnemy enemy = rig.Clients[0].Enemies[0];
            int left = rig.Server.State.EnemiesLeft;

            ShootEnemy(rig, enemy);
            rig.Run(0.3);
            Assert.AreEqual(22f / 40f, enemy.HealthRatio, 0.01f);
            Assert.AreEqual(0, rig.Player(0).Kills);
            ShootEnemy(rig, enemy);
            rig.Run(0.3);
            ShootEnemy(rig, enemy);
            rig.Run(0.05);

            CollectionAssert.IsEmpty(rig.Rejected);
            Assert.AreEqual(new[] { 18f, 18f, 4f }, hits.Select(h => h.Damage).ToArray());
            Assert.AreEqual(new[] { false, false, true }, hits.Select(h => h.Killed).ToArray());
            Assert.IsTrue(hits.All(h => h.Shooter == 0 && h.Enemy == enemy.Id));
            Assert.AreEqual(1, rig.Clients[1].State.Find(0).Kills);
            Assert.AreEqual(left - 1, rig.Clients[1].State.EnemiesLeft);
            Assert.IsNull(rig.Clients[1].FindEnemy(enemy.Id));

            using var late = new FastBufferWriter(64, Allocator.Temp);
            late.WriteValueSafe((byte)DownKind.Enemies);
            late.WriteValueSafe(rig.Now + 0.001);
            late.WriteValueSafe((byte)1);
            late.WriteValueSafe(enemy.Id);
            late.WriteValueSafe((byte)0);
            late.WriteValueSafe((byte)10);
            late.WriteValueSafe(Vector3.one);
            late.WriteValueSafe(0f);
            rig.Send(1, late, false);
            Assert.IsNull(rig.Clients[1].FindEnemy(enemy.Id), "robot đã vỡ không hiện lại");
        }

        [Test]
        public void Orb_HurtsThePlayerItReaches_UnlessShot()
        {
            RoomRig rig = Playing();
            RoomClient me = rig.Clients[0];
            var ended = new List<OrbGone>();
            me.OrbEnded += ended.Add;
            Until(rig, 8, () => me.Orbs.Count > 0);
            RoomOrb orb = me.Orbs[0];
            var eye = new Vector3(0f, 1.4f, 0f);
            // Cầu bay chậm nên bắn theo chỗ đang thấy là trúng.
            me.SendShot(RoomRig.Pistol, eye, (orb.At(rig.Now) - eye).normalized, rig.Now);
            Assert.AreEqual(OrbEnd.Shot, ended.Single().End);
            Assert.AreEqual(orb.Id, ended[0].Id);
            Assert.AreEqual(0, ended[0].Slot);
            Assert.IsFalse(me.Orbs.Any(o => o.Id == orb.Id));
            CollectionAssert.IsEmpty(rig.Hits);

            Until(rig, 20, () => rig.Hits.Count > 0);
            PlayerHit hit = rig.Hits[0];
            Assert.AreEqual(RoomPlayer.EnemySlot, hit.Shooter);
            Assert.AreEqual(0, hit.Victim);
            Assert.AreEqual(20f, hit.Damage);
            Assert.AreEqual(80f, me.Me.Health);
            Assert.AreEqual(OrbEnd.HitPlayer, ended.Last().End);
            Assert.AreEqual(0, rig.Player(0).Kills);
        }

        [Test]
        public void Teammates_CannotHurtEachOther()
        {
            RoomRig rig = Playing(2, settings: k_Peaceful, primary: RoomRig.Cannon);
            rig.ShootAt(0, 1, RoomRig.Cannon);
            rig.ShootAt(0, 1, RoomRig.Rifle);
            rig.Run(2);
            CollectionAssert.IsEmpty(rig.Rejected);
            CollectionAssert.IsEmpty(rig.Hits);
            Assert.AreEqual(100f, rig.Player(1).Health);
        }

        [Test]
        public void Blast_HitsRobotsAndOrbsNearby()
        {
            RoomRig rig = Playing(settings: "{\"_apartMeters\":0}", primary: RoomRig.Cannon);
            RoomClient me = rig.Clients[0];
            var ended = new List<OrbGone>();
            var hits = new List<EnemyHit>();
            me.OrbEnded += ended.Add;
            me.EnemyHitConfirmed += hits.Add;
            Until(rig, 8, () => me.Orbs.Count > 0);
            // Cầu vừa rời nòng còn ở sát robot, nên phát đạn trúng cầu làm robot bị nổ lây.
            Vector3 orb = me.Orbs[0].At(rig.Now);
            Director(rig).Blast(orb, me.Orbs[0].Id, 0, RoomRig.Cannon, rig.Weapons[RoomRig.Cannon]);
            Assert.AreEqual(OrbEnd.Shot, ended.Single().End);
            Assert.GreaterOrEqual(hits.Count, 1);

            hits.Clear();
            RoomEnemy enemy = me.Enemies.First();
            ShootEnemy(rig, enemy, RoomRig.Cannon);
            Until(rig, 2, () => rig.Explosions.Count > 0);
            Assert.IsTrue(hits.Any(h => h.Enemy == enemy.Id && h.Killed), "đạn nổ trúng thẳng robot bay chậm");
            Assert.GreaterOrEqual(rig.Player(0).Kills, 1);
        }

        [Test]
        public void Fallen_StayDownUntilTheWaveIsCleared()
        {
            RoomRig rig = Playing(2, settings: k_Deadly, seed: 3);
            Until(rig, 40, () => rig.Server.State.StandingCount == 1);
            Assert.AreEqual(RoomPhase.Playing, rig.Server.State.Phase);
            RoomPlayer fallen = rig.Server.State.Players.Single(p => !p.IsAlive);
            Assert.AreEqual(1, fallen.Deaths);
            Assert.AreEqual(1, rig.Clients[0].State.StandingCount);

            ClearWave(rig);
            RoomState seen = rig.Clients[1].State;
            Assert.AreEqual(2, seen.StandingCount);
            Assert.IsTrue(seen.Players.All(p => p.Health == 100f));
            Assert.AreEqual(1, seen.WavesCleared);
            Assert.AreEqual(rig.Now + 5, seen.NextWaveAt, 0.1);
            CollectionAssert.IsEmpty(rig.Clients[1].Orbs, "hết đợt thì cầu tan");

            rig.Run(4.8);
            Assert.AreEqual(1, rig.Server.State.Wave);
            rig.Run(0.3);
            Assert.AreEqual(2, rig.Clients[1].State.Wave);
            Assert.AreEqual(0, rig.Clients[1].State.NextWaveAt);
            Assert.AreEqual(7, rig.Clients[1].State.EnemiesLeft);
        }

        [Test]
        public void Match_IsLostTheMomentNobodyStands()
        {
            RoomRig rig = Playing(2, settings: k_Deadly);
            int standing = 2;
            Until(rig, 60, () =>
            {
                standing = rig.Server.State.StandingCount;
                Assert.AreEqual(standing > 0, rig.Server.State.Phase == RoomPhase.Playing);
                return standing == 0;
            });
            RoomState seen = rig.Clients[1].State;
            Assert.AreEqual(RoomPhase.Ended, seen.Phase);
            Assert.AreEqual(0, seen.WavesCleared);
            Assert.IsFalse(seen.IsWinner(seen.Find(0)));
            CollectionAssert.IsEmpty(rig.Clients[1].Enemies);
            CollectionAssert.IsEmpty(rig.Clients[1].Orbs);

            // Chơi lại từ đợt 1.
            rig.Server.ReturnToLobby();
            rig.Play(0, 1);
            Assert.AreEqual(1, rig.Server.State.Wave);
            Assert.AreEqual(2, rig.Server.State.StandingCount);
        }

        [Test]
        public void Match_IsWonAfterTheLastWave()
        {
            RoomRig rig = Playing(waves: 5, settings: k_Peaceful);
            for (int wave = 1; wave <= 5; wave++)
            {
                Until(rig, 6, () => rig.Server.State.Wave == wave && rig.Server.State.NextWaveAt == 0);
                if (wave == 4)
                {
                    rig.Run(0.2);
                    Assert.AreEqual(2, rig.Clients[0].Enemies[0].Kind, "chỉ huy ra trước");
                }
                ClearWave(rig);
            }
            RoomState seen = rig.Clients[0].State;
            Assert.AreEqual(RoomPhase.Ended, seen.Phase);
            Assert.AreEqual(5, seen.WavesCleared);
            Assert.IsTrue(seen.IsWinner(seen.Find(0)));
        }

        [Test]
        public void Robots_StayInTheArena_AndRarelyComeClose()
        {
            RoomRig rig = Playing(waves: 12, settings: k_Peaceful);
            ArenaSize arena = rig.Server.State.Arena;
            var player = new Vector2(0f, 0f);
            int samples = 0, close = 0;
            for (int second = 0; second < 120; second++)
            {
                rig.Run(1);
                foreach (RoomEnemy enemy in rig.Clients[0].Enemies)
                {
                    rig.Clients[0].TryGetPose(enemy, rig.Now, out Pose pose);
                    Vector3 p = pose.position;
                    Assert.LessOrEqual(Mathf.Abs(p.x), arena.Width / 2f);
                    Assert.That(p.z, Is.InRange(0f, arena.Length));
                    Assert.That(p.y, Is.InRange(1.2f, 2f));
                    samples++;
                    if (Vector2.Distance(new Vector2(p.x, p.z), player) < 1f) close++;
                }
            }
            Assert.Greater(samples, 300);
            Assert.Less(close, samples * 0.03f, "robot bay sát người chơi quá nhiều");
        }

        [Test]
        public void LostConnection_CountsAsStandingOnlyForAWhile()
        {
            RoomRig rig = Playing(2, settings: k_Deadly);
            // Chủ phòng gục trước, bạn chơi rớt mạng.
            rig.Drop(1);
            Until(rig, 9, () => !rig.Player(0).IsAlive);
            Assert.AreEqual(RoomPhase.Playing, rig.Server.State.Phase, "chờ người vừa rớt mạng");
            rig.Run(10);
            Assert.AreEqual(RoomPhase.Ended, rig.Server.State.Phase);
        }

        [Test]
        public void Reconnect_ShowsOrbsAlreadyInTheAir()
        {
            RoomRig rig = Playing(2, settings: "{\"_orbDamage\":0}");
            Guid token = rig.Tokens[1];
            rig.Drop(1);
            Until(rig, 10, () => rig.Clients[0].Orbs.Count > 0);
            RoomOrb orb = rig.Clients[0].Orbs[0];
            Assert.AreEqual(JoinResult.Accepted, rig.Join(8, token: token));
            rig.Run(0.1);
            RoomOrb seen = rig.Clients[8].Orbs.Single(o => o.Id == orb.Id);
            Assert.Less(Vector3.Distance(orb.At(rig.Now), seen.At(rig.Now)), 0.001f);
            Assert.AreEqual(rig.Clients[0].Enemies.Count, rig.Clients[8].Enemies.Count);
        }
    }
}
