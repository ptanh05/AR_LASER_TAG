using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using ARLaserTag.Gameplay;
using ARLaserTag.Multiplayer;
using ARLaserTag.Weapons;
using NUnit.Framework;
using Unity.Collections;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;

namespace ARLaserTag.Tests.EditMode
{
    /// <summary>Phòng chơi chạy trong bộ nhớ: đúng luật và đúng gói tin thật, chỉ thay đường truyền.</summary>
    internal sealed class RoomRig : IServerOutput
    {
        private sealed class Uplink : IClientOutput
        {
            public RoomRig Rig;
            public ulong Id;

            public void Send(FastBufferWriter data, bool reliable)
            {
                using var reader = new FastBufferReader(data.ToArray(), Allocator.Temp);
                Rig.Server.OnMessage(Id, reader, Rig.Now);
            }
        }

        public const int Pistol = 0, Rifle = 1, Plasma = 2, Cannon = 3, Sniper = 4, Dual = 5;

        public readonly MultiplayerSettings Settings = ScriptableObject.CreateInstance<MultiplayerSettings>();
        public readonly IReadOnlyList<WeaponDefinition> Weapons = AssetDatabase
            .LoadAssetAtPath<WeaponSettings>("Assets/_Project/ScriptableObjects/WeaponSettings.asset").Weapons;
        public readonly RoomServer Server;
        public readonly Dictionary<ulong, RoomClient> Clients = new Dictionary<ulong, RoomClient>();
        public readonly Dictionary<ulong, Guid> Tokens = new Dictionary<ulong, Guid>();
        public readonly List<ulong> Kicked = new List<ulong>();
        public readonly List<ShotVerdict> Rejected = new List<ShotVerdict>();
        public readonly List<PlayerHit> Hits = new List<PlayerHit>();
        public readonly List<ShotSeen> Shots = new List<ShotSeen>();
        public readonly List<ExplosionSeen> Explosions = new List<ExplosionSeen>();
        public double Now = 100;

        public RoomRig(int duration = 180, int killLimit = 0, RoomMode mode = RoomMode.FreeForAll,
            int waves = 0, string survival = "{}", int seed = 1)
        {
            Settings.Survival = ScriptableObject.CreateInstance<SurvivalSettings>();
            JsonUtility.FromJsonOverwrite(survival, Settings.Survival);
            Server = new RoomServer(Settings, Weapons, "1", new RoomRules(duration, killLimit, mode, waves),
                new ArenaSize(4f, 5f), this, new System.Random(seed));
            Server.ShotRejected += (_, verdict) => Rejected.Add(verdict);
        }

        public void Send(ulong client, FastBufferWriter data, bool reliable)
        {
            using var reader = new FastBufferReader(data.ToArray(), Allocator.Temp);
            if (Clients.TryGetValue(client, out RoomClient room)) room.OnMessage(reader, Now);
        }

        public void Broadcast(List<ulong> clients, FastBufferWriter data, bool reliable)
        {
            foreach (ulong client in clients.ToArray()) Send(client, data, reliable);
        }

        public void Kick(ulong client) => Kicked.Add(client);

        public JoinResult Join(ulong id, string name = "An", int primary = Pistol, int secondary = Rifle,
            Guid? token = null, string version = "1")
        {
            Tokens[id] = token ?? Guid.NewGuid();
            byte[] packet = new JoinRequest(version, Tokens[id], name, 2, primary, secondary).ToBytes();
            JoinResult result = Server.TryJoin(id, JoinRequest.FromBytes(packet), Now);
            if (result != JoinResult.Accepted) return result;
            var client = new RoomClient(Settings, new Uplink { Rig = this, Id = id });
            Clients[id] = client;
            if (Clients.Count == 1)
            {
                client.HitConfirmed += Hits.Add;
                client.ShotFired += Shots.Add;
                client.Exploded += Explosions.Add;
            }
            Server.OnConnected(id);
            Server.Tick(Now);
            return result;
        }

        public void Drop(ulong id)
        {
            Clients.Remove(id);
            Server.OnDisconnected(id, Now);
        }

        /// <summary>Cho thời gian trôi theo từng khung hình 60 Hz.</summary>
        public void Run(double seconds)
        {
            double end = Now + seconds;
            while (Now < end - 1e-6)
            {
                Now = Math.Min(end, Now + 1.0 / 60);
                Server.Tick(Now);
            }
        }

        public void Place(ulong id, Vector3 position, float yaw = 0f)
        {
            Now += Settings.PoseInterval + 0.001;
            Clients[id].SendPose(new Pose(position, Quaternion.Euler(0f, yaw, 0f)), true, Now);
            Server.Tick(Now);
        }

