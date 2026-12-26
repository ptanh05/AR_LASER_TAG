using ARLaserTag.Core;
using ARLaserTag.Gameplay;
using ARLaserTag.Multiplayer;
using ARLaserTag.UI;
using ARLaserTag.Weapons;
using UnityEngine;

namespace ARLaserTag.Bootstrap
{
    /// <summary>
    /// Nối trận theo luật phòng chơi, kể cả Sinh Tồn một mình, với phần AR: gửi vị trí và phát bắn của máy này, vẽ người khác và đạn của họ,
    /// báo trúng và bị thương theo kết luận của chủ phòng.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VersusMatch : MonoBehaviour
    {
        [SerializeField] private RemotePlayer _playerPrefab;
        [Tooltip("Bộ hiệu ứng riêng cho đạn của người khác, vì bộ của súng bị xóa khi súng tắt.")]
        [SerializeField] private ShotEffects _effects;
        [SerializeField] private PlayerWeapons _weapons;
        [SerializeField] private WeaponSettings _weaponSettings;
        [SerializeField] private ArenaView _arenaView;
        [SerializeField] private VersusHud _hud;
        [SerializeField] private ShootingHud _shootingHud;
        [Tooltip("Robot và cầu năng lượng của chế độ Sinh Tồn.")]
        [SerializeField] private SurvivalView _survival;

        [Tooltip("Màu của người chơi theo số ghế khi không chia đội.")]
        [SerializeField] private Color[] _slotColors;

        [Tooltip("Nòng súng của người khác nằm thấp hơn tia ngắm bao nhiêu mét.")]
        [SerializeField, Min(0f)] private float _muzzleDrop = 0.08f;

        [Header("Rung (mili giây)")]
        [SerializeField, Min(1)] private int _killPulse = 40;
        [SerializeField, Min(1)] private int _hurtPulse = 80;
        [SerializeField, Min(1)] private int _deathPulse = 300;
        [SerializeField, Range(1, 255)] private int _pulseAmplitude = 180;

        private readonly RemoteShots _shots = new RemoteShots();
        private RemotePlayer[] _players;
        private IMatchSession _session;
        private RoomClient _client;
        private IArenaCoordinateSystem _arena;
        private Camera _camera;
        private Haptics _haptics;
        private UiSounds _sounds;
        private Pose _lastPose;
        private bool _hasPose;

        public VersusHud Hud => _hud;
        internal SurvivalView Survival => _survival;

        /// <summary>Hình của một người chơi khác; null nếu chưa có.</summary>
        internal RemotePlayer PlayerAt(int slot) =>
            _players != null && slot >= 0 && slot < _players.Length ? _players[slot] : null;

        public void Setup(IArenaCoordinateSystem arena, Camera playerCamera, Haptics haptics, UiSounds sounds)
        {
            _arena = arena;
            _camera = playerCamera;
            _haptics = haptics;
            _sounds = sounds;
            _survival.Setup(arena, playerCamera, haptics, sounds);
            _hud.CountdownChanged += OnCountdownChanged;
        }

        public void Begin(IMatchSession session)
        {
            End();
            _session = session;
            _client = session.Client;
            _client.ShotFired += OnShotSeen;
            _client.Exploded += OnExploded;
            _client.HitConfirmed += OnHitConfirmed;
            _weapons.ShotFired += OnOwnShot;

            _players = new RemotePlayer[session.Settings.MaxPlayers];
            RoomPlayer me = _client.Me;
            _weapons.SetActive(false);
            _weapons.Equip(new[] { _weaponSettings.Weapons[me.Primary], _weaponSettings.Weapons[me.Secondary] });
            _hud.Show(session);
            if (_client.State.Rules.Mode == RoomMode.Survival) _survival.Begin(_client, session.Survival);
        }

        public void End()
        {
            if (_client == null) return;
            _client.ShotFired -= OnShotSeen;
            _client.Exploded -= OnExploded;
            _client.HitConfirmed -= OnHitConfirmed;
            _client = null;
            _session = null;
            _hasPose = false;
            _shots.Clear();
            _hud.Hide();
            if (_survival != null) _survival.End();
            if (_effects != null) _effects.Clear();
            if (_weapons != null)
            {
                _weapons.ShotFired -= OnOwnShot;
                _weapons.SetActive(false);
                _weapons.Locked = false;
            }
            foreach (RemotePlayer player in _players)
                if (player != null) Destroy(player.gameObject);
            _players = null;
        }

        /// <param name="shooting">Màn hình bắn đang mở.</param>
        /// <param name="menuOpen">Có menu đang che màn hình bắn.</param>
        public void Tick(bool shooting, bool menuOpen)
        {
            if (_client == null) return;
            RoomState state = _client.State;
            RoomPlayer me = _client.Me;
            double now = _session.Now;
            bool online = _session.Status == SessionStatus.Online && me != null;

            _weapons.Locked = menuOpen || state.Phase != RoomPhase.Playing;
            _weapons.SetActive(shooting && online && state.InMatch && me.IsAlive);

            bool reliable = _arena.HasOrigin && _arena.IsReliable;
            if (reliable)
            {
                Transform phone = _camera.transform;
                _lastPose = _arena.Frame.WorldToArena(new Pose(phone.position, phone.rotation));
                _hasPose = true;
            }
            if (online && _hasPose) _client.SendPose(_lastPose, reliable, now);

            ShowPlayers(state, me, now, reliable);
            _survival.Tick(now, reliable && online);

            // Hiệu ứng nằm trong tọa độ thế giới nên không vẽ khi chưa biết sân ở đâu.
            _shots.Step(Time.deltaTime);
            if (reliable) _shots.Draw(_effects, _arena.Frame, _weaponSettings.TrailStepMeters, Time.deltaTime);
            else _effects.Clear();
        }

        private void ShowPlayers(RoomState state, RoomPlayer me, double now, bool reliable)
        {
            double hostTime = _client.HostTime(now);
            for (int slot = 0; slot < _players.Length; slot++)
            {
                RoomPlayer player = state.Find(slot);
                bool visible = reliable && me != null && player != null && player != me && player.Connected
                    && player.IsAlive;
                if (!visible || !_client.TryGetPose(slot, now, out Pose pose))
                {
                    if (_players[slot] != null) _players[slot].Hide();
                    continue;
                }
                if (_players[slot] == null)
                {
                    _players[slot] = Instantiate(_playerPrefab, _arenaView.ArenaRoot, false);
                    _players[slot].Setup(player.Name, ColorOf(player), state.AreAllies(me, player));
                }
                _players[slot].Show(pose, _session.Settings, _client.IsTracking(slot),
                    player.ProtectedUntil > hostTime, _camera.transform.position);
            }
        }

        private Color ColorOf(RoomPlayer player) => _client.State.Rules.Mode == RoomMode.Teams
            ? _session.Settings.TeamColors[player.Team]
            : _slotColors[player.Slot % _slotColors.Length];

        private void OnCountdownChanged(int number)
        {
            if (number > 0) _sounds.Count();
            else _sounds.MatchStart();
        }

        private void OnOwnShot(WeaponDefinition weapon, Ray ray)
        {
            ArenaFrame arena = _arena.Frame;
            _client.SendShot(_weaponSettings.IndexOf(weapon), arena.WorldToArena(ray.origin),
                arena.WorldToArenaDirection(ray.direction), _session.Now);
        }

        private void OnShotSeen(ShotSeen shot)
        {
            // Phát bắn của chính mình đã được vẽ ngay khi bấm.
            if (shot.Shooter == _client.Slot) return;
            WeaponDefinition weapon = _weaponSettings.Weapons[shot.Weapon];
            if (shot.Projectile != 0) _shots.Add(shot, weapon);
            if (!_arena.HasOrigin || !_arena.IsReliable) return;

            ArenaFrame arena = _arena.Frame;
            Vector3 origin = arena.ArenaToWorld(shot.Origin);
            Vector3 direction = arena.ArenaToWorldDirection(shot.Direction);
            Vector3 muzzle = origin + Vector3.down * _muzzleDrop;
            _effects.PlayMuzzleFlash(muzzle, weapon.Presentation.FlashMeters, weapon.EffectColor);
            _weapons.Audio.PlayAt(weapon.Presentation.Fire, muzzle);
            if (shot.Projectile != 0) return;

            Vector3 end = origin + direction * shot.Distance;
            _effects.PlayBeam(muzzle, end, weapon.EffectColor);
            if (shot.Distance >= weapon.RangeMeters) return;
            _effects.PlayImpact(end, direction, weapon.EffectColor);
            _weapons.Audio.PlayAt(_weapons.Audio.Sounds.Impact, end);
        }

        private void OnExploded(ExplosionSeen explosion)
        {
            _shots.Remove(explosion.Projectile);
            if (explosion.Shooter == _client.Slot || !_arena.HasOrigin || !_arena.IsReliable) return;
            WeaponDefinition weapon = _weaponSettings.Weapons[explosion.Weapon];
            Vector3 point = _arena.Frame.ArenaToWorld(explosion.Point);
            _effects.PlayBlast(point, weapon.BlastRadiusMeters, weapon.EffectColor);
            _weapons.Audio.PlayAt(weapon.Presentation.Blast, point);
        }

        private void OnHitConfirmed(PlayerHit hit)
        {
            int me = _client.Slot;
            WeaponAudio audio = _weapons.Audio;
            if (hit.Shooter == me && hit.Victim != me)
            {
                HitSummary summary = default;
                summary.Add(new Combat.DamageResult(hit.Damage, hit.Killed, hit.Blocked));
                _shootingHud.ShowHit(summary);
                if (!hit.Killed) audio.Play(hit.Blocked ? audio.Sounds.ShieldHit : audio.Sounds.TargetHit);
                else _haptics.Pulse(_killPulse, _pulseAmplitude);
            }
            if (hit.Victim == me && !hit.Blocked)
            {
                _hud.ShowHurt(hit.Damage, SourceOf(hit));
                audio.Play(audio.Sounds.PlayerHit);
                _haptics.Pulse(hit.Killed ? _deathPulse : _hurtPulse, _pulseAmplitude);
            }
            if (!hit.Killed) return;

            if (hit.Shooter == RoomPlayer.EnemySlot) _hud.ShowFallen(NameOf(hit.Victim));
            else _hud.ShowKill(NameOf(hit.Shooter), NameOf(hit.Victim), hit.Victim == me);
            RemotePlayer victim = PlayerAt(hit.Victim);
            RoomPlayer fallen = _client.State.Find(hit.Victim);
            if (fallen == null || victim == null || !victim.isActiveAndEnabled) return;
            _effects.PlayBreak(victim.Center, ColorOf(fallen));
            audio.PlayAt(audio.Sounds.TargetBreak, victim.Center);
        }

        private Vector3? SourceOf(PlayerHit hit)
        {
            if (hit.Shooter == RoomPlayer.EnemySlot) return _survival.LastOrbSource;
            RemotePlayer shooter = PlayerAt(hit.Shooter);
            if (hit.Shooter == _client.Slot || shooter == null || !shooter.IsShown) return null;
            return shooter.Center;
        }

        private string NameOf(int slot) => _client.State.Find(slot)?.Name ?? "";

        private void OnDestroy()
        {
            if (_hud != null) _hud.CountdownChanged -= OnCountdownChanged;
            if (_client == null) return;
            _client.ShotFired -= OnShotSeen;
            _client.Exploded -= OnExploded;
            _client.HitConfirmed -= OnHitConfirmed;
            if (_weapons != null) _weapons.ShotFired -= OnOwnShot;
        }
    }
}
