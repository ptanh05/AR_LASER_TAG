using System;
using System.Collections.Generic;
using ARLaserTag.Combat;
using ARLaserTag.Core;
using ARLaserTag.Gameplay;
using ARLaserTag.Multiplayer;
using ARLaserTag.UI;
using ARLaserTag.Weapons;
using UnityEngine;

namespace ARLaserTag.Bootstrap
{
    /// <summary>
    /// Phần nhìn và nghe của chế độ Sinh Tồn: robot, cầu năng lượng, tiếng báo đợt và mũi tên chỉ mối nguy ngoài màn hình.
    /// Chỉ vẽ theo số liệu chủ phòng gửi.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SurvivalView : MonoBehaviour
    {
        [Tooltip("Cùng thứ tự với danh sách robot trong file thông số Sinh Tồn.")]
        [SerializeField] private SurvivalEnemy[] _enemyPrefabs;
        [SerializeField] private BossOrb _orbPrefab;
        [SerializeField] private ShotEffects _effects;
        [SerializeField] private PlayerWeapons _weapons;
        [SerializeField] private ArenaView _arenaView;
        [SerializeField] private VersusHud _hud;
        [SerializeField] private ShootingHud _shootingHud;

        [Header("Hiệu ứng")]
        [SerializeField] private Color _orbColor = new Color(1f, 0.54f, 0f);
        [SerializeField, Min(0.01f)] private float _shotFlashMeters = 0.3f;
        [Tooltip("Vụ nổ khi robot vỡ to gấp mấy lần thân robot.")]
        [SerializeField, Min(0.1f)] private float _breakScale = 2.4f;

        [Tooltip("Vật sát mép màn hình vẫn coi là ngoài tầm nhìn, theo tỉ lệ màn hình.")]
        [SerializeField, Range(0f, 0.4f)] private float _screenEdge = 0.05f;

        [Header("Rung (mili giây)")]
        [SerializeField, Min(1)] private int _killPulse = 40;
        [SerializeField, Range(1, 255)] private int _pulseAmplitude = 180;

        private readonly List<ShownEnemy> _shownEnemies = new List<ShownEnemy>(12);
        private readonly List<ShownOrb> _shownOrbs = new List<ShownOrb>(12);
        private readonly Stack<BossOrb> _freeOrbs = new Stack<BossOrb>();
        private Stack<SurvivalEnemy>[] _freeEnemies;
        private SurvivalSettings _settings;
        private RoomClient _client;
        private IArenaCoordinateSystem _arena;
        private Camera _camera;
        private Haptics _haptics;
        private UiSounds _sounds;
        private GameObject _root;
        private int _wave;

        private readonly struct ShownEnemy
        {
            public ShownEnemy(int id, int kind, SurvivalEnemy body)
            {
                Id = id;
                Kind = kind;
                Body = body;
            }

            public int Id { get; }
            public int Kind { get; }
            public SurvivalEnemy Body { get; }
        }

        private readonly struct ShownOrb
        {
            public ShownOrb(in RoomOrb orb, BossOrb body)
            {
                Id = orb.Id;
                Origin = orb.Origin;
                Body = body;
            }

            public int Id { get; }

            /// <summary>Chỗ robot bắn ra, trong tọa độ sân.</summary>
            public Vector3 Origin { get; }

            public BossOrb Body { get; }
        }

        /// <summary>Chỗ robot đã bắn quả cầu vừa trúng người chơi trên máy này; null khi không biết.</summary>
        public Vector3? LastOrbSource { get; private set; }

        /// <summary>Hình của một robot; null nếu đang không được vẽ.</summary>
        internal SurvivalEnemy BodyOf(int enemyId)
        {
            foreach (ShownEnemy shown in _shownEnemies)
                if (shown.Id == enemyId && shown.Body.IsShown) return shown.Body;
            return null;
        }

        public void Setup(IArenaCoordinateSystem arena, Camera playerCamera, Haptics haptics, UiSounds sounds)
        {
            _arena = arena;
            _camera = playerCamera;
            _haptics = haptics;
            _sounds = sounds;
        }

        public void Begin(RoomClient client, SurvivalSettings settings)
        {
            End();
            // Luật chơi được dùng ít loại hơn (màn hướng dẫn chỉ có Trinh Sát).
            if (_enemyPrefabs.Length < settings.Enemies.Count)
                throw new InvalidOperationException(
                    $"Có {settings.Enemies.Count} loại robot nhưng chỉ có {_enemyPrefabs.Length} hình.");
            _client = client;
            _settings = settings;
            _wave = client.State.Wave;
            _root = new GameObject("Survival");
            _root.transform.SetParent(_arenaView.ArenaRoot, false);
            _freeEnemies = new Stack<SurvivalEnemy>[_enemyPrefabs.Length];
            for (int i = 0; i < _freeEnemies.Length; i++) _freeEnemies[i] = new Stack<SurvivalEnemy>();
            client.EnemyHitConfirmed += OnEnemyHit;
            client.OrbLaunched += OnOrbLaunched;
            client.OrbEnded += OnOrbEnded;
        }

        public void End()
        {
            if (_client == null) return;
            _client.EnemyHitConfirmed -= OnEnemyHit;
            _client.OrbLaunched -= OnOrbLaunched;
            _client.OrbEnded -= OnOrbEnded;
            _client = null;
            _shownEnemies.Clear();
            _shownOrbs.Clear();
            _freeOrbs.Clear();
            _freeEnemies = null;
            if (_root != null) Destroy(_root);
            _root = null;
        }

        private void OnDestroy() => End();

        /// <param name="visible">Biết chắc sân ở đâu và đang nối với phòng.</param>
        public void Tick(double now, bool visible)
        {
            if (_client == null) return;
            if (_root.activeSelf != visible) _root.SetActive(visible);
            TickEnemies(now);
            TickOrbs(_client.HostTime(now));
            AnnounceWave();
            RoomPlayer me = _client.Me;
            if (visible && me != null && me.IsAlive && FindThreat(out Vector2 direction)) _hud.ShowArrow(direction);
            else _hud.HideArrow();
        }

        // Hết đợt, hết trận hay mất mạng thì danh sách của máy khách tự trống, nên hình cũng tự biến mất.
        private void TickEnemies(double now)
        {
            for (int i = _shownEnemies.Count - 1; i >= 0; i--)
                if (_client.FindEnemy(_shownEnemies[i].Id) == null) Recycle(i);

            Vector3 viewer = _camera.transform.position;
            for (int i = 0; i < _client.Enemies.Count; i++)
            {
                RoomEnemy enemy = _client.Enemies[i];
                if (!_client.TryGetPose(enemy, now, out Pose pose)) continue;
                BodyFor(enemy).Show(pose, enemy.HealthRatio, viewer);
            }
        }

        private SurvivalEnemy BodyFor(RoomEnemy enemy)
        {
            foreach (ShownEnemy shown in _shownEnemies)
                if (shown.Id == enemy.Id) return shown.Body;

            Stack<SurvivalEnemy> free = _freeEnemies[enemy.Kind];
            SurvivalEnemy body;
            if (free.Count > 0) body = free.Pop();
            else
            {
                body = Instantiate(_enemyPrefabs[enemy.Kind], _root.transform, false);
                body.Setup(_settings.Enemies[enemy.Kind]);
            }
            _shownEnemies.Add(new ShownEnemy(enemy.Id, enemy.Kind, body));
            return body;
        }

        private void Recycle(int index)
        {
            ShownEnemy shown = _shownEnemies[index];
            _shownEnemies.RemoveAt(index);
            shown.Body.Hide();
            _freeEnemies[shown.Kind].Push(shown.Body);
        }

        private void TickOrbs(double hostTime)
        {
            for (int i = _shownOrbs.Count - 1; i >= 0; i--)
            {
                if (TryFindOrb(_shownOrbs[i].Id, hostTime, out _)) continue;
                _shownOrbs[i].Body.Hide();
                _freeOrbs.Push(_shownOrbs[i].Body);
                _shownOrbs.RemoveAt(i);
            }
            for (int i = 0; i < _client.Orbs.Count; i++)
            {
                RoomOrb orb = _client.Orbs[i];
                if (orb.IsOver(hostTime, _settings.OrbSeconds)) continue;
                BossOrb body = BodyFor(orb);
                body.transform.localPosition = orb.At(hostTime);
                if (!body.gameObject.activeSelf) body.gameObject.SetActive(true);
            }
        }

        private BossOrb BodyFor(in RoomOrb orb)
        {
            foreach (ShownOrb shown in _shownOrbs)
                if (shown.Id == orb.Id) return shown.Body;
            BossOrb body = _freeOrbs.Count > 0 ? _freeOrbs.Pop() : Instantiate(_orbPrefab, _root.transform, false);
            _shownOrbs.Add(new ShownOrb(orb, body));
            return body;
        }

        private bool TryFindOrb(int id, double hostTime, out RoomOrb orb)
        {
            for (int i = 0; i < _client.Orbs.Count; i++)
            {
                orb = _client.Orbs[i];
                if (orb.Id == id) return !orb.IsOver(hostTime, _settings.OrbSeconds);
            }
            orb = default;
            return false;
        }

        private void AnnounceWave()
        {
            RoomState state = _client.State;
            if (state.Wave == _wave) return;
            _wave = state.Wave;
            // Đang học thì con robot mới không phải là một đợt mới.
            if (_hud.Plain) return;
            if (_wave > 0 && _settings.HasLeader(_wave, state.Rules.Waves)) _weapons.Audio.Play(_weapons.Audio.Sounds.BossAlarm);
            // Đợt đầu đã có tiếng bắt đầu trận.
            else if (_wave > 1) _sounds.MatchStart();
        }

        // Cầu năng lượng được ưu tiên vì nó sắp chạm tới người chơi. Đang thấy robot thì không cần chỉ con khác.
        private bool FindThreat(out Vector2 direction)
        {
            direction = default;
            float nearest = float.MaxValue;
            // Chỉ xét cầu đang hiện; cầu bị ẩn nhưng chưa xóa khỏi _shownOrbs có thể cho vị trí lỗi.
            foreach (ShownOrb orb in _shownOrbs)
                if (orb.Body.gameObject.activeSelf)
                    Consider(orb.Body.transform.position, ref nearest, ref direction);
            if (nearest < float.MaxValue) return true;
            foreach (ShownEnemy enemy in _shownEnemies)
                if (!Consider(enemy.Body.transform.position, ref nearest, ref direction)) return false;
            return nearest < float.MaxValue;
        }

        /// <returns>Vật nằm ngoài màn hình.</returns>
        private bool Consider(Vector3 position, ref float nearest, ref Vector2 direction)
        {
            if (!ScreenEdge.IsOffScreen(_camera, position, _screenEdge, out Vector2 toTarget)) return false;
            float distance = (position - _camera.transform.position).sqrMagnitude;
            if (distance >= nearest) return true;
            nearest = distance;
            direction = toTarget;
            return true;
        }

        /// <summary>Có robot đang nằm trong khung hình.</summary>
        internal bool SeesEnemy
        {
            get
            {
                foreach (ShownEnemy enemy in _shownEnemies)
                    if (enemy.Body.IsShown
                        && !ScreenEdge.IsOffScreen(_camera, enemy.Body.transform.position, _screenEdge, out _)) return true;
                return false;
            }
        }

        private bool CanDraw => _root.activeSelf && _arena.HasOrigin && _arena.IsReliable;

        private void OnEnemyHit(EnemyHit hit)
        {
            WeaponAudio audio = _weapons.Audio;
            if (hit.Shooter == _client.Slot)
            {
                ShowOwnHit(hit.Damage, hit.Killed);
                if (!hit.Killed) audio.Play(audio.Sounds.TargetHit);
            }
            if (!hit.Killed || !CanDraw) return;
            foreach (ShownEnemy shown in _shownEnemies)
            {
                if (shown.Id != hit.Enemy) continue;
                EnemyDefinition kind = _settings.Enemies[shown.Kind];
                Vector3 center = shown.Body.transform.position;
                _effects.PlayBlast(center, kind.RadiusMeters * _breakScale, kind.Color);
                audio.PlayAt(kind.IsLeader ? audio.Sounds.BossBreak : audio.Sounds.TargetBreak, center);
                return;
            }
        }

        private void OnOrbLaunched(RoomOrb orb)
        {
            if (!CanDraw) return;
            Vector3 muzzle = _arena.Frame.ArenaToWorld(orb.Origin);
            _effects.PlayMuzzleFlash(muzzle, _shotFlashMeters, _orbColor);
            _weapons.Audio.PlayAt(_weapons.Audio.Sounds.BossShot, muzzle);
        }

        private void OnOrbEnded(OrbGone gone)
        {
            if (gone.End == OrbEnd.Faded) return;
            if (gone.End == OrbEnd.Shot && gone.Slot == _client.Slot) ShowOwnHit(1f, true);
            // Tin này tới ngay trước tin mất máu.
            if (gone.End == OrbEnd.HitPlayer && gone.Slot == _client.Slot) LastOrbSource = SourceOf(gone.Id);
            if (!CanDraw) return;
            Vector3 point = _arena.Frame.ArenaToWorld(gone.Point);
            _effects.PlayBreak(point, _orbColor);
            // Người bị trúng nghe tiếng trúng đạn của riêng mình.
            if (gone.End == OrbEnd.Shot) _weapons.Audio.PlayAt(_weapons.Audio.Sounds.TargetBreak, point);
        }

        private Vector3? SourceOf(int orbId)
        {
            if (!CanDraw) return null;
            foreach (ShownOrb shown in _shownOrbs)
                if (shown.Id == orbId) return _arena.Frame.ArenaToWorld(shown.Origin);
            return null;
        }

        private void ShowOwnHit(float damage, bool killed)
        {
            HitSummary summary = default;
            summary.Add(new DamageResult(damage, killed));
            _shootingHud.ShowHit(summary);
            if (killed) _haptics.Pulse(_killPulse, _pulseAmplitude);
        }
    }
}