        /// <summary>Vào trận: người 0 ở (0, 1.4, 0) nhìn về +Z, những người sau cách nhau 1,5 m và quay mặt lại.</summary>
        public void Play(params ulong[] ids)
        {
            foreach (ulong id in ids)
            {
                Clients[id].SendCalibrated(true);
                Clients[id].SendReady(true);
            }
            Assert.IsTrue(Server.TryStartMatch(), "không bắt đầu được trận");
            Run(Settings.CountdownSeconds + 0.1);
            for (int i = 0; i < ids.Length; i++)
                Place(ids[i], new Vector3(i == 0 ? 0f : (i - 1) * 1.5f, 1.4f, i == 0 ? 0f : 3f), i == 0 ? 0f : 180f);
            Run(0.3);
        }

        public static RoomRig TwoPlaying(int primary = Pistol, int secondary = Rifle, int killLimit = 0,
            int duration = 180)
        {
            var rig = new RoomRig(duration, killLimit);
            rig.Join(0, "An", primary, secondary);
            rig.Join(1, "Bình");
            rig.Play(0, 1);
            return rig;
        }

        /// <summary>Người <paramref name="from"/> bắn thẳng vào ngực người <paramref name="to"/>.</summary>
        public void ShootAt(ulong from, ulong to, int weapon)
        {
            Clients[from].TryGetPose((int)from, Now + 1, out Pose me);
            Clients[from].TryGetPose((int)to, Now + 1, out Pose target);
            Vector3 chest = new PlayerBody(target, Settings).Foot + Vector3.up * 1.2f;
            Clients[from].SendShot(weapon, me.position, (chest - me.position).normalized, Now);
        }

        public RoomPlayer Player(int slot) => Server.State.Find(slot);
    }

    public class RoomLobbyTests
    {
        [Test]
        public void Join_GivesSlotsAndSharesTheRoom()
        {
            var rig = new RoomRig();
            rig.Join(0, "An");
            rig.Join(7, "<b>Bình</b>", RoomRig.Sniper, RoomRig.Plasma);

            RoomClient guest = rig.Clients[7];
            Assert.AreEqual(1, guest.Slot);
            Assert.AreEqual(2, guest.State.Players.Count);
            Assert.AreEqual("An", guest.State.Find(0).Name);
            Assert.AreEqual(RoomRig.Sniper, guest.Me.Primary);
            StringAssert.DoesNotContain("<", guest.Me.Name);
            Assert.AreEqual(5f, guest.State.Arena.Length);
            Assert.AreEqual(2, rig.Clients[0].State.Players.Count);
        }

        [Test]
        public void Join_NumbersPlayersWithTheSameName()
        {
            var rig = new RoomRig();
            rig.Join(0, "Người chơi");
            rig.Join(1, "Người chơi");
            rig.Join(2, "NGƯỜI CHƠI");
            Assert.AreEqual("Người chơi 2", rig.Clients[1].Me.Name);
            Assert.AreEqual("NGƯỜI CHƠI 3", rig.Clients[2].Me.Name);

            // Tên dài nhất vẫn phải nằm trong giới hạn sau khi thêm số.
            var full = new RoomRig();
            full.Join(0, "abcdefghijklmnop");
            full.Join(1, "abcdefghijklmnop");
            Assert.AreEqual("abcdefghijklmn 2", full.Clients[1].Me.Name);

            // Người cũ rời đi thì tên đó dùng lại được.
            full.Drop(1);
            full.Join(3, "abcdefghijklmnop");
            Assert.AreEqual("abcdefghijklmn 2", full.Clients[3].Me.Name);
        }

        [Test]
        public void Join_RefusesWrongVersionFullRoomAndRunningMatch()
        {
            var rig = new RoomRig();
            Assert.AreEqual(JoinResult.WrongVersion, rig.Join(9, version: "2"));
            Assert.AreEqual(JoinResult.WrongVersion, rig.Server.TryJoin(9, JoinRequest.FromBytes(new byte[] { 9 }), 0));
            for (ulong i = 0; i < 4; i++) Assert.AreEqual(JoinResult.Accepted, rig.Join(i));
            Assert.AreEqual(JoinResult.RoomFull, rig.Join(5));

            RoomRig playing = RoomRig.TwoPlaying();
            Assert.AreEqual(JoinResult.InMatch, playing.Join(5));
        }

        [Test]
        public void LeavingLobby_FreesTheSlot()
        {
            var rig = new RoomRig();
            rig.Join(0);
            rig.Join(1);
            rig.Join(2);
            rig.Drop(1);
            rig.Join(3);
            Assert.AreEqual(1, rig.Clients[3].Slot);
            Assert.AreEqual(3, rig.Server.State.Players.Count);
        }

