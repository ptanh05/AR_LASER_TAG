using ARLaserTag.Gameplay;
using ARLaserTag.UI;
using ARLaserTag.Weapons;
using UnityEngine;

namespace ARLaserTag.Bootstrap
{
    /// <summary>Biến các sự kiện của trận đánh boss thành hiệu ứng, âm thanh, rung và thông báo.</summary>
    [DisallowMultipleComponent]
    public sealed class BossPresenter : MonoBehaviour
    {
        [SerializeField] private BossEncounter _boss;
        [SerializeField] private PlayerWeapons _weapons;
        [SerializeField] private BossHud _hud;

        [Header("Hiệu ứng")]
        [SerializeField] private Color _shotColor = new Color(1f, 0.54f, 0f);
        [SerializeField] private Color _breakColor = new Color(1f, 0.54f, 0f);
        [SerializeField, Min(0.01f)] private float _shotFlashMeters = 0.3f;
        [SerializeField, Min(0.1f)] private float _breakMeters = 1.2f;

        [Header("Rung (mili giây)")]
        [SerializeField, Min(1)] private int _playerHitPulse = 120;
        [SerializeField, Min(1)] private int _defeatedPulse = 300;
        [SerializeField, Range(1, 255)] private int _pulseAmplitude = 220;

        private Haptics _haptics;

        /// <summary>Gọi một lần, sau khi trận đánh boss đã được thiết lập.</summary>
        public void Setup(Haptics haptics, Camera playerCamera)
        {
            _haptics = haptics;
            _hud.Setup(_boss, playerCamera);
            _boss.Arrived += OnArrived;
            _boss.PhaseChanged += OnPhaseChanged;
            _boss.Fired += OnFired;
            _boss.PlayerHit += OnPlayerHit;
            _boss.Defeated += OnDefeated;
        }

        private void OnDestroy()
        {
            if (_boss == null) return;
            _boss.Arrived -= OnArrived;
            _boss.PhaseChanged -= OnPhaseChanged;
            _boss.Fired -= OnFired;
            _boss.PlayerHit -= OnPlayerHit;
            _boss.Defeated -= OnDefeated;
        }

        private void OnArrived()
        {
            _hud.ShowArrived();
            _weapons.Audio.Play(_weapons.Audio.Sounds.BossAlarm);
        }

        private void OnPhaseChanged(BossPhase phase)
        {
            if (phase == BossPhase.Shielded)
                _weapons.Audio.PlayAt(_weapons.Audio.Sounds.BossShield, _boss.Boss.Center);
        }

        private void OnFired(Vector3 muzzle)
        {
            _weapons.Effects.PlayMuzzleFlash(muzzle, _shotFlashMeters, _shotColor);
            _weapons.Audio.PlayAt(_weapons.Audio.Sounds.BossShot, muzzle);
        }

        private void OnPlayerHit(int penalty)
        {
            _hud.ShowPlayerHit(penalty, _boss.Boss.Center);
            _weapons.Audio.Play(_weapons.Audio.Sounds.PlayerHit);
            _haptics.Pulse(_playerHitPulse, _pulseAmplitude);
        }

        private void OnDefeated(int points, Vector3 center)
        {
            _hud.ShowDefeated();
            _weapons.Effects.PlayBlast(center, _breakMeters, _breakColor);
            _weapons.Audio.PlayAt(_weapons.Audio.Sounds.BossBreak, center);
            _haptics.Pulse(_defeatedPulse, _pulseAmplitude);
        }
    }
}
