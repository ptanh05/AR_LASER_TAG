using System;
using System.Collections.Generic;
using ARLaserTag.Combat;
using ARLaserTag.Gameplay;
using ARLaserTag.Weapons;
using UnityEngine;
using Random = System.Random;

namespace ARLaserTag.Multiplayer
{
    /// <summary>Một người đang đứng, để robot nhắm và để xét trúng đạn.</summary>
    internal readonly struct SurvivalTarget
    {
        public SurvivalTarget(int slot, PlayerBody body, Vector3 phone, bool canBeAimed)
        {
            Slot = slot;
            Body = body;
            Phone = phone;
            CanBeAimed = canBeAimed;
        }

        public int Slot { get; }
        public PlayerBody Body { get; }
        public Vector3 Phone { get; }

        /// <summary>Máy của người này đang biết chắc vị trí của mình.</summary>
        public bool CanBeAimed { get; }
    }

    /// <summary>Phần của phòng chơi mà <see cref="SurvivalDirector"/> cần tới.</summary>
    internal interface ISurvivalHost
    {
        void CollectTargets(List<SurvivalTarget> into);
        void HurtPlayer(int slot, float amount);
        void HealPlayer(int slot, float amount);
        void RestoreTeam();
        void OnEnemyHit(in EnemyHit hit);
        void OnOrbLaunched(in RoomOrb orb);
        void OnOrbGone(in OrbGone gone);
        void OnStateChanged();
    }

    /// <summary>
    /// Các đợt robot của chế độ Sinh Tồn, chỉ chạy ở máy chủ phòng. Quyết định robot bay đâu, bắn ai và mất bao nhiêu máu;
    /// không biết gì về mạng hay hình ảnh.
    /// </summary>
    internal sealed class SurvivalDirector
    {
        private sealed class Enemy
        {
            public int Id;
            public int Kind;
            public float Health;
            public Vector3 Position;
            public Vector3 Waypoint;
            public Quaternion Rotation = Quaternion.identity;
            public double NextShotAt;
            public readonly PoseHistory Poses = new PoseHistory();
        }

        private const int k_PlaceTries = 12;
        private const int k_None = 0;

        private readonly SurvivalSettings _settings;
        private readonly RoomState _state;
        private readonly ISurvivalHost _host;
        private readonly Random _random;
        private readonly List<Enemy> _enemies = new List<Enemy>(12);
        private readonly List<RoomOrb> _orbs = new List<RoomOrb>(12);
        private readonly List<SurvivalTarget> _targets = new List<SurvivalTarget>(8);

        // Loại robot còn chờ xuất hiện trong đợt; lấy từ cuối danh sách.
        private readonly List<int> _waiting = new List<int>(32);
        private double _now;
        private double _nextSpawn;

        // Không quay về từ đầu giữa các trận, để gói tin tới muộn không bị nhầm với robot mới.
        private int _lastId;
        private int _players;
        private bool _resting;

        public SurvivalDirector(SurvivalSettings settings, RoomState state, ISurvivalHost host, Random random)
        {
            _settings = settings != null ? settings : throw new ArgumentNullException(nameof(settings));
            _state = state ?? throw new ArgumentNullException(nameof(state));
            _host = host ?? throw new ArgumentNullException(nameof(host));
            _random = random ?? throw new ArgumentNullException(nameof(random));
        }

        public int EnemyCount => _enemies.Count;
        public IReadOnlyList<RoomOrb> Orbs => _orbs;

        /// <summary>Đã vượt qua mọi đợt; chơi vô tận thì không bao giờ.</summary>
        public bool IsFinished => !_state.Rules.IsEndless && _state.WavesCleared >= _state.Rules.Waves;

        /// <summary>Chuẩn bị trận mới; đợt đầu ra ngay khi tới giờ.</summary>
        public void Begin(double firstWaveAt, int players)
        {
            Clear();
            _players = players;
            _resting = true;
            _state.Wave = _state.WavesCleared = _state.EnemiesLeft = 0;
            _state.NextWaveAt = firstWaveAt;
        }

        public void Clear()
        {
            _enemies.Clear();
            _orbs.Clear();
            _waiting.Clear();
        }

