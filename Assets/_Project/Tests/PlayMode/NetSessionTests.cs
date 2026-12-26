using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using ARLaserTag.Multiplayer;
using ARLaserTag.Weapons;
using NUnit.Framework;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace ARLaserTag.Tests.PlayMode
{
    /// <summary>Phòng chơi qua gói tin UDP thật trên một máy, có và không có Wi-Fi xấu.</summary>
    public class NetSessionTests
    {
        private const string k_Version = "1";
        private const int k_Pistol = 0;

        private readonly List<GameObject> _made = new List<GameObject>();
        private MultiplayerSettings _settings;
        private WeaponSettings _weapons;
        private int _port;

        [SetUp]
        public void SetUp()
        {
#if UNITY_EDITOR
            _weapons = AssetDatabase.LoadAssetAtPath<WeaponSettings>(
                "Assets/_Project/ScriptableObjects/WeaponSettings.asset");
#endif
            _settings = ScriptableObject.CreateInstance<MultiplayerSettings>();
            _port = SlowNetwork.FreePort();
            // Cổng dò phòng riêng để không nghe nhầm bài kiểm tra khác chạy cùng lúc trên máy này.
            Change($"\"_discoveryPort\":{SlowNetwork.FreePort()},\"_beaconSeconds\":0.2,\"_roomForgetSeconds\":1," +
                "\"_countdownSeconds\":0.5,\"_respawnSeconds\":1,\"_spawnProtectionSeconds\":0.2," +
                "\"_silenceSeconds\":1.5,\"_retrySeconds\":0.5,\"_connectSeconds\":1");
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            foreach (GameObject made in _made)
                if (made != null) UnityEngine.Object.Destroy(made);
            _made.Clear();
            UnityEngine.Object.Destroy(_settings);
            // NetworkManager được giữ thêm nửa giây để gói báo đóng phòng kịp đi.
            yield return new WaitForSecondsRealtime(0.6f);
        }

        [UnityTest]
        public IEnumerator Players_SeeEachOtherMove_OverBadWifi()
        {
            TestPlayer host = OpenRoom();
            SlowNetwork network = BadWifi();
            TestPlayer an = Make("An"), binh = Make("Bình");
            an.Join(network.Port, k_Version);
            binh.Join(network.Port, k_Version);
            yield return Until(() => an.IsIn && binh.IsIn && host.Client.State.Players.Count == 3, 10f, "Hai khách phải vào được");
            CollectionAssert.AreEquivalent(new[] { "Chủ", "An", "Bình" }, binh.Client.State.Players.Select(p => p.Name));
            yield return Wait(1f);

            float worstAtHost = 0f, worstAtGuest = 0f;
            double start = NetSession.Now;
            while (NetSession.Now - start < 4)
            {
                // Đi ngang với tốc độ 1 m/s, nhanh hơn mức cho phép trong phòng.
                float x = Mathf.PingPong((float)(NetSession.Now - start), 2f) - 1f;
                an.Pose = new Pose(new Vector3(x, 1.4f, 2f), Quaternion.Euler(0f, 180f, 0f));
                yield return null;
                if (NetSession.Now - start < 0.5) continue;
                worstAtHost = Mathf.Max(worstAtHost, Error(host, an));
                worstAtGuest = Mathf.Max(worstAtGuest, Error(binh, an));
            }
            Debug.Log($"[ARLT] Lệch vị trí lớn nhất khi đi 1 m/s: ở chủ phòng {worstAtHost:0.00} m, ở khách {worstAtGuest:0.00} m; " +
                $"trễ khứ hồi {an.Session.PingMilliseconds} ms, mất {network.Dropped}/{network.Dropped + network.Passed} gói.");
            Assert.Greater(network.Dropped, 0);
            Assert.Less(worstAtHost, 0.45f);
            Assert.Less(worstAtGuest, 0.6f);

            yield return Wait(0.6f);
            Assert.Less(Error(binh, an), 0.01f, "[ARLT] Đứng yên thì phải thấy đúng chỗ.");
        }

        [UnityTest]
        public IEnumerator Shots_HitMovingPlayer_WhereTheShooterSawThem_OverBadWifi()
        {
            TestPlayer host = OpenRoom();
            TestPlayer an = Make("An");
            an.Join(BadWifi().Port, k_Version);
            yield return StartMatch(host, an);

            double start = NetSession.Now;
            float nextShot = 0f;
            int fired = 0;
            while (NetSession.Now - start < 3)
            {
                float time = (float)(NetSession.Now - start);
                host.Pose = new Pose(new Vector3(Mathf.PingPong(time, 2f) - 1f, 1.5f, 0f), Quaternion.identity);
                yield return null;
                if (time < nextShot || !an.Client.TryGetPose(0, NetSession.Now, out Pose seen)) continue;
                nextShot = time + 0.3f;
                an.ShootAt(new PlayerBodyCenter(seen, _settings).Point);
                fired++;
            }
            yield return Wait(0.5f);
            int hits = an.Hits.Count(h => h.Shooter == an.Client.Slot);
            Debug.Log($"[ARLT] Bắn người đang đi 1 m/s qua Wi-Fi xấu: trúng {hits}/{fired} phát.");
            Assert.GreaterOrEqual(fired, 8);
            // Vài phát rơi vào lúc nạn nhân vừa bị hạ nên không tính.
            Assert.GreaterOrEqual(hits, fired / 2);
        }

        [UnityTest]
        public IEnumerator Guest_LosesWifi_ComesBackToTheSameSeatWithTheSameScore()
        {
            TestPlayer host = OpenRoom();
            SlowNetwork network = Track(SlowNetwork.Create(_port));
            TestPlayer an = Make("An");
            an.Join(network.Port, k_Version);
            yield return StartMatch(host, an);
            yield return KillHost(an);
            int slot = an.Client.Slot;
            Assert.AreEqual(1, an.Me.Kills);

            // Lỗi do gói mạng tự ghi khi nối lại không được lúc Wi-Fi còn đứt.
            LogAssert.ignoreFailingMessages = true;
            network.IsCut = true;
            yield return Until(() => an.Session.Status == SessionStatus.Reconnecting, 5f, "Khách phải biết mình mất kết nối");
            yield return Until(() => !host.Client.State.Find(slot).Connected, 5f, "Chủ phòng phải biết khách mất kết nối");
            Assert.AreEqual(RoomPhase.Playing, host.Client.State.Phase, "[ARLT] Trận vẫn tiếp tục.");
            yield return Wait(1.5f);

            network.IsCut = false;
            yield return Until(() => an.IsIn, 10f, "Có Wi-Fi lại thì phải tự vào lại phòng");
            LogAssert.ignoreFailingMessages = false;
            Assert.AreEqual(slot, an.Client.Slot);
            Assert.AreEqual(1, an.Me.Kills, "[ARLT] Điểm phải còn nguyên.");
            Assert.AreEqual(2, host.Client.State.Players.Count);
            Assert.IsNull(an.Ended);
            yield return KillHost(an);
            Assert.AreEqual(2, an.Me.Kills, "[ARLT] Nối lại xong phải bắn tiếp được.");
        }

        [UnityTest]
        public IEnumerator Guest_CannotReconnect_IsToldTheRoomIsLost()
        {
            Change("\"_reconnectSeconds\":2");
            TestPlayer host = OpenRoom();
            SlowNetwork network = Track(SlowNetwork.Create(_port));
            TestPlayer an = Make("An");
            an.Join(network.Port, k_Version);
            yield return StartMatch(host, an);
            LogAssert.ignoreFailingMessages = true;
            network.IsCut = true;
            yield return Until(() => an.Ended.HasValue, 12f, "Quá giờ nối lại thì phải thôi");
            LogAssert.ignoreFailingMessages = false;
            Assert.AreEqual(SessionEnd.Lost, an.Ended);
            Assert.AreEqual(SessionStatus.Offline, an.Session.Status);
            yield return Until(() => host.Client.State.Find(1).Left, 5f, "Chủ phòng phải bỏ chỗ của người mất hẳn");
        }

        [UnityTest]
        public IEnumerator HostLeaves_GuestIsToldAtOnce_AndTheRoomCanBeOpenedAgain()
        {
            TestPlayer host = OpenRoom();
            TestPlayer an = Make("An");
            an.Join(_port, k_Version);
            yield return Until(() => an.IsIn, 5f, "Khách phải vào được");

            host.Session.Leave();
            Assert.AreEqual(SessionEnd.Left, host.Ended);
            yield return Until(() => an.Ended.HasValue, 1.4f, "Khách phải được báo ngay, không đợi hết giờ im lặng");
            Assert.AreEqual(SessionEnd.HostClosed, an.Ended);

            yield return Wait(0.6f);
            Assert.IsTrue(host.Host(_port, k_Version, new RoomRules(180, 0)), "[ARLT] Phải mở lại phòng được ngay.");
            an.Join(_port, k_Version);
            yield return Until(() => an.IsIn, 5f, "Khách phải vào được phòng mới");
        }

        [UnityTest]
        public IEnumerator GuestLeaves_SeatIsFreedAtOnce()
        {
            TestPlayer host = OpenRoom();
            TestPlayer an = Make("An");
            an.Join(_port, k_Version);
            yield return Until(() => an.IsIn, 5f, "Khách phải vào được");
            an.Session.Leave();
            yield return Until(() => host.Client.State.Players.Count == 1, 1.4f, "Rời phòng thì phải trống chỗ ngay");
            Assert.AreEqual(SessionStatus.Online, host.Session.Status);
        }

        [UnityTest]
        public IEnumerator Room_RefusesWrongVersion_FullRoom_AndRunningMatch()
        {
            Change("\"_maxPlayers\":2");
            TestPlayer host = OpenRoom();
            TestPlayer old = Make("Cũ");
            old.Join(_port, "0");
            yield return Until(() => old.Ended.HasValue, 5f, "Phải bị từ chối");
            Assert.AreEqual(SessionEnd.WrongVersion, old.Ended);

            TestPlayer an = Make("An"), late = Make("Muộn");
            an.Join(_port, k_Version);
            yield return Until(() => an.IsIn, 5f, "Khách đúng phiên bản phải vào được");
            late.Join(_port, k_Version);
            yield return Until(() => late.Ended.HasValue, 5f, "Phải bị từ chối");
            Assert.AreEqual(SessionEnd.RoomFull, late.Ended);

            yield return StartMatch(host, an);
            late.Join(_port, k_Version);
            yield return Until(() => late.Ended.HasValue, 5f, "Phải bị từ chối");
            Assert.AreEqual(SessionEnd.InMatch, late.Ended);
            Assert.AreEqual(2, host.Client.State.Players.Count);
        }

        [UnityTest]
        public IEnumerator NoRoomAtAddress_IsReported()
        {
            LogAssert.ignoreFailingMessages = true;
            TestPlayer an = Make("An");
            an.Join(_port, k_Version);
            Assert.AreEqual(SessionStatus.Connecting, an.Session.Status);
            yield return Until(() => an.Ended.HasValue, 4f, "Không có phòng thì phải báo");
            Assert.AreEqual(SessionEnd.NotFound, an.Ended);

            an.Join(_port, k_Version);
            an.Session.Leave();
            Assert.AreEqual(SessionEnd.Left, an.Ended, "[ARLT] Hủy lúc đang kết nối phải dừng ngay.");
            yield return Wait(0.6f);
            LogAssert.ignoreFailingMessages = false;
        }

        [UnityTest]
        public IEnumerator PortInUse_CannotOpenRoom()
        {
            OpenRoom();
            LogAssert.ignoreFailingMessages = true;
            TestPlayer second = Make("Hai");
            Assert.IsFalse(second.Host(_port, k_Version, new RoomRules(180, 0)));
            Assert.AreEqual(SessionEnd.CannotHost, second.Ended);
            Assert.AreEqual(SessionStatus.Offline, second.Session.Status);
            yield return Wait(0.6f);
            LogAssert.ignoreFailingMessages = false;
        }

        [UnityTest]
        public IEnumerator Finder_HearsRoom_AndForgetsItWhenClosed()
        {
            using var finder = new RoomFinder(_settings.DiscoveryPort, _settings.RoomForgetSeconds);
            Assert.IsTrue(finder.Listening);
            TestPlayer host = OpenRoom();
            yield return Until(() => { finder.Tick(NetSession.Now); return finder.Rooms.Count == 1; }, 3f, "Phải nghe thấy phòng");
            RoomNotice room = finder.Rooms[0];
            Assert.AreEqual("Chủ", room.HostName);
            Assert.AreEqual(_port, room.Port);
            Assert.AreEqual(1, room.Players);
            Assert.IsTrue(room.InLobby);
            Assert.AreEqual(IPAddress.Loopback, room.Address);

            host.Session.Leave();
            yield return Until(() => { finder.Tick(NetSession.Now); return finder.Rooms.Count == 0; }, 3f, "Phòng đóng thì phải biến mất");
        }

        [UnityTest]
        public IEnumerator BrokenPacket_OnlyRemovesTheSender()
        {
            TestPlayer host = OpenRoom();
            TestPlayer an = Make("An"), bad = Make("Phá");
            an.Join(_port, k_Version);
            bad.Join(_port, k_Version);
            yield return Until(() => an.IsIn && bad.IsIn, 5f, "Hai khách phải vào được");

            LogAssert.Expect(LogType.Warning, new Regex("Bỏ một gói hỏng"));
            using (var junk = new FastBufferWriter(3, Allocator.Temp))
            {
                junk.WriteBytesSafe(new byte[] { 250, 1, 2 });
                bad.Session.Transport.GetComponent<NetworkManager>().CustomMessagingManager
                    .SendNamedMessage("arlt.up", NetworkManager.ServerClientId, junk);
            }
            yield return Until(() => host.Client.State.Players.Count == 2, 3f, "Phải đuổi máy gửi gói hỏng");
            Assert.IsTrue(an.IsIn);
            Assert.AreEqual(SessionStatus.Online, host.Session.Status);
            bad.Session.Leave();
        }

        // ---- Trợ giúp

        /// <summary>Giữa thân người theo cùng công thức chủ phòng dùng để tính trúng.</summary>
        private readonly struct PlayerBodyCenter
        {
            public PlayerBodyCenter(Pose phone, MultiplayerSettings settings)
            {
                var body = new PlayerBody(phone, settings);
                Point = body.Foot + Vector3.up * body.Height * 0.6f;
            }

            public Vector3 Point { get; }
        }

        private void Change(string fields) => JsonUtility.FromJsonOverwrite("{" + fields + "}", _settings);

        private TestPlayer Make(string name) => Track(TestPlayer.Create(name, _settings, _weapons));

        private T Track<T>(T made) where T : Component
        {
            _made.Add(made.gameObject);
            return made;
        }

        private TestPlayer OpenRoom()
        {
            TestPlayer host = Make("Chủ");
            Assert.IsTrue(host.Host(_port, k_Version, new RoomRules(180, 0)), "[ARLT] Phải mở được phòng.");
            return host;
        }

        // Trễ khứ hồi khoảng 80–120 ms và mất 5% số gói: tệ hơn Wi-Fi gia đình bình thường.
        // Mất lời đáp đầu tiên thì Unity Transport 2.7.5 không bao giờ báo cho máy khách là đã nối.
        [UnityTest]
        public IEnumerator Guest_GetsIn_WhenTheFirstReplyIsLost()
        {
            TestPlayer host = OpenRoom();
            Change("\"_connectSeconds\":5");
            SlowNetwork network = Track(SlowNetwork.Create(_port));
            network.LoseReplies = 1;
            TestPlayer an = Make("An");
            an.Join(network.Port, k_Version);
            yield return Until(() => an.IsIn, 4f, "Khách phải vào được ở lần thử sau");
            Assert.AreEqual(1, network.Dropped);
            yield return Until(() => host.Client.State.Players.Count == 2, 2f, "Chủ phòng chỉ thấy một khách");
        }

        private SlowNetwork BadWifi()
        {
            // Lời xin vào phòng cũng có thể mất, nên cần đủ thời gian để gửi lại như trong game.
            Change("\"_connectSeconds\":7,\"_retrySeconds\":2");
            SlowNetwork network = Track(SlowNetwork.Create(_port));
            network.Delay = 0.04f;
            network.Jitter = 0.02f;
            network.Loss = 0.05f;
            return network;
        }

        private IEnumerator StartMatch(TestPlayer host, TestPlayer guest)
        {
            guest.Pose = new Pose(new Vector3(0f, 1.5f, 3f), Quaternion.Euler(0f, 180f, 0f));
            yield return Until(() => guest.IsIn, 8f, "Khách phải vào được");
            host.Client.SendCalibrated(true);
            guest.Client.SendCalibrated(true);
            guest.Client.SendReady(true);
            yield return Until(() => host.Client.State.CanStart, 5f, "Phải bắt đầu được");
            Assert.IsTrue(host.Session.Server.TryStartMatch());
            yield return Until(() => guest.Client.State.Phase == RoomPhase.Playing, 5f, "Trận phải bắt đầu ở máy khách");
        }

        private IEnumerator KillHost(TestPlayer guest)
        {
            int before = guest.Me.Kills;
            double next = 0;
            yield return Until(() =>
            {
                if (NetSession.Now < next || !guest.Client.TryGetPose(0, NetSession.Now, out Pose seen)) return guest.Me.Kills > before;
                next = NetSession.Now + 0.3;
                guest.ShootAt(new PlayerBodyCenter(seen, _settings).Point, k_Pistol);
                return guest.Me.Kills > before;
            }, 8f, "Phải hạ được chủ phòng");
        }

        private static float Error(TestPlayer viewer, TestPlayer moving)
        {
            Assert.IsTrue(viewer.Client.TryGetPose(moving.Client.Slot, NetSession.Now, out Pose seen));
            return Vector3.Distance(seen.position, moving.Pose.position);
        }

        private static IEnumerator Wait(float seconds)
        {
            double end = NetSession.Now + seconds;
            while (NetSession.Now < end) yield return null;
        }

        private static IEnumerator Until(Func<bool> condition, float seconds, string what)
        {
            double end = NetSession.Now + seconds;
            while (!condition())
            {
                Assert.Less(NetSession.Now, end, $"[ARLT] Quá {seconds} giây: {what}.");
                yield return null;
            }
        }
    }
}
