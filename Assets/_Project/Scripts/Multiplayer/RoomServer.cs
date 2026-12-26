using System;
using System.Collections.Generic;
using ARLaserTag.Combat;
using ARLaserTag.Gameplay;
using ARLaserTag.Player;
using ARLaserTag.Weapons;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace ARLaserTag.Multiplayer
{
    /// <summary>
    /// Phòng chơi ở máy chủ phòng: nơi duy nhất quyết định ai trúng đạn, ai được điểm và khi nào hết trận.
    /// Máy khách chỉ gửi vị trí của mình và "tôi bắn từ đây theo hướng này". Không phụ thuộc gói mạng cụ thể.
    /// </summary>
    public sealed partial class RoomServer
    {
        /// <summary>Dữ liệu riêng của chủ phòng về một người, không gửi đi.</summary>
        private sealed class Seat
        {
            public RoomPlayer Player;
            public Guid Token;
            public ulong Client;
            public double DisconnectedAt;
            public readonly PoseHistory Poses = new PoseHistory();
            public bool Tracking;
            public FireGate[] Gates;
        }

        private struct Projectile
        {
            public int Id;
            public Seat Owner;
            public int WeaponIndex;
            public Vector3 Position;
            public Vector3 Direction;
            public float Travelled;
        }

        private readonly MultiplayerSettings _settings;
        private readonly SurvivalSettings _survivalSettings;
        private readonly IReadOnlyList<WeaponDefinition> _weapons;
        private readonly string _version;
        private readonly IServerOutput _output;
        private readonly List<ulong> _targets = new List<ulong>();
        private readonly List<Seat> _seats = new List<Seat>(8);
        private readonly List<Projectile> _projectiles = new List<Projectile>(16);
        private double _now;
        private double _lastStep;
        private double _nextPoses;
        private int _lastProjectile;
        private bool _dirty;

        internal RoomServer(MultiplayerSettings settings, IReadOnlyList<WeaponDefinition> weapons, string version,
            RoomRules rules, ArenaSize arena, IServerOutput output, System.Random random = null,
            SurvivalSettings survival = null)
        {
            _settings = settings != null ? settings : throw new ArgumentNullException(nameof(settings));
            _survivalSettings = survival != null ? survival : settings.Survival;
            _weapons = weapons ?? throw new ArgumentNullException(nameof(weapons));
            _version = version;
            _output = output ?? throw new ArgumentNullException(nameof(output));
            State.Rules = rules;
            State.Arena = arena;
            State.MaxPlayers = settings.MaxPlayers;
            if (rules.Mode == RoomMode.Survival)
                _survival = new SurvivalDirector(_survivalSettings, State, this, random ?? new System.Random());
        }

        public RoomState State { get; } = new RoomState();

        /// <summary>Một phát bắn bị từ chối, để ghi log khi dò lỗi.</summary>
        public event Action<int, ShotVerdict> ShotRejected;

        // ---- Vào và rời phòng

        internal JoinResult TryJoin(ulong client, JoinRequest request, double now)
        {
            _now = now;
            if (request == null || request.Version != _version) return JoinResult.WrongVersion;

            Seat known = _seats.Find(s => s.Token == request.Token);
            if (known != null)
            {
                Resume(known, client);
                return JoinResult.Accepted;
            }
            if (State.Phase != RoomPhase.Lobby) return JoinResult.InMatch;
            if (_seats.Count >= State.MaxPlayers) return JoinResult.RoomFull;

            var seat = new Seat
            {
                Token = request.Token,
                Client = client,
                Gates = new FireGate[_weapons.Count],
                Player = new RoomPlayer
                {
                    Slot = FreeSlot(),
                    Team = State.TeamSize(1) < State.TeamSize(0) ? 1 : 0,
                    // Không tin dữ liệu máy khác gửi: tên phải qua cùng bộ lọc như khi nhập tay.
                    Name = UniqueName(PlayerDataService.CleanName(request.Name)),
                    Avatar = request.Avatar,
                    Connected = true,
                    Health = _settings.Health,
                    Primary = 0,
                    Secondary = 1
                }
            };
            for (int i = 0; i < _weapons.Count; i++) seat.Gates[i] = new FireGate(_weapons[i], _settings);
            SetLoadout(seat.Player, request.Primary, request.Secondary);
            _seats.Add(seat);
            State.PlayerList.Add(seat.Player);
            State.PlayerList.Sort((a, b) => a.Slot.CompareTo(b.Slot));
            _dirty = true;
            return JoinResult.Accepted;
        }

        // Ai chưa đặt tên cũng là "Người chơi", nên thêm số để phân biệt được trong phòng và trên bảng điểm.
        private string UniqueName(string name)
        {
            string unique = name;
            for (int number = 2; _seats.Exists(s => string.Equals(s.Player.Name, unique, StringComparison.OrdinalIgnoreCase)); number++)
            {
                string suffix = " " + number;
                int room = PlayerDataService.MaxNameLength - suffix.Length;
                unique = (name.Length > room ? name.Substring(0, room).TrimEnd() : name) + suffix;
            }
            return unique;
        }

        /// <summary>Đường truyền đã sẵn sàng: báo cho người mới biết chỗ của mình.</summary>
        internal void OnConnected(ulong client)
        {
            Seat seat = SeatOf(client);
            if (seat == null) return;
            using (FastBufferWriter writer = Begin(DownKind.Welcome, 16))
            {
                writer.WriteValueSafe((byte)seat.Player.Slot);
                writer.WriteValueSafe(_now);
                _output.Send(client, writer, true);
            }
            SendOrbsTo(client);
            _dirty = true;
        }

        internal void OnDisconnected(ulong client, double now)
        {
            _now = now;
            Seat seat = SeatOf(client);
            if (seat == null || !seat.Player.Connected) return;
            if (State.Phase == RoomPhase.Lobby)
            {
                Remove(seat);
            }
            else
            {
                seat.Player.Connected = false;
                seat.DisconnectedAt = now;
            }
            _dirty = true;
        }

        private void Resume(Seat seat, ulong client)
        {
            ulong old = seat.Client;
            bool wasConnected = seat.Player.Connected;
            seat.Client = client;
            seat.Player.Connected = true;
            seat.Player.Left = false;
            seat.Player.ProtectedUntil = _now + _settings.SpawnProtectionSeconds;
            seat.Poses.Clear();
            // Máy khách bật lại súng với băng đạn đầy khi vào lại trận.
            foreach (FireGate gate in seat.Gates) gate.Refill();
            _dirty = true;
            // Máy khách nối lại trước khi chủ phòng kịp nhận ra đường truyền cũ đã chết.
            if (wasConnected && old != client) _output.Kick(old);
        }

        private void Remove(Seat seat)
        {
            _seats.Remove(seat);
            State.PlayerList.Remove(seat.Player);
        }

        // ---- Lệnh của chủ phòng

        public void SetArena(ArenaSize arena)
        {
            if (State.InMatch) return;
            if (State.Arena.Width == arena.Width && State.Arena.Length == arena.Length) return;
            State.Arena = arena;
            _dirty = true;
        }

        /// <summary>Đổi cỡ sân giữa ván; chỉ dành cho ván một mình, nơi không ai khác đang đứng trong sân cũ.</summary>
        internal void ReplaceArena(ArenaSize arena)
        {
            State.Arena = arena;
            _dirty = true;
        }

        public bool TryStartMatch()
        {
            if (!State.CanStart) return false;
            foreach (Seat seat in _seats)
            {
                RoomPlayer p = seat.Player;
                p.Kills = 0;
                p.Deaths = 0;
                p.ProtectedUntil = 0;
                Revive(seat);
            }
            _projectiles.Clear();
            State.WinningTeam = -1;
            State.Phase = RoomPhase.Countdown;
            State.PhaseEndsAt = _now + _settings.CountdownSeconds;
            _survival?.Begin(State.PhaseEndsAt, _seats.Count);
            _dirty = true;
            return true;
        }

        /// <summary>Từ bảng kết quả về phòng chờ; ai cũng phải bấm sẵn sàng lại.</summary>
        public void ReturnToLobby()
        {
            if (State.Phase != RoomPhase.Ended) return;
            for (int i = _seats.Count - 1; i >= 0; i--)
            {
                if (_seats[i].Player.Connected) _seats[i].Player.Ready = false;
                else Remove(_seats[i]);
            }
            State.Phase = RoomPhase.Lobby;
            _dirty = true;
        }

        /// <summary>Báo trước khi đóng phòng, để máy khách không cố nối lại.</summary>
        internal void Close()
        {
            using FastBufferWriter writer = Begin(DownKind.Closing, 4);
            Broadcast(writer, true);
        }

        // ---- Nhịp chạy

        internal void Tick(double now)
        {
            _now = now;
            float deltaTime = Mathf.Clamp((float)(now - _lastStep), 0f, 0.25f);
            _lastStep = now;

            if (State.Phase == RoomPhase.Countdown && now >= State.PhaseEndsAt)
            {
                State.Phase = RoomPhase.Playing;
                State.PhaseEndsAt = now + State.Rules.DurationSeconds;
                _dirty = true;
            }
            if (State.Phase == RoomPhase.Playing)
            {
                // Sinh Tồn: người gục chỉ trở lại khi đồng đội vượt qua đợt.
                if (_survival == null) RespawnPlayers();
                StepProjectiles(deltaTime);
                _survival?.Step(now, deltaTime);
            }
            if (State.InMatch) CheckEnd();

            if (now >= _nextPoses)
            {
                _nextPoses = now + _settings.PoseInterval;
                SendPoses();
                if (_survival != null && State.Phase == RoomPhase.Playing) SendEnemies();
            }
            if (_dirty)
            {
                _dirty = false;
                using FastBufferWriter writer = Begin(DownKind.State, 256);
                FastBufferWriter copy = writer;
                RoomProtocol.Write(ref copy, State);
                Broadcast(copy, true);
            }
        }

        private void RespawnPlayers()
        {
            foreach (Seat seat in _seats)
            {
                RoomPlayer p = seat.Player;
                if (p.IsAlive || _now < p.RespawnAt) continue;
                Revive(seat);
                p.ProtectedUntil = _now + _settings.SpawnProtectionSeconds;
                _dirty = true;
            }
        }

        private void Revive(Seat seat)
        {
            seat.Player.Health = _settings.Health;
            foreach (FireGate gate in seat.Gates) gate.Refill();
        }

        private void CheckEnd()
        {
            int present = 0, limit = State.Rules.KillLimit;
            bool limitReached = false, teams = State.Rules.Mode == RoomMode.Teams;
            // Bit thứ n bật khi đội n còn người.
            int teamsPresent = 0;
            foreach (Seat seat in _seats)
            {
                RoomPlayer p = seat.Player;
                if (!p.Connected && !p.Left && _now - seat.DisconnectedAt >= _settings.ReconnectSeconds)
                {
                    p.Left = true;
                    _dirty = true;
                }
                if (!p.Left)
                {
                    present++;
                    teamsPresent |= 1 << p.Team;
                }
                if (limit > 0 && (teams ? State.TeamScore(p.Team) : p.Kills) >= limit) limitReached = true;
            }
            if (_survival != null)
            {
                if (!_survival.IsFinished && AnyoneStands()) return;
                _survival.Clear();
            }
            else
            {
                bool enough = present >= 2 && (!teams || teamsPresent == 3);
                bool timeUp = State.Phase == RoomPhase.Playing && _now >= State.PhaseEndsAt;
                if (enough && !limitReached && !timeUp) return;
            }

            if (teams) State.WinningTeam = WinnerOf(teamsPresent);
            State.Phase = RoomPhase.Ended;
            State.PhaseEndsAt = _now;
            _projectiles.Clear();
            _dirty = true;
        }

        private int WinnerOf(int teamsPresent)
        {
            if (teamsPresent == 1 || teamsPresent == 2) return teamsPresent - 1;
            int first = State.TeamScore(0), second = State.TeamScore(1);
            return first == second ? -1 : first > second ? 0 : 1;
        }

        private void SendPoses()
        {
            int count = 0;
            foreach (Seat seat in _seats)
                if (seat.Player.Connected && seat.Poses.Count > 0) count++;
            if (count == 0) return;

            using FastBufferWriter writer = Begin(DownKind.Poses, 320);
            writer.WriteValueSafe(_now);
            writer.WriteValueSafe((byte)count);
            foreach (Seat seat in _seats)
            {
                if (!seat.Player.Connected || seat.Poses.Count == 0) continue;
                Pose pose = seat.Poses.Latest;
                writer.WriteValueSafe((byte)seat.Player.Slot);
                writer.WriteValueSafe(seat.Tracking);
                writer.WriteValueSafe(seat.Poses.LatestTime);
                writer.WriteValueSafe(pose.position);
                writer.WriteValueSafe(pose.rotation);
            }
            Broadcast(writer, false);
        }

        // ---- Gói từ máy khách

        /// <summary>Đọc một gói; ném lỗi thuộc <see cref="RoomProtocol.IsBadPacket"/> nếu gói hỏng.</summary>
        internal void OnMessage(ulong client, FastBufferReader reader, double now)
        {
            _now = now;
            Seat seat = SeatOf(client);
            if (seat == null) return;
            reader.ReadValueSafe(out byte kind);
            switch ((UpKind)kind)
            {
                case UpKind.Pose:
                    ReadPose(seat, reader);
                    break;
                case UpKind.Calibrated:
                    reader.ReadValueSafe(out bool calibrated);
                    if (seat.Player.Calibrated == calibrated) break;
                    seat.Player.Calibrated = calibrated;
                    if (!calibrated) seat.Player.Ready = false;
                    _dirty = true;
                    break;
                case UpKind.Ready:
                    reader.ReadValueSafe(out bool ready);
                    if (State.Phase != RoomPhase.Lobby || (ready && !seat.Player.Calibrated)) break;
                    seat.Player.Ready = ready;
                    _dirty = true;
                    break;
                case UpKind.Loadout:
                    reader.ReadValueSafe(out byte primary);
                    reader.ReadValueSafe(out byte secondary);
                    if (State.Phase == RoomPhase.Lobby) SetLoadout(seat.Player, primary, secondary);
                    break;
                case UpKind.Team:
                    reader.ReadValueSafe(out bool second);
                    if (State.Phase != RoomPhase.Lobby || State.Rules.Mode != RoomMode.Teams) break;
                    seat.Player.Team = second ? 1 : 0;
                    _dirty = true;
                    break;
                case UpKind.Shot:
                    reader.ReadValueSafe(out byte weapon);
                    reader.ReadValueSafe(out Vector3 origin);
                    reader.ReadValueSafe(out Vector3 direction);
                    reader.ReadValueSafe(out double viewTime);
                    ShotVerdict verdict = Fire(seat, weapon, origin, direction, viewTime);
                    if (verdict != ShotVerdict.Accepted) ShotRejected?.Invoke(seat.Player.Slot, verdict);
                    break;
                default:
                    throw new ArgumentException("Loại gói không có trong giao thức.");
            }
        }

        private void ReadPose(Seat seat, FastBufferReader reader)
        {
            reader.ReadValueSafe(out double time);
            reader.ReadValueSafe(out bool tracking);
            reader.ReadValueSafe(out Vector3 position);
            reader.ReadValueSafe(out Quaternion rotation);
            seat.Tracking = tracking;
            if (!RoomProtocol.IsSane(position) || !RoomProtocol.TryNormalize(ref rotation)) return;
            // Giờ do máy khách ước lượng nên không được phép đi trước hoặc chậm quá xa giờ thật.
            if (!(time <= _now)) time = _now;
            if (time < _now - 0.5) time = _now - 0.5;
            seat.Poses.Add(time, new Pose(position, rotation));
        }

        private void SetLoadout(RoomPlayer player, int primary, int secondary)
        {
            if (primary >= _weapons.Count || secondary >= _weapons.Count || primary == secondary) return;
            player.Primary = primary;
            player.Secondary = secondary;
            _dirty = true;
        }

        // ---- Bắn

        private ShotVerdict Fire(Seat shooter, int weaponIndex, Vector3 origin, Vector3 direction, double viewTime)
        {
            RoomPlayer player = shooter.Player;
            if (State.Phase != RoomPhase.Playing) return ShotVerdict.NotPlaying;
            if (!player.IsAlive) return ShotVerdict.Dead;
            if (weaponIndex != player.Primary && weaponIndex != player.Secondary) return ShotVerdict.NotCarried;
            if (!RoomProtocol.IsSane(origin) || !RoomProtocol.TryNormalize(ref direction)) return ShotVerdict.BadAim;
            if (shooter.Poses.Count == 0
                || !(Vector3.Distance(origin, shooter.Poses.Latest.position) <= _settings.AimToleranceMeters))
                return ShotVerdict.WrongPlace;
            ShotVerdict verdict = shooter.Gates[weaponIndex].TryFire(_now);
            if (verdict != ShotVerdict.Accepted) return verdict;

            if (player.ProtectedUntil > _now)
            {
                // Đã bắn thì không còn được bất tử.
                player.ProtectedUntil = _now;
                _dirty = true;
            }

            WeaponDefinition weapon = _weapons[weaponIndex];
            if (weapon.FireMode == WeaponFireMode.Projectile)
            {
                int id = ++_lastProjectile;
                _projectiles.Add(new Projectile
                {
                    Id = id, Owner = shooter, WeaponIndex = weaponIndex, Position = origin, Direction = direction
                });
                SendShot(new ShotSeen(player.Slot, weaponIndex, origin, direction, weapon.RangeMeters, id));
                return ShotVerdict.Accepted;
            }

            double earliest = _now - _settings.MaxRewindSeconds;
            if (!(viewTime >= earliest)) viewTime = earliest;
            if (viewTime > _now) viewTime = _now;
            Seat victim = FindHit(shooter, origin, direction, weapon.RangeMeters, 0f, viewTime, out float distance);
            int enemy = _survival != null ? FindEnemy(origin, direction, viewTime, ref distance) : 0;
            SendShot(new ShotSeen(player.Slot, weaponIndex, origin, direction, distance, 0));
            if (enemy != 0) StrikeEnemy(shooter, enemy, weaponIndex);
            else if (victim != null) Damage(shooter, victim, weaponIndex, weapon.Damage);
            return ShotVerdict.Accepted;
        }

        /// <summary>Người gần nhất trên đường bắn. Vật thật trong phòng không chặn đạn vì game không biết chúng ở đâu.</summary>
        private Seat FindHit(Seat shooter, Vector3 origin, Vector3 direction, float range, float padding,
            double time, out float distance)
        {
            distance = range;
            if (direction.y < 0f && origin.y >= padding)
                distance = Mathf.Min(distance, (origin.y - padding) / -direction.y);
            Seat found = null;
            foreach (Seat seat in _seats)
            {
                if (!CanHurt(shooter, seat) || !seat.Poses.TrySample(time, out Pose pose)) continue;
                if (!new PlayerBody(pose, _settings).TryHit(origin, direction, distance, padding, out float d)) continue;
                distance = d;
                found = seat;
            }
            return found;
        }

        private bool CanHurt(Seat shooter, Seat victim) =>
            shooter != victim && victim.Player.Connected && victim.Player.IsAlive
            && !State.AreAllies(shooter.Player, victim.Player);

        private void StepProjectiles(float deltaTime)
        {
            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                Projectile p = _projectiles[i];
                WeaponDefinition weapon = _weapons[p.WeaponIndex];
                float remaining = weapon.RangeMeters - p.Travelled;
                float step = Mathf.Min(weapon.ProjectileSpeed * deltaTime, remaining);
                Seat victim = FindHit(p.Owner, p.Position, p.Direction, step, weapon.ProjectileRadiusMeters, _now,
                    out float distance);
                int enemy = 0;
                if (_survival != null && _survival.TryHit(p.Position, p.Direction, distance,
                        weapon.ProjectileRadiusMeters, _now, _now, out enemy, out float enemyDistance))
                    distance = enemyDistance;
                if (victim != null || enemy != 0 || distance < step)
                {
                    _projectiles.RemoveAt(i);
                    Vector3 point = p.Position + p.Direction * distance;
                    Explode(p, victim, point);
                    if (_survival != null) BlastEnemies(p, enemy, point);
                    continue;
                }
                p.Position += p.Direction * step;
                p.Travelled += step;
                if (p.Travelled >= weapon.RangeMeters) _projectiles.RemoveAt(i);
                else _projectiles[i] = p;
            }
        }

        private void Explode(in Projectile p, Seat direct, Vector3 point)
        {
            using (FastBufferWriter writer = Begin(DownKind.Explosion, 32))
            {
                writer.WriteValueSafe((byte)p.Owner.Player.Slot);
                writer.WriteValueSafe((byte)p.WeaponIndex);
                writer.WriteValueSafe(p.Id);
                writer.WriteValueSafe(point);
                Broadcast(writer, true);
            }
            WeaponDefinition weapon = _weapons[p.WeaponIndex];
            foreach (Seat seat in _seats)
            {
                if (!CanHurt(p.Owner, seat) || !seat.Poses.TrySample(_now, out Pose pose)) continue;
                float damage = seat == direct
                    ? weapon.Damage
                    : BlastDamage.At(new PlayerBody(pose, _settings).DistanceTo(point),
                        weapon.BlastRadiusMeters, weapon.Damage, weapon.BlastEdgeDamageRatio);
                if (damage > 0f) Damage(p.Owner, seat, p.WeaponIndex, damage);
            }
        }

        /// <summary><paramref name="shooter"/> là null khi robot gây sát thương.</summary>
        private void Damage(Seat shooter, Seat victim, int weaponIndex, float amount)
        {
            RoomPlayer target = victim.Player;
            bool blocked = target.ProtectedUntil > _now;
            float applied = blocked ? 0f : Mathf.Min(amount, target.Health);
            bool killed = !blocked && applied >= target.Health;
            if (!blocked)
            {
                target.Health = killed ? 0f : target.Health - applied;
                _dirty = true;
            }
            if (killed)
            {
                target.Deaths++;
                target.RespawnAt = _now + _settings.RespawnSeconds;
                if (shooter != null) shooter.Player.Kills++;
            }

            using FastBufferWriter writer = Begin(DownKind.Hit, 16);
            writer.WriteValueSafe((byte)(shooter != null ? shooter.Player.Slot : RoomPlayer.EnemySlot));
            writer.WriteValueSafe((byte)target.Slot);
            writer.WriteValueSafe((byte)weaponIndex);
            writer.WriteValueSafe(applied);
            writer.WriteValueSafe(killed);
            writer.WriteValueSafe(blocked);
            Broadcast(writer, true);
        }

        private void SendShot(in ShotSeen shot)
        {
            using FastBufferWriter writer = Begin(DownKind.Shot, 48);
            writer.WriteValueSafe((byte)shot.Shooter);
            writer.WriteValueSafe((byte)shot.Weapon);
            writer.WriteValueSafe(shot.Origin);
            writer.WriteValueSafe(shot.Direction);
            writer.WriteValueSafe(shot.Distance);
            writer.WriteValueSafe(shot.Projectile);
            Broadcast(writer, true);
        }

        // ---- Tiện ích

        private static FastBufferWriter Begin(DownKind kind, int size)
        {
            var writer = new FastBufferWriter(size, Allocator.Temp, RoomProtocol.MaxPacketBytes);
            writer.WriteValueSafe((byte)kind);
            return writer;
        }

        private void Broadcast(FastBufferWriter writer, bool reliable)
        {
            _targets.Clear();
            foreach (Seat seat in _seats)
                if (seat.Player.Connected) _targets.Add(seat.Client);
            _output.Broadcast(_targets, writer, reliable);
        }

        private Seat SeatOf(ulong client)
        {
            foreach (Seat seat in _seats)
                if (seat.Client == client && seat.Player.Connected) return seat;
            return null;
        }

        private int FreeSlot()
        {
            int slot = 0;
            while (State.Find(slot) != null) slot++;
            return slot;
        }
    }
}