        public void Step(double now, float deltaTime)
        {
            _now = now;
            _targets.Clear();
            _host.CollectTargets(_targets);
            if (_resting)
            {
                if (now < _state.NextWaveAt || IsFinished) return;
                StartWave();
            }
            if (_waiting.Count > 0 && _enemies.Count < _settings.MaxAlive && now >= _nextSpawn) Spawn();
            foreach (Enemy enemy in _enemies)
            {
                Move(enemy, deltaTime);
                TryShoot(enemy);
            }
            StepOrbs();
            if (_waiting.Count == 0 && _enemies.Count == 0) FinishWave();
        }

        // ---- Đợt

        private void StartWave()
        {
            int wave = ++_state.Wave;
            _resting = false;
            _state.NextWaveAt = 0;
            int count = _settings.HasLeader(wave, _state.Rules.Waves)
                ? _settings.EscortFor(wave, _players)
                : _settings.CountFor(wave, _players);
            for (; count > 0; count--) _waiting.Add(PickKind(wave));
            for (int kind = 0; kind < _settings.Enemies.Count; kind++)
                if (_settings.Enemies[kind].LeadsWave(wave, _state.Rules.Waves))
                    _waiting.Insert(_settings.LeadersLast ? 0 : _waiting.Count, kind);
            _nextSpawn = _now;
            RefreshLeft();
        }

        private void FinishWave()
        {
            _resting = true;
            _state.WavesCleared = _state.Wave;
            _state.NextWaveAt = _now + _settings.BreakSeconds;
            for (int i = _orbs.Count - 1; i >= 0; i--) RemoveOrb(i, OrbEnd.Faded, k_None, _orbs[i].At(_now));
            _host.RestoreTeam();
            RefreshLeft();
        }

        private void RefreshLeft()
        {
            _state.EnemiesLeft = _waiting.Count + _enemies.Count;
            _host.OnStateChanged();
        }

        private int PickKind(int wave)
        {
            IReadOnlyList<EnemyDefinition> kinds = _settings.Enemies;
            float total = 0f;
            for (int i = 0; i < kinds.Count; i++)
                if (CanAppear(kinds[i], wave)) total += kinds[i].Weight;
            float pick = Range(0f, total);
            int last = 0;
            for (int i = 0; i < kinds.Count; i++)
            {
                if (!CanAppear(kinds[i], wave)) continue;
                last = i;
                pick -= kinds[i].Weight;
                if (pick < 0f) break;
            }
            return last;
        }

        private static bool CanAppear(in EnemyDefinition kind, int wave) => !kind.IsLeader && kind.FirstWave <= wave;

        // ---- Robot

        private void Spawn()
        {
            int kind = _waiting[_waiting.Count - 1];
            _waiting.RemoveAt(_waiting.Count - 1);
            _nextSpawn = _now + _settings.SpawnSeconds;
            var enemy = new Enemy
            {
                Id = NextId(),
                Kind = kind,
                Health = _settings.Enemies[kind].Health,
                Position = PickPlace(null, _settings.SpawnDistanceMeters),
                NextShotAt = _now + _settings.FirstShotSeconds * Range(0.8f, 1.2f)
            };
            enemy.Waypoint = enemy.Position;
            _enemies.Add(enemy);
        }

        private void Move(Enemy enemy, float deltaTime)
        {
            if ((enemy.Waypoint - enemy.Position).sqrMagnitude < 0.0025f)
                enemy.Waypoint = PickPlace(enemy, _settings.KeepDistanceMeters);
            enemy.Position = Vector3.MoveTowards(enemy.Position, enemy.Waypoint,
                _settings.Enemies[enemy.Kind].MetersPerSecond * deltaTime);

            // Luôn quay mặt về người gần nhất.
            float nearest = float.MaxValue;
            foreach (SurvivalTarget target in _targets)
            {
                Vector3 toward = target.Phone - enemy.Position;
                toward.y = 0f;
                if (toward.sqrMagnitude >= nearest || toward.sqrMagnitude < 0.0001f) continue;
                nearest = toward.sqrMagnitude;
                enemy.Rotation = Quaternion.LookRotation(toward);
            }
            enemy.Poses.Add(_now, new Pose(enemy.Position, enemy.Rotation));
        }