        [Test]
        public void Start_NeedsTwoCalibratedPlayersAndReadyGuests()
        {
            var rig = new RoomRig();
            rig.Join(0);
            rig.Clients[0].SendCalibrated(true);
            Assert.IsFalse(rig.Server.TryStartMatch(), "một mình");

            rig.Join(1);
            rig.Clients[1].SendReady(true);
            Assert.IsFalse(rig.Player(1).Ready, "chưa căn chỉnh thì không được sẵn sàng");
            rig.Clients[1].SendCalibrated(true);
            Assert.IsFalse(rig.Server.TryStartMatch(), "khách chưa sẵn sàng");
            rig.Clients[1].SendReady(true);
            Assert.IsTrue(rig.Server.State.CanStart);

            rig.Clients[1].SendCalibrated(false);
            Assert.IsFalse(rig.Server.State.CanStart, "mất căn chỉnh thì mất luôn sẵn sàng");
        }

        [Test]
        public void Loadout_RejectsUnknownOrDuplicateWeapons()
        {
            var rig = new RoomRig();
            rig.Join(0);
            rig.Clients[0].SendLoadout(RoomRig.Cannon, RoomRig.Dual);
            Assert.AreEqual(RoomRig.Cannon, rig.Player(0).Primary);
            rig.Clients[0].SendLoadout(200, RoomRig.Dual);
            rig.Clients[0].SendLoadout(RoomRig.Dual, RoomRig.Dual);
            Assert.AreEqual(RoomRig.Cannon, rig.Player(0).Primary);
        }

        [Test]
        public void BrokenPackets_AreReportedAsBadPackets()
        {
            var rig = new RoomRig();
            rig.Join(0);
            var random = new System.Random(5);
            for (int i = 0; i < 500; i++)
            {
                var bytes = new byte[1 + random.Next(40)];
                random.NextBytes(bytes);
                using var reader = new FastBufferReader(bytes, Allocator.Temp);
                try
                {
                    rig.Server.OnMessage(0, reader, rig.Now);
                }
                catch (Exception e)
                {
                    Assert.IsTrue(RoomProtocol.IsBadPacket(e), e.ToString());
                }
            }
            rig.Server.Tick(rig.Now + 1);
        }
    }

    public class RoomMatchTests
    {
        [Test]
        public void Shot_HitsAndBothSidesSeeTheSameHealth()
        {
            RoomRig rig = RoomRig.TwoPlaying();
            rig.ShootAt(0, 1, RoomRig.Pistol);
            rig.Run(0.05);

            CollectionAssert.IsEmpty(rig.Rejected);
            Assert.AreEqual(1, rig.Hits.Count);
            Assert.AreEqual(18f, rig.Hits[0].Damage);
            Assert.AreEqual(82f, rig.Clients[0].State.Find(1).Health);
            Assert.AreEqual(82f, rig.Clients[1].Me.Health);
            Assert.AreEqual(3f, rig.Shots[0].Distance, 0.1f);
        }

        [Test]
        public void Shot_ThatMisses_StopsAtTheFloor()
        {
            RoomRig rig = RoomRig.TwoPlaying();
            rig.Clients[0].SendShot(RoomRig.Pistol, new Vector3(0f, 1.4f, 0f), Vector3.down, rig.Now);
            Assert.AreEqual(1.4f, rig.Shots[0].Distance, 0.001f);
            CollectionAssert.IsEmpty(rig.Hits);
        }

        [Test]
        public void NearerPlayer_ShieldsTheOneBehind()
        {
            var rig = new RoomRig();
            for (ulong i = 0; i < 3; i++) rig.Join(i);
            rig.Play(0, 1, 2);
            rig.Place(2, new Vector3(0f, 1.4f, 1.5f), 180f);
            rig.Run(0.4);
            rig.ShootAt(0, 1, RoomRig.Pistol);
            Assert.AreEqual(2, rig.Hits.Single().Victim);
        }

        [Test]
        public void LagCompensation_UsesWhatTheShooterSaw()
        {
            RoomRig rig = RoomRig.TwoPlaying();
            Vector3 aim = new Vector3(0f, 1.2f, 3f) - new Vector3(0f, 1.4f, 0f);
            // Đối thủ vừa bước sang bên 1 m, nhưng màn hình người bắn còn hiện chỗ cũ.
            rig.Place(1, new Vector3(0f, 1.4f, 3f), 180f);
            rig.Place(1, new Vector3(1f, 1.4f, 3f), 180f);
            rig.Clients[0].SendShot(RoomRig.Pistol, new Vector3(0f, 1.4f, 0f), aim.normalized, rig.Now);
            Assert.AreEqual(1, rig.Hits.Count, "phải trúng chỗ người bắn nhìn thấy");

            rig.Run(0.5);
            rig.Clients[0].SendShot(RoomRig.Pistol, new Vector3(0f, 1.4f, 0f), aim.normalized, rig.Now - 5);
            Assert.AreEqual(1, rig.Hits.Count, "không được lùi giờ xa hơn giới hạn");
        }

