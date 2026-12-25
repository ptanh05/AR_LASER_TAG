using System;
using UnityEngine;

namespace ARLaserTag.Weapons
{
    /// <summary>Một âm thanh kèm âm lượng riêng.</summary>
    [Serializable]
    public struct Sound
    {
        [SerializeField] private AudioClip _clip;
        [SerializeField, Range(0f, 1f)] private float _volume;

        public AudioClip Clip => _clip;
        public float Volume => _volume;
    }

    /// <summary>Các âm thanh dùng chung cho mọi súng và cho boss.</summary>
    [CreateAssetMenu(menuName = "AR Laser Tag/Âm thanh súng", fileName = "WeaponSounds")]
    public sealed class WeaponSounds : ScriptableObject
    {
        [SerializeField] private Sound _switch;
        [SerializeField] private Sound _reloadStart;
        [SerializeField] private Sound _reloadEnd;
        [Tooltip("Tia hoặc đạn chạm vào sàn hay mục tiêu, phát tại điểm chạm.")]
        [SerializeField] private Sound _impact;
        [Tooltip("Báo cho người chơi biết mục tiêu vừa mất máu.")]
        [SerializeField] private Sound _targetHit;
        [SerializeField] private Sound _targetBreak;

        [Header("Boss")]
        [SerializeField] private Sound _shieldHit;
        [SerializeField] private Sound _bossAlarm;
        [SerializeField] private Sound _bossShield;
        [SerializeField] private Sound _bossShot;
        [SerializeField] private Sound _bossBreak;
        [Tooltip("Cầu năng lượng vừa chạm tới người chơi.")]
        [SerializeField] private Sound _playerHit;

        [Tooltip("Cao độ mỗi lần phát lệch ngẫu nhiên trong khoảng này, để bắn liên tục không nghe như máy.")]
        [SerializeField, Range(0f, 0.2f)] private float _pitchJitter = 0.04f;

        public Sound Switch => _switch;
        public Sound ReloadStart => _reloadStart;
        public Sound ReloadEnd => _reloadEnd;
        public Sound Impact => _impact;
        public Sound TargetHit => _targetHit;
        public Sound TargetBreak => _targetBreak;
        public Sound ShieldHit => _shieldHit;
        public Sound BossAlarm => _bossAlarm;
        public Sound BossShield => _bossShield;
        public Sound BossShot => _bossShot;
        public Sound BossBreak => _bossBreak;
        public Sound PlayerHit => _playerHit;
        public float PitchJitter => _pitchJitter;
    }
}
