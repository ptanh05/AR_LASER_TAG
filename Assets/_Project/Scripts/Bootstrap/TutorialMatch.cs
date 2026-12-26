using System;
using ARLaserTag.Gameplay;
using ARLaserTag.Multiplayer;
using ARLaserTag.UI;
using ARLaserTag.Weapons;
using UnityEngine;

namespace ARLaserTag.Bootstrap
{
    /// <summary>
    /// Màn hướng dẫn: một ván Sinh Tồn một mình thật với luật riêng (robot không làm mất máu), nên ván không tự kết thúc
    /// và không bao giờ ghi kết quả.
    /// </summary>
    public sealed class TutorialMatch : ILocalMatch
    {
        private readonly SoloSurvival _survival;
        private readonly MatchMode _mode;
        private readonly SurvivalSettings _rules;
        private readonly TutorialOverlay _overlay;
        private readonly VersusMatch _versus;
        private readonly PlayerWeapons _weapons;
        private readonly ShootingHud _shootingHud;
        private readonly TextCatalog _texts;
        private readonly TutorialSteps _steps;

        private RoomClient _client;

        /// <summary>Học xong hoặc bấm Bỏ qua.</summary>
        public event Action Ended;

        public bool IsRunning => _survival.IsRunning;
        public bool IsPaused => _survival.IsPaused;

        /// <param name="mode">Chế độ Sinh Tồn mà ván hướng dẫn mượn.</param>
        /// <param name="rules">Độ khó riêng của màn hướng dẫn.</param>
        public TutorialMatch(
            SoloSurvival survival, MatchMode mode, SurvivalSettings rules, TutorialSettings settings,
            TutorialOverlay overlay, VersusMatch versus, PlayerWeapons weapons, ShootingHud shootingHud, TextCatalog texts)
        {
            _survival = survival;
            _mode = mode;
            _rules = rules;
            _overlay = overlay;
            _versus = versus;
            _weapons = weapons;
            _shootingHud = shootingHud;
            _texts = texts;
            _steps = new TutorialSteps(settings);
            _steps.StepAdvanced += _ => ShowStep();
            _steps.Completed += OnCompleted;
            _overlay.SkipRequested += _steps.Skip;
        }

        public void Begin(JoinRequest me)
        {
            Abandon();
            _steps.Reset();
            _versus.Hud.Plain = true;
            _survival.Begin(_mode, me, _rules);
            _client = _survival.Session.Client;
            _client.EnemyHitConfirmed += OnEnemyHit;
            _client.OrbEnded += OnOrbEnded;
            // Hiện ngay từ lúc đếm ngược để có thời gian đọc.
            ShowStep();
        }

        public void Pause()
        {
            if (!IsRunning || IsPaused) return;
            _survival.Pause();
            _overlay.Hide();
        }

        public void Resume()
        {
            _survival.Resume();
            ShowStep();
        }

        public void Suspend()
        {
            _overlay.Hide();
            _survival.Suspend();
        }

        public void Abandon()
        {
            _overlay.Hide();
            _versus.Hud.Plain = false;
            if (_client != null)
            {
                _client.EnemyHitConfirmed -= OnEnemyHit;
                _client.OrbEnded -= OnOrbEnded;
                _client = null;
            }
            _survival.Abandon();
        }

        /// <summary>Gọi mỗi khung hình khi đang ở màn hình bắn, sau <see cref="SoloSurvival.Tick"/>.</summary>
        public void Tick(float deltaTime)
        {
            // Mất theo dõi thì ván đứng yên, nên bước đang học cũng không được tính giờ.
            if (_client == null || IsPaused || !_weapons.CanAim || _client.State.Phase != RoomPhase.Playing) return;

            bool seesRobot = _versus.Survival.SeesEnemy;
            _steps.NotifyRobotInFrame(seesRobot, deltaTime);
            if (_weapons.Inventory.Current.IsReloading) _steps.NotifyReloadStarted();
            PointAtButton(seesRobot);
            _steps.Tick(deltaTime);
        }

        // Robot và cầu năng lượng ngoài màn hình đã có mũi tên của VersusHud.
        private void PointAtButton(bool seesRobot)
        {
            if (_steps.Current == TutorialSteps.Step.Shoot && seesRobot) _overlay.PointAt(_shootingHud.FireButton);
            else if (_steps.Current == TutorialSteps.Step.Reload) _overlay.PointAt(_shootingHud.ReloadButton);
            else _overlay.HidePointer();
        }

        private void OnEnemyHit(EnemyHit hit)
        {
            if (hit.Killed) _steps.NotifyRobotKill();
            else _steps.NotifyRobotHit();
        }

        private void OnOrbEnded(OrbGone orb)
        {
            if (orb.End == OrbEnd.Shot) _steps.NotifyOrbDestroyed();
        }

        private void OnCompleted()
        {
            Abandon();
            Ended?.Invoke();
        }

        private void ShowStep() => _overlay.Show(_texts.Get(TextKey(_steps.Current)), _steps.DisplayIndex);

        private static string TextKey(TutorialSteps.Step step) => step switch
        {
            TutorialSteps.Step.Aim => "tutorial.aim",
            TutorialSteps.Step.Shoot => "tutorial.shoot",
            TutorialSteps.Step.Orb => "tutorial.orb",
            TutorialSteps.Step.Reload => "tutorial.reload",
            _ => "tutorial.done"
        };
    }
}
