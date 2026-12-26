using System;

namespace ARLaserTag.Bootstrap
{
    /// <summary>
    /// Thứ tự các bước của màn hướng dẫn. Việc làm sớm được tính luôn, và bước nào để lâu quá thì tự qua,
    /// nên không ai bị kẹt lại.
    /// </summary>
    public sealed class TutorialSteps
    {
        public enum Step { Aim, Shoot, Orb, Reload, Done, Finished }

        /// <summary>Số bước phải làm, không kể lời chúc cuối.</summary>
        public const int DisplayCount = 4;

        private readonly TutorialSettings _settings;
        private float _stepSeconds;
        private float _aimSeconds;
        private int _hits;
        private bool _killed;
        private bool _brokeOrb;
        private bool _reloaded;

        public Step Current { get; private set; }

        /// <summary>Số thứ tự để hiện trên màn hình, từ 1 tới <see cref="DisplayCount"/>.</summary>
        public int DisplayIndex => Math.Min((int)Current + 1, DisplayCount);

        public event Action<Step> StepAdvanced;

        /// <summary>Hết lời chúc cuối, hoặc bị bỏ qua.</summary>
        public event Action Completed;

        public TutorialSteps(TutorialSettings settings) =>
            _settings = settings != null ? settings : throw new ArgumentNullException(nameof(settings));

        public void Reset()
        {
            Current = Step.Aim;
            _stepSeconds = _aimSeconds = 0f;
            _hits = 0;
            _killed = _brokeOrb = _reloaded = false;
        }

        /// <summary>Gọi mỗi khung hình; robot phải ở trong khung hình liên tục mới tính là đã tìm thấy.</summary>
        public void NotifyRobotInFrame(bool inFrame, float deltaTime)
        {
            _aimSeconds = inFrame ? _aimSeconds + deltaTime : 0f;
            AdvanceWhileDone();
        }

        public void NotifyRobotHit()
        {
            _hits++;
            AdvanceWhileDone();
        }

        public void NotifyRobotKill()
        {
            _killed = true;
            NotifyRobotHit();
        }

        public void NotifyOrbDestroyed()
        {
            _brokeOrb = true;
            AdvanceWhileDone();
        }

        /// <summary>Kể cả khi súng tự nạp vì hết băng.</summary>
        public void NotifyReloadStarted()
        {
            _reloaded = true;
            AdvanceWhileDone();
        }

        public void Skip()
        {
            if (Current != Step.Finished) Finish();
        }

        public void Tick(float deltaTime)
        {
            if (Current == Step.Finished) return;
            _stepSeconds += deltaTime;
            if (Current == Step.Done)
            {
                if (_stepSeconds >= _settings.DoneSeconds) Finish();
            }
            else if (_stepSeconds >= _settings.StepTimeoutSeconds)
            {
                Advance();
                AdvanceWhileDone();
            }
        }

        private void AdvanceWhileDone()
        {
            while (IsDone(Current)) Advance();
        }

        private bool IsDone(Step step) => step switch
        {
            Step.Aim => _hits > 0 || _aimSeconds >= _settings.AimDurationSeconds,
            Step.Shoot => _killed || _hits >= _settings.ShootHitCount,
            Step.Orb => _brokeOrb,
            Step.Reload => _reloaded,
            _ => false
        };

        private void Advance()
        {
            Current++;
            _stepSeconds = 0f;
            StepAdvanced?.Invoke(Current);
        }

        private void Finish()
        {
            Current = Step.Finished;
            Completed?.Invoke();
        }
    }
}
