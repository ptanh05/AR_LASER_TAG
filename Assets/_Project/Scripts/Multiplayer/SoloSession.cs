using System;
using System.Collections.Generic;
using ARLaserTag.Gameplay;
using ARLaserTag.Weapons;
using Unity.Collections;
using Unity.Netcode;

namespace ARLaserTag.Multiplayer
{
    /// <summary>
    /// Ván Sinh Tồn một mình: cùng luật <see cref="RoomServer"/> với phòng chơi, nhưng gói tin đi thẳng trong máy.
    /// Không mở cổng, không phát tin ra Wi-Fi. Đồng hồ chỉ chạy khi gọi <see cref="Tick"/> nên tạm dừng được.
    /// </summary>
    public sealed class SoloSession : IMatchSession
    {
        private const ulong k_Me = 0;

        private readonly JoinRequest _me;

        /// <param name="startsAt">Giờ ban đầu của đồng hồ; chỉ cần lớn hơn 0.</param>
        public SoloSession(MultiplayerSettings settings, SurvivalSettings survival, IReadOnlyList<WeaponDefinition> weapons,
            JoinRequest me, ArenaSize arena, double startsAt, Random random = null)
        {
            Settings = settings != null ? settings : throw new ArgumentNullException(nameof(settings));
            Survival = survival != null ? survival : throw new ArgumentNullException(nameof(survival));
            _me = me ?? throw new ArgumentNullException(nameof(me));
            Now = startsAt;

            var rules = new RoomRules(0, 0, RoomMode.Survival);
            Server = new RoomServer(settings, weapons, me.Version, rules, arena, new ToClient(this), random, survival);
            Client = new RoomClient(settings, new ToServer(this));
            if (Server.TryJoin(k_Me, me, Now) != JoinResult.Accepted)
                throw new InvalidOperationException("Không vào được ván một mình.");
            Server.OnConnected(k_Me);
            Server.Tick(Now);

            // Chỗ đứng trong sân đã có trước khi vào ván, nên không còn gì phải chờ.
            Client.SendCalibrated(true);
            if (!Server.TryStartMatch()) throw new InvalidOperationException("Không bắt đầu được ván một mình.");
            Server.Tick(Now);
        }

        public RoomServer Server { get; }
        public RoomClient Client { get; }
        public SessionStatus Status => SessionStatus.Online;
        public MultiplayerSettings Settings { get; }
        public SurvivalSettings Survival { get; }
        public bool IsHost => true;
        public int PingMilliseconds => 0;
        public double Now { get; private set; }

        public void Tick(float deltaTime)
        {
            Now += deltaTime;
            Server.Tick(Now);
        }

        /// <summary>
        /// Vào lại ván sau khi sân được đặt lại. Đi qua đúng luật nối lại của phòng chơi: được che chắn vài giây,
        /// quên vị trí cũ và nạp đầy súng, khớp với việc súng ở máy này cũng vừa được bật lại.
        /// </summary>
        public void Rejoin(ArenaSize arena)
        {
            Server.ReplaceArena(arena);
            Server.TryJoin(k_Me, _me, Now);
        }

        private sealed class ToClient : IServerOutput
        {
            private readonly SoloSession _session;
            public ToClient(SoloSession session) => _session = session;

            public void Send(ulong client, FastBufferWriter data, bool reliable)
            {
                using var reader = new FastBufferReader(data, Allocator.None);
                _session.Client.OnMessage(reader, _session.Now);
            }

            public void Broadcast(List<ulong> clients, FastBufferWriter data, bool reliable)
            {
                if (clients.Count > 0) Send(k_Me, data, reliable);
            }

            // Chỉ có một người, không ai để mời ra.
            public void Kick(ulong client) { }
        }

        private sealed class ToServer : IClientOutput
        {
            private readonly SoloSession _session;
            public ToServer(SoloSession session) => _session = session;

            public void Send(FastBufferWriter data, bool reliable)
            {
                using var reader = new FastBufferReader(data, Allocator.None);
                _session.Server.OnMessage(k_Me, reader, _session.Now);
            }
        }
    }
}