        [Test]
        public void Cheats_AreRejected()
        {
            RoomRig rig = RoomRig.TwoPlaying();
            var here = new Vector3(0f, 1.4f, 0f);
            RoomClient me = rig.Clients[0];
            me.SendShot(RoomRig.Cannon, here, Vector3.forward, rig.Now);
            me.SendShot(RoomRig.Pistol, here + Vector3.forward * 2f, Vector3.forward, rig.Now);
            me.SendShot(RoomRig.Pistol, here, Vector3.zero, rig.Now);
            me.SendShot(RoomRig.Pistol, here, new Vector3(float.NaN, 0f, 1f), rig.Now);
            me.SendShot(RoomRig.Pistol, new Vector3(float.NaN, 0f, 0f), Vector3.forward, rig.Now);
            CollectionAssert.AreEqual(new[]
            {
                ShotVerdict.NotCarried, ShotVerdict.WrongPlace, ShotVerdict.BadAim, ShotVerdict.BadAim,
                ShotVerdict.BadAim
            }, rig.Rejected);
            CollectionAssert.IsEmpty(rig.Hits);
        }

        [Test]
        public void FireRateAndMagazine_AreEnforcedForEveryWeapon()
        {
            for (int weapon = 0; weapon < 6; weapon++)
            {
                RoomRig rig = RoomRig.TwoPlaying(weapon, (weapon + 1) % 6);
                WeaponDefinition definition = rig.Weapons[weapon];
                double start = rig.Now;
                while (rig.Now < start + 10)
                {
                    rig.Now += 0.01;
                    rig.Clients[0].SendShot(weapon, new Vector3(0f, 1.4f, 0f), Vector3.up, rig.Now);
                }
                double magazineSeconds = definition.MagazineSize / definition.ShotsPerSecond;
                double honest = 10 / (magazineSeconds + definition.ReloadSeconds) * definition.MagazineSize
                    + definition.MagazineSize;
                Assert.LessOrEqual(rig.Shots.Count, honest * 1.25, definition.Id);
            }
        }

        [Test]
        public void HonestShooter_IsNeverRejected_EvenOnAJitteryNetwork()
        {
            for (int index = 0; index < 6; index++)
            {
                RoomRig rig = RoomRig.TwoPlaying(index, (index + 1) % 6);
                var weapon = new WeaponState(rig.Weapons[index]);
                var random = new System.Random(3);
                var arrivals = new Queue<double>();
                double last = 0, start = rig.Now;
                for (double t = 0; t < 30; t += 1.0 / 30)
                {
                    int shots = weapon.Tick(1f / 30f, true);
                    // Gói tin cậy tới đúng thứ tự nhưng trễ bất kỳ tới 120 ms.
                    for (int i = 0; i < shots; i++) arrivals.Enqueue(last = Math.Max(last, t + random.NextDouble() * 0.12));
                    while (arrivals.Count > 0 && arrivals.Peek() <= t)
                    {
                        rig.Now = start + arrivals.Dequeue();
                        rig.Clients[0].SendShot(index, new Vector3(0f, 1.4f, 0f), Vector3.up, rig.Now);
                    }
                }
                CollectionAssert.IsEmpty(rig.Rejected, rig.Weapons[index].Id);
                Assert.Greater(rig.Shots.Count, 10);
            }
        }

        [Test]
        public void Kill_ScoresOnceThenRespawnsWithProtection()
        {
            RoomRig rig = RoomRig.TwoPlaying(RoomRig.Sniper);
            rig.ShootAt(0, 1, RoomRig.Sniper);
            rig.Run(1.5);
            rig.ShootAt(0, 1, RoomRig.Sniper);
            Assert.IsTrue(rig.Hits[1].Killed);
            Assert.AreEqual(25f, rig.Hits[1].Damage, "chỉ tính máu thật bị mất");
            Assert.AreEqual(1, rig.Player(0).Kills);
            Assert.AreEqual(1, rig.Player(1).Deaths);

            rig.Clients[1].SendShot(RoomRig.Pistol, new Vector3(0f, 1.4f, 3f), Vector3.back, rig.Now);
            Assert.AreEqual(ShotVerdict.Dead, rig.Rejected.Single());
            rig.Run(1.5);
            rig.ShootAt(0, 1, RoomRig.Sniper);
            Assert.AreEqual(2, rig.Hits.Count, "người đã bị hạ không nhận thêm đạn");

            rig.Run(rig.Settings.RespawnSeconds - 1.4);
            Assert.AreEqual(100f, rig.Player(1).Health);
            rig.ShootAt(0, 1, RoomRig.Sniper);
            Assert.IsTrue(rig.Hits[2].Blocked);
            Assert.AreEqual(100f, rig.Player(1).Health);

            rig.ShootAt(1, 0, RoomRig.Pistol);
            rig.Run(1.5);
            rig.ShootAt(0, 1, RoomRig.Sniper);
            Assert.AreEqual(25f, rig.Player(1).Health, "đã bắn thì hết bất tử");
        }

