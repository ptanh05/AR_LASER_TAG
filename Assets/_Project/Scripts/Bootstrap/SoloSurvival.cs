using System;
using ARLaserTag.Gameplay;
using ARLaserTag.Multiplayer;
using ARLaserTag.Weapons;
using UnityEngine;

namespace ARLaserTag.Bootstrap
{
    /// <summary>
    /// Ván Sinh Tồn một mình: giữ <see cref="SoloSession"/>, tạm dừng, chơi tiếp và tổng kết. Hình ảnh và HUD do
    /// <see cref="VersusMatch"/> lo như trong phòng. Có đổi Time.timeScale nên phải gọi Dispose khi đóng scene.
    /// </summary>
    public sealed class SoloSurvival : ILocalMatch, IDisposable
    {
        private readonly VersusMatch _versus;
        private readonly PlayerWeapons _weapons;
        private readonly WeaponSettings _weaponSettings;
        private readonly MultiplayerSettings _settings;
        private readonly SurvivalSettings _survival;
        private readonly Func<ArenaSize> _arena;
        private readonly float _holdSeconds;
        private MatchMode _mode;
        private bool _suspended;
        private float _hold;
        private float _seconds;
        private int _shots;
        private int _hits;
        private int _lastHitFrame;
        // Gợi ý bắn vỡ cầu: đếm cầu trúng liên tiếp và số cầu đã vỡ trong ván.
        private int _consecutiveOrbHits;
        private int _orbsDestroyed;
        private bool _orbHintShown;

        /// <param name="arena">Kích thước sân hiện tại; người chơi có thể chỉnh sân giữa ván.</param>
        /// <param name="holdSeconds">Đếm ngược chừng này giây trước khi chơi tiếp.</param>
        public SoloSurvival(VersusMatch versus, PlayerWeapons weapons, WeaponSettings weaponSettings,
            MultiplayerSettings settings, SurvivalSettings survival, Func<ArenaSize> arena, float holdSeconds)
        {
            _versus = versus;
            _weapons = weapons;
            _weaponSettings = weaponSettings;
            _settings = settings;
            _survival = survival;
            _arena = arena;
            _holdSeconds = holdSeconds;
            _weapons.ShotFired += OnShotFired;
        }

        /// <summary>Ván đang dở; null nếu không có.</summary>
        public SoloSession Session { get; private set; }

        public bool IsRunning => Session != null;
        public bool IsPaused { get; private set; }

        /// <summary>Đang đếm ngược để chơi tiếp: mọi thứ còn đứng yên và chưa được bắn.</summary>
        public bool IsHeld => _hold > 0f;

        /// <summary>Kết quả tính tới lúc này.</summary>
        public SurvivalRun Run => new SurvivalRun(
            _mode, Session.Client.State.WavesCleared, Session.Client.Me?.Kills ?? 0, _shots, _hits, _seconds,
            _orbsDestroyed);

        public event Action<SurvivalRun> Finished;

        /// <param name="rules">Độ khó riêng của màn hướng dẫn; null là độ khó thường.</param>
        public void Begin(MatchMode mode, JoinRequest me, SurvivalSettings rules = null)
        {
            Abandon();
            _mode = mode;
            _seconds = 0f;
            _shots = _hits = 0;
            _lastHitFrame = -1;
            _suspended = false;
            _consecutiveOrbHits = 0;
            _orbsDestroyed = 0;
            _orbHintShown = false;
            Session = new SoloSession(
                _settings, rules != null ? rules : _survival, _weaponSettings.Weapons, me, _arena(), Time.realtimeSinceStartupAsDouble);
            Session.Client.EnemyHitConfirmed += OnEnemyHit;
            Session.Client.OrbEnded += OnOrbEnded;
            _versus.Begin(Session);
        }

        // Súng vẫn bật và chỉ bị khóa, vì bật lại súng là nạp đầy băng đạn.
        public void Pause()
        {
            if (!IsRunning || IsPaused) return;
            IsPaused = true;
            _hold = 0f;
            _weapons.Locked = true;
            _versus.Hud.Covered = true;
            Time.timeScale = 0f;
        }

        public void Resume()
        {
            if (!IsRunning) throw new InvalidOperationException("Không có ván nào đang dở.");
            IsPaused = false;
            if (_suspended) Session.Rejoin(_arena());
            _suspended = false;
            // Đang đếm ngược đầu ván thì đếm tiếp, không cần đếm thêm lần nữa.
            _hold = Session.Client.State.Phase == RoomPhase.Playing ? _holdSeconds : 0f;
            Time.timeScale = IsHeld ? 0f : 1f;
            _versus.Hud.Covered = false;
            ShowHold();
        }

        public void Suspend()
        {
            IsPaused = false;
            _hold = 0f;
            Time.timeScale = 1f;
            if (_weapons != null) _weapons.SetActive(false);
            if (!IsRunning) return;
            _suspended = true;
            _versus.Hud.Covered = true;
        }

        public void Abandon()
        {
            if (!IsRunning) return;
            Suspend();
            Session.Client.EnemyHitConfirmed -= OnEnemyHit;
            Session.Client.OrbEnded -= OnOrbEnded;
            Session = null;
            ShowHold();
            _versus.End();
        }

        /// <summary>Gọi mỗi khung hình khi đang ở màn hình bắn, trước <see cref="VersusMatch.Tick"/>.</summary>
        public void Tick(float deltaTime, float unscaledDeltaTime)
        {
            // Mất theo dõi thì người chơi không bắn được, nên robot và đồng hồ cũng dừng.
            if (!IsRunning || IsPaused || !_weapons.CanAim) return;
            if (IsHeld)
            {
                _hold = Mathf.Max(0f, _hold - Mathf.Min(unscaledDeltaTime, Time.maximumDeltaTime));
                ShowHold();
                if (!IsHeld) Time.timeScale = 1f;
                return;
            }

            if (Session.Client.State.Phase == RoomPhase.Playing) _seconds += deltaTime;
            Session.Tick(deltaTime);
            if (Session.Client.State.Phase != RoomPhase.Ended) return;

            SurvivalRun run = Run;
            Abandon();
            Finished?.Invoke(run);
        }

        public void Dispose()
        {
            Time.timeScale = 1f;
            if (_weapons != null) _weapons.ShotFired -= OnShotFired;
        }

        private void ShowHold() => _versus.Hud.HoldNumber = Mathf.CeilToInt(_hold);

        private void OnShotFired(WeaponDefinition weapon, Ray ray)
        {
            if (IsRunning) _shots++;
        }

        private void OnEnemyHit(EnemyHit hit) => CountHit();

        private void OnOrbEnded(OrbGone orb)
        {
            if (orb.End == OrbEnd.Shot)
            {
                CountHit();
                _orbsDestroyed++;
                _consecutiveOrbHits = 0;
            }
            else if (orb.End == OrbEnd.HitPlayer)
            {
                _consecutiveOrbHits++;
                // Nhắc một lần nếu trúng 2 cầu liên tiếp mà chưa bắn vỡ cầu nào trong ván.
                if (_consecutiveOrbHits >= 2 && _orbsDestroyed == 0 && !_orbHintShown)
                {
                    _orbHintShown = true;
                    _versus.Hud.ShowHint("survival.orb_hint");
                }
            }
        }

        // Một phát nổ trúng nhiều mục tiêu cùng lúc vẫn chỉ là một phát trúng.
        private void CountHit()
        {
            if (_lastHitFrame == Time.frameCount) return;
            _lastHitFrame = Time.frameCount;
            _hits++;
        }
    }
}