        /// <summary>
        /// Chỗ trống trong sân mà đường bay tới đó không cắt sát người chơi. Sân quá chật thì lấy chỗ khá nhất tìm được.
        /// </summary>
        private Vector3 PickPlace(Enemy mover, float fromPlayers)
        {
            ArenaSize arena = _state.Arena;
            float halfWidth = Mathf.Max(0f, arena.Width * 0.5f - _settings.EdgeMeters);
            float near = Mathf.Min(_settings.EdgeMeters, arena.Length * 0.5f);
            Vector3 best = default;
            float bestScore = float.NegativeInfinity;
            for (int i = 0; i < k_PlaceTries && bestScore < 2f; i++)
            {
                var place = new Vector3(Range(-halfWidth, halfWidth),
                    Range(_settings.LowestMeters, _settings.HighestMeters), Range(near, arena.Length - near));
                Vector3 from = mover != null ? mover.Position : place;
                float players = float.MaxValue, others = float.MaxValue;
                foreach (SurvivalTarget target in _targets)
                    players = Mathf.Min(players, FlatDistance(from, place, target.Phone));
                foreach (Enemy other in _enemies)
                    if (other != mover) others = Mathf.Min(others, FlatDistance(place, place, other.Waypoint));
                float score = Closeness(players, fromPlayers) + Closeness(others, _settings.ApartMeters);
                if (score <= bestScore) continue;
                bestScore = score;
                best = place;
            }
            return best;
        }

        private static float Closeness(float distance, float wanted) => wanted > 0f ? Mathf.Min(1f, distance / wanted) : 1f;

        /// <summary>Khoảng cách trên mặt sàn từ một điểm tới đoạn đường bay.</summary>
        private static float FlatDistance(Vector3 from, Vector3 to, Vector3 point)
        {
            var start = new Vector2(from.x, from.z);
            Vector2 path = new Vector2(to.x, to.z) - start, offset = new Vector2(point.x, point.z) - start;
            float t = path.sqrMagnitude > 1e-6f ? Mathf.Clamp01(Vector2.Dot(offset, path) / path.sqrMagnitude) : 0f;
            return Vector2.Distance(offset, path * t);
        }

        // ---- Cầu năng lượng

        private void TryShoot(Enemy enemy)
        {
            if (_now < enemy.NextShotAt || _orbs.Count >= _settings.MaxOrbs) return;
            int aimed = 0;
            foreach (SurvivalTarget target in _targets)
                if (target.CanBeAimed) aimed++;
            if (aimed == 0) return;
            int pick = _random.Next(aimed);
            foreach (SurvivalTarget target in _targets)
            {
                if (!target.CanBeAimed || pick-- > 0) continue;
                Shoot(enemy, target);
                break;
            }
            enemy.NextShotAt = _now + _settings.FireSecondsFor(enemy.Kind, _state.Wave) * Range(0.8f, 1.2f);
        }

        private void Shoot(Enemy enemy, in SurvivalTarget target)
        {
            // Nhắm giữa người, để cầu không che kín màn hình của họ khi tới gần.
            Vector3 aim = target.Body.Foot + Vector3.up * (target.Body.Height * 0.7f);
            Vector3 direction = (aim - enemy.Position).normalized;
            if (direction == Vector3.zero) return;
            Vector3 origin = enemy.Position + direction * _settings.Enemies[enemy.Kind].RadiusMeters;
            var orb = new RoomOrb(NextId(), origin, direction * _settings.OrbMetersPerSecond, _now);
            _orbs.Add(orb);
            _host.OnOrbLaunched(orb);
        }

        private void StepOrbs()
        {
            for (int i = _orbs.Count - 1; i >= 0; i--)
            {
                RoomOrb orb = _orbs[i];
                // Mọi máy tự bỏ cầu bay hết giờ hoặc chạm sàn nên không phải báo.
                if (orb.IsOver(_now, _settings.OrbSeconds))
                {
                    _orbs.RemoveAt(i);
                    continue;
                }
                Vector3 position = orb.At(_now);
                foreach (SurvivalTarget target in _targets)
                {
                    if (target.Body.DistanceTo(position) > _settings.OrbRadiusMeters) continue;
                    RemoveOrb(i, OrbEnd.HitPlayer, target.Slot, position);
                    _host.HurtPlayer(target.Slot, _settings.OrbDamage);
                    break;
                }
            }
        }

        private void BreakOrb(int index, int shooter, Vector3 point)
        {
            RemoveOrb(index, OrbEnd.Shot, shooter, point);
            if (_settings.OrbHeal > 0f) _host.HealPlayer(shooter, _settings.OrbHeal);
        }

        private void RemoveOrb(int index, OrbEnd end, int slot, Vector3 point)
        {
            int id = _orbs[index].Id;
            _orbs.RemoveAt(index);
            _host.OnOrbGone(new OrbGone(id, end, slot, point));
        }

        // ---- Người chơi bắn