        [Test]
        public void Projectile_TravelsThenDamagesEveryoneNearTheBlast()
        {
            var rig = new RoomRig();
            rig.Join(0, primary: RoomRig.Cannon);
            rig.Join(1);
            rig.Join(2);
            rig.Play(0, 1, 2);
            rig.ShootAt(0, 1, RoomRig.Cannon);
            Assert.Greater(rig.Shots[0].Projectile, 0);
            CollectionAssert.IsEmpty(rig.Hits, "đạn bay cần thời gian");
            rig.Run(0.6);

            Assert.AreEqual(rig.Shots[0].Projectile, rig.Explosions.Single().Projectile);
            Assert.AreEqual(90f, rig.Hits.Single(h => h.Victim == 1).Damage);
            float splash = rig.Hits.Single(h => h.Victim == 2).Damage;
            Assert.That(splash, Is.InRange(27f, 70f), "người đứng cạnh bị văng");
            Assert.AreEqual(100f, rig.Player(0).Health);
        }

        [Test]
        public void Match_EndsOnTimeOrOnKillLimit()
        {
            RoomRig timed = RoomRig.TwoPlaying(duration: 10);
            timed.Run(10);
            Assert.AreEqual(RoomPhase.Ended, timed.Clients[1].State.Phase);

            RoomRig limited = RoomRig.TwoPlaying(RoomRig.Sniper, killLimit: 1);
            limited.ShootAt(0, 1, RoomRig.Sniper);
            limited.Run(1.5);
            limited.ShootAt(0, 1, RoomRig.Sniper);
            limited.Run(0.1);
            Assert.AreEqual(RoomPhase.Ended, limited.Server.State.Phase);
            Assert.AreEqual(1, limited.Server.State.RankOf(limited.Player(0)));
            Assert.AreEqual(0, limited.Server.State.Ranking()[0].Slot);

            limited.Server.ReturnToLobby();
            Assert.AreEqual(RoomPhase.Lobby, limited.Server.State.Phase);
            Assert.IsFalse(limited.Player(1).Ready);
            Assert.IsTrue(limited.Player(1).Calibrated);
        }

        [Test]
        public void Reconnect_KeepsSlotAndScore()
        {
            RoomRig rig = RoomRig.TwoPlaying(RoomRig.Sniper);
            rig.ShootAt(1, 0, RoomRig.Pistol);
            rig.ShootAt(0, 1, RoomRig.Sniper);
            rig.Run(1.5);
            rig.ShootAt(0, 1, RoomRig.Sniper);
            Guid token = rig.Tokens[1];
            rig.Drop(1);
            rig.Run(20);
            Assert.AreEqual(RoomPhase.Playing, rig.Server.State.Phase);
            Assert.IsFalse(rig.Player(1).Connected);

            Assert.AreEqual(JoinResult.Accepted, rig.Join(8, token: token));
            Assert.AreEqual(1, rig.Clients[8].Slot);
            Assert.AreEqual(1, rig.Clients[8].Me.Deaths);
            Assert.AreEqual(2, rig.Server.State.Players.Count);
            CollectionAssert.IsEmpty(rig.Kicked);
        }

        [Test]
        public void Reconnect_BeforeTheOldLineTimesOut_ReplacesIt()
        {
            RoomRig rig = RoomRig.TwoPlaying();
            Guid token = rig.Tokens[1];
            Assert.AreEqual(JoinResult.Accepted, rig.Join(8, token: token));
            CollectionAssert.AreEqual(new ulong[] { 1 }, rig.Kicked);
            rig.Server.OnDisconnected(1, rig.Now);
            Assert.IsTrue(rig.Player(1).Connected, "đường cũ đóng không được đá người đã nối lại");
        }

        [Test]
        public void Match_EndsWhenTheOpponentNeverComesBack()
        {
            RoomRig rig = RoomRig.TwoPlaying(duration: 600);
            rig.Drop(1);
            rig.Run(rig.Settings.ReconnectSeconds - 1);
            Assert.AreEqual(RoomPhase.Playing, rig.Server.State.Phase);
            rig.Run(1.1);
            Assert.AreEqual(RoomPhase.Ended, rig.Server.State.Phase);
            Assert.IsTrue(rig.Player(1).Left);
            rig.Server.ReturnToLobby();
            Assert.AreEqual(1, rig.Server.State.Players.Count);
        }
    }

    public class RoomTeamTests
    {
        /// <summary>An và Chi (0, 2) đội Xanh, Bình (1) đội Cam; An đứng đối diện Bình.</summary>
        private static RoomRig ThreePlaying(int primary = RoomRig.Sniper, int killLimit = 0, int duration = 180)
        {
            var rig = new RoomRig(duration, killLimit, RoomMode.Teams);
            for (ulong i = 0; i < 3; i++) rig.Join(i, primary: primary, secondary: RoomRig.Pistol);
            rig.Play(0, 1, 2);
            return rig;
        }

        private static void Kill(RoomRig rig, ulong from, ulong to)
        {
            int before = rig.Player((int)from).Kills;
            for (int i = 0; i < 12 && rig.Player((int)from).Kills == before; i++)
            {
                rig.ShootAt(from, to, RoomRig.Sniper);
                rig.Run(1.5);
            }
            Assert.AreEqual(before + 1, rig.Player((int)from).Kills, "phải hạ được");
        }

        [Test]
        public void Join_FillsTheSmallerTeam_AndEveryoneSeesTheSameTeams()
        {
            var rig = new RoomRig(mode: RoomMode.Teams);
            for (ulong i = 0; i < 4; i++) rig.Join(i);
            CollectionAssert.AreEqual(new[] { 0, 1, 0, 1 }, rig.Clients[3].State.Players.Select(p => p.Team));
            Assert.AreEqual(RoomMode.Teams, rig.Clients[3].State.Rules.Mode);
            rig.Drop(0);
            rig.Drop(2);
            rig.Join(5);
            Assert.AreEqual(0, rig.Clients[5].Me.Team);
        }

        [Test]
        public void SwitchTeam_OnlyForYourselfInTheLobby()
        {
            var rig = new RoomRig(mode: RoomMode.Teams);
            rig.Join(0);
            rig.Join(1);
            rig.Clients[1].SendTeam(0);
            rig.Server.Tick(rig.Now);
            Assert.AreEqual(0, rig.Clients[0].State.Find(1).Team);
            foreach (ulong id in new ulong[] { 0, 1 })
            {
                rig.Clients[id].SendCalibrated(true);
                rig.Clients[id].SendReady(true);
            }
            Assert.IsFalse(rig.Server.TryStartMatch(), "một đội không có ai thì không bắt đầu được");
            rig.Clients[1].SendTeam(1);
            rig.Play(0, 1);
            rig.Clients[1].SendTeam(0);
            Assert.AreEqual(1, rig.Player(1).Team, "đang đấu thì không đổi đội được");

            var solo = new RoomRig();
            solo.Join(0);
            solo.Clients[0].SendTeam(1);
            Assert.AreEqual(0, solo.Player(0).Team, "không chia đội thì bỏ qua");
        }

        [Test]
        public void Ally_IsNotHurt_AndDoesNotShieldTheEnemy()
        {
            RoomRig rig = ThreePlaying();
            rig.ShootAt(0, 2, RoomRig.Sniper);
            CollectionAssert.IsEmpty(rig.Hits);
            Assert.AreEqual(100f, rig.Player(2).Health);

            rig.Run(1.5);
            rig.Place(2, new Vector3(0f, 1.4f, 1.5f), 180f);
            rig.Run(0.4);
            rig.ShootAt(0, 1, RoomRig.Sniper);
            Assert.AreEqual(1, rig.Hits.Single().Victim, "tia bắn xuyên qua đồng đội");
            CollectionAssert.IsEmpty(rig.Rejected);
        }

        [Test]
        public void Blast_SparesAllies()
        {
            RoomRig rig = ThreePlaying(RoomRig.Cannon);
            rig.ShootAt(0, 1, RoomRig.Cannon);
            rig.Run(0.6);
            Assert.AreEqual(1, rig.Hits.Single().Victim);
            Assert.AreEqual(100f, rig.Player(2).Health);
        }

        [Test]
        public void TeamLimit_AddsUpBothPlayers_AndNamesTheWinner()
        {
            RoomRig rig = ThreePlaying(killLimit: 2);
            Kill(rig, 0, 1);
            Assert.AreEqual(RoomPhase.Playing, rig.Server.State.Phase);
            rig.Run(rig.Settings.RespawnSeconds + rig.Settings.SpawnProtectionSeconds);
            rig.Place(2, new Vector3(1.5f, 1.4f, 0f));
            rig.Run(0.4);
            Kill(rig, 2, 1);
            RoomState seen = rig.Clients[1].State;
            Assert.AreEqual(RoomPhase.Ended, seen.Phase);
            Assert.AreEqual(2, seen.TeamScore(0));
            Assert.AreEqual(0, seen.WinningTeam);
            Assert.IsTrue(seen.IsWinner(seen.Find(2)));
            Assert.IsFalse(seen.IsWinner(seen.Find(1)));

            rig.Server.ReturnToLobby();
            Assert.AreEqual(1, rig.Player(1).Team, "về phòng chờ vẫn giữ đội");
            rig.Play(0, 1, 2);
            Assert.AreEqual(-1, rig.Clients[1].State.WinningTeam);
        }