        /// <summary>
        /// Robot hoặc cầu gần nhất trên đường bắn. Người bắn nhìn thấy robot ở quá khứ một chút, còn cầu thì đúng hiện tại,
        /// nên mỗi thứ xét theo giờ riêng.
        /// </summary>
        public bool TryHit(Vector3 origin, Vector3 direction, float range, float padding, double enemyTime, double orbTime,
            out int id, out float distance)
        {
            id = k_None;
            distance = range;
            foreach (Enemy enemy in _enemies)
            {
                if (!enemy.Poses.TrySample(enemyTime, out Pose pose)) continue;
                Check(enemy.Id, pose.position, _settings.Enemies[enemy.Kind].RadiusMeters, ref id, ref distance);
            }
            foreach (RoomOrb orb in _orbs) Check(orb.Id, orb.At(orbTime), _settings.OrbRadiusMeters, ref id, ref distance);
            return id != k_None;

            void Check(int candidate, Vector3 center, float radius, ref int found, ref float best)
            {
                float hit = SphereDistance(origin, direction, center, radius + padding);
                if (hit > best) return;
                best = hit;
                found = candidate;
            }
        }

        private static float SphereDistance(Vector3 origin, Vector3 direction, Vector3 center, float radius)
        {
            Vector3 offset = origin - center;
            float outside = offset.sqrMagnitude - radius * radius;
            if (outside <= 0f) return 0f;
            float along = Vector3.Dot(offset, direction);
            float d = along * along - outside;
            return along < 0f && d >= 0f ? -along - Mathf.Sqrt(d) : float.PositiveInfinity;
        }

        /// <summary>Bắn trúng thẳng một robot hoặc một cầu. Trả về true nếu hạ được robot.</summary>
        public bool Strike(int id, int shooter, int weapon, float damage)
        {
            for (int i = 0; i < _orbs.Count; i++)
            {
                if (_orbs[i].Id != id) continue;
                BreakOrb(i, shooter, _orbs[i].At(_now));
                return false;
            }
            for (int i = 0; i < _enemies.Count; i++)
                if (_enemies[i].Id == id) return Hurt(i, shooter, weapon, damage);
            return false;
        }

        /// <summary>Đạn nổ: thứ trúng thẳng chịu đủ sát thương, thứ ở gần chịu ít hơn. Trả về số robot bị hạ.</summary>
        public int Blast(Vector3 point, int direct, int shooter, int weapon, WeaponDefinition definition)
        {
            float radius = definition.BlastRadiusMeters;
            for (int i = _orbs.Count - 1; i >= 0; i--)
            {
                Vector3 position = _orbs[i].At(_now);
                if (_orbs[i].Id == direct || Vector3.Distance(position, point) - _settings.OrbRadiusMeters <= radius)
                    BreakOrb(i, shooter, position);
            }
            int killed = 0;
            for (int i = _enemies.Count - 1; i >= 0; i--)
            {
                Enemy enemy = _enemies[i];
                float distance = Mathf.Max(0f,
                    Vector3.Distance(enemy.Position, point) - _settings.Enemies[enemy.Kind].RadiusMeters);
                float damage = enemy.Id == direct
                    ? definition.Damage
                    : BlastDamage.At(distance, radius, definition.Damage, definition.BlastEdgeDamageRatio);
                if (damage > 0f && Hurt(i, shooter, weapon, damage)) killed++;
            }
            return killed;
        }

        private bool Hurt(int index, int shooter, int weapon, float amount)
        {
            Enemy enemy = _enemies[index];
            float applied = Mathf.Min(amount, enemy.Health);
            enemy.Health -= applied;
            bool killed = enemy.Health <= 0f;
            if (killed) _enemies.RemoveAt(index);
            _host.OnEnemyHit(new EnemyHit(shooter, weapon, enemy.Id, applied, killed));
            if (killed) RefreshLeft();
            return killed;
        }

        // ---- Gửi đi

        public void Describe(int index, out int id, out int kind, out float healthRatio, out Vector3 position, out float yaw)
        {
            Enemy enemy = _enemies[index];
            id = enemy.Id;
            kind = enemy.Kind;
            healthRatio = enemy.Health / _settings.Enemies[enemy.Kind].Health;
            position = enemy.Position;
            yaw = enemy.Rotation.eulerAngles.y;
        }

        private int NextId() => ++_lastId;

        private float Range(float low, float high) => low + (float)_random.NextDouble() * (high - low);
    }
}