        [Test]
        public void Time_EndsInADrawOrWithTheLeader()
        {
            RoomRig draw = ThreePlaying(duration: 5);
            draw.Run(5);
            Assert.AreEqual(RoomPhase.Ended, draw.Server.State.Phase);
            Assert.AreEqual(-1, draw.Clients[0].State.WinningTeam);
            Assert.IsFalse(draw.Server.State.IsWinner(draw.Player(0)));

            RoomRig ahead = ThreePlaying(duration: 10);
            Kill(ahead, 1, 0);
            ahead.Run(10);
            Assert.AreEqual(1, ahead.Clients[0].State.WinningTeam);
        }

        [Test]
        public void TeamThatLeavesForGood_Loses_ButOneMissingMateDoesNotEndIt()
        {
            RoomRig rig = ThreePlaying(duration: 600);
            rig.Drop(2);
            rig.Run(rig.Settings.ReconnectSeconds + 1);
            Assert.AreEqual(RoomPhase.Playing, rig.Server.State.Phase, "đội Xanh vẫn còn An");
            Kill(rig, 1, 0);
            rig.Drop(1);
            rig.Run(rig.Settings.ReconnectSeconds + 1);
            Assert.AreEqual(RoomPhase.Ended, rig.Server.State.Phase);
            Assert.AreEqual(0, rig.Server.State.WinningTeam, "đội bỏ đi thua dù đang dẫn điểm");
        }

        [Test]
        public void FreeForAll_WinnerIsAloneAtTheTop()
        {
            RoomRig rig = RoomRig.TwoPlaying(RoomRig.Sniper);
            Assert.IsFalse(rig.Server.State.IsWinner(rig.Player(0)), "hòa");
            Kill(rig, 0, 1);
            Assert.IsTrue(rig.Server.State.IsWinner(rig.Player(0)));
            Assert.IsFalse(rig.Server.State.IsWinner(rig.Player(1)));
        }
    }

    public class RoomPieceTests
    {
        [Test]
        public void Code_RoundTripsEveryKindOfPrivateAddress()
        {
            var random = new System.Random(1);
            for (int i = 0; i < 2000; i++)
            {
                var address = new IPAddress(new[]
                    { (byte)(1 + random.Next(223)), (byte)random.Next(256), (byte)random.Next(256), (byte)random.Next(256) });
                string code = RoomCode.Encode(address);
                Assert.AreEqual(RoomCode.Length, code.Length);
                Assert.IsTrue(RoomCode.TryDecode(RoomCode.Pretty(code).ToLowerInvariant(), out IPAddress back));
                Assert.AreEqual(address, back);
            }
        }

        [Test]
        public void Join_OnlyReachesTheLocalNetwork()
        {
            IPAddress mine = IPAddress.Parse("192.168.1.7");
            foreach (string near in new[] { "192.168.1.9", "10.0.2.2", "172.16.4.1", "169.254.3.3", "127.0.0.1" })
                Assert.IsTrue(LocalNetwork.IsNearby(IPAddress.Parse(near), mine), near);
            foreach (string far in new[] { "8.8.8.8", "172.32.0.1", "192.169.1.9" })
                Assert.IsFalse(LocalNetwork.IsNearby(IPAddress.Parse(far), mine), far);
            Assert.IsTrue(LocalNetwork.IsNearby(IPAddress.Parse("113.22.8.9"), IPAddress.Parse("113.22.40.1")));
        }

        [Test]
        public void Code_AcceptsAddressAndRejectsNonsense()
        {
            Assert.IsTrue(RoomCode.TryDecode(" 10.0.2.2 ", out IPAddress address));
            Assert.AreEqual("10.0.2.2", address.ToString());
            foreach (string bad in new[] { null, "", "ABC", "ABCDEFGH", "ABC!EFG", "1.2.3", "300.1.1.1", "0000000" })
                Assert.IsFalse(RoomCode.TryDecode(bad, out _), bad);
        }

        [Test]
        public void Code_CatchesAWrongLastLetter()
        {
            string code = RoomCode.Encode(IPAddress.Parse("192.168.1.23"));
            int accepted = "0123456789ABCDEFGHJKMNPQRSTVWXYZ"
                .Count(c => c != code[6] && RoomCode.TryDecode(code.Substring(0, 6) + c, out _));
            Assert.LessOrEqual(accepted, 4);
        }

        [Test]
        public void Address_PrefersWifiAndSkipsMobileData()
        {
            var mask = IPAddress.Parse("255.255.255.0");
            LocalNetwork.Entry E(string name, string ip) => new LocalNetwork.Entry(name, IPAddress.Parse(ip), mask);
            Assert.AreEqual("192.168.1.7", LocalNetwork.Pick(new[]
                { E("rmnet_data0", "10.5.6.7"), E("wlan0", "192.168.1.7") }).ToString());
            Assert.AreEqual("192.168.43.1", LocalNetwork.Pick(new[]
                { E("rmnet0", "10.1.1.1"), E("ap0", "192.168.43.1") }).ToString());
            Assert.IsNull(LocalNetwork.Pick(new[] { E("lo", "127.0.0.1"), E("rmnet0", "10.1.1.1") }));
            Assert.AreEqual("192.168.1.255", LocalNetwork.BroadcastOf(IPAddress.Parse("192.168.1.7"), mask).ToString());
        }

        [Test]
        public void Notice_RoundTripsAndIgnoresOtherPrograms()
        {
            byte[] bytes = new RoomNotice
                { Port = 47777, Players = 2, MaxPlayers = 4, InLobby = true, Mode = RoomMode.Teams, HostName = "Bình", Version = "0.1" }.ToBytes();
            RoomNotice back = RoomNotice.FromBytes(bytes, bytes.Length);
            Assert.AreEqual("Bình", back.HostName);
            Assert.AreEqual(47777, back.Port);
            Assert.AreEqual(RoomMode.Teams, back.Mode);
            Assert.IsNull(RoomNotice.FromBytes(new byte[] { 1, 2, 3 }, 3));
            for (int length = 0; length < bytes.Length; length++) Assert.IsNull(RoomNotice.FromBytes(bytes, length));
        }

        [Test]
        public void Body_MatchesDenseSampling()
        {
            var settings = ScriptableObject.CreateInstance<MultiplayerSettings>();
            var body = new PlayerBody(new Pose(new Vector3(0.5f, 1.4f, 1f), Quaternion.Euler(20f, 40f, 0f)), settings);
            var random = new System.Random(2);
            float R(float range) => ((float)random.NextDouble() - 0.5f) * 2f * range;
            for (int i = 0; i < 3000; i++)
            {
                var origin = new Vector3(R(3f), 1f + R(1f), R(3f));
                Vector3 direction = new Vector3(R(1f), R(1f), R(1f)).normalized;
                if (direction.sqrMagnitude < 0.5f) continue;
                bool hit = body.TryHit(origin, direction, 6f, 0f, out float distance);
                float nearest = float.PositiveInfinity;
                for (float t = 0f; t < 6f; t += 0.01f) nearest = Mathf.Min(nearest, body.DistanceTo(origin + direction * t));
                if (hit) Assert.Less(body.DistanceTo(origin + direction * distance), 0.001f);
                else Assert.Greater(nearest, 0f);
                if (nearest <= 0f) Assert.IsTrue(hit);
            }
        }

        [Test]
        public void Body_StandsBehindThePhone()
        {
            var settings = ScriptableObject.CreateInstance<MultiplayerSettings>();
            var body = new PlayerBody(new Pose(new Vector3(0f, 1.4f, 0f), Quaternion.Euler(-30f, 0f, 90f)), settings);
            Assert.AreEqual(-0.3f, body.Foot.z, 0.001f);
            Assert.AreEqual(1.65f, body.Height, 0.001f);
        }

        [Test]
        public void History_InterpolatesAndIgnoresLatePackets()
        {
            var history = new PoseHistory(4);
            for (int i = 0; i < 6; i++) history.Add(i, new Pose(Vector3.right * i, Quaternion.identity));
            history.Add(3.5, new Pose(Vector3.up * 9f, Quaternion.identity));
            Assert.AreEqual(4, history.Count);
            history.TrySample(3.25, out Pose pose);
            Assert.AreEqual(3.25f, pose.position.x, 1e-4f);
            history.TrySample(0, out pose);
            Assert.AreEqual(2f, pose.position.x);
            history.TrySample(99, out pose);
            Assert.AreEqual(5f, pose.position.x);
        }

        [Test]
        public void State_StripsTextTagsFromNamesSentByHost()
        {
            var state = new RoomState { Rules = new RoomRules(180, 10), Arena = new ArenaSize(4f, 5f) };
            state.PlayerList.Add(new RoomPlayer { Slot = 0, Name = "<size=900>An" });
            state.PlayerList.Add(new RoomPlayer { Slot = 1, Name = "Người chơi 2" });
            var writer = new FastBufferWriter(512, Allocator.Temp, 4096);
            RoomProtocol.Write(ref writer, state);
            var reader = new FastBufferReader(writer.ToArray(), Allocator.Temp);
            writer.Dispose();
            RoomState read = RoomProtocol.ReadState(ref reader);
            reader.Dispose();
            Assert.AreEqual("size900An", read.PlayerList[0].Name);
            Assert.AreEqual("Người chơi 2", read.PlayerList[1].Name);
        }

        [Test]
        public void Clock_FollowsTheFastestPacket()
        {
            var clock = new HostClock();
            var random = new System.Random(4);
            for (double t = 0; t < 10; t += 0.033) clock.AddSample(t + 500, t + 0.01 + random.NextDouble() * 0.1);
            Assert.AreEqual(510 - 0.01, clock.ToHost(10), 0.01);
        }
    }
}
