using UnityEngine;

namespace ARLaserTag.Weapons
{
    /// <summary>Phát âm thanh của súng bằng các nguồn phát tạo sẵn, dùng xoay vòng.</summary>
    [DisallowMultipleComponent]
    public sealed class WeaponAudio : MonoBehaviour
    {
        [SerializeField] private WeaponSounds _sounds;
        [Tooltip("Âm thanh ở ngay người chơi.")]
        [SerializeField] private AudioSource[] _near = { };
        [Tooltip("Âm thanh có vị trí trong phòng.")]
        [SerializeField] private AudioSource[] _placed = { };

        private int _nextNear;
        private int _nextPlaced;

        public WeaponSounds Sounds => _sounds;

        /// <summary>Âm lượng do người chơi chọn, từ 0 tới 1.</summary>
        public float MasterVolume { get; set; } = 1f;

        public void Play(Sound sound)
        {
            if (sound.Clip == null) return;
            Begin(_near[_nextNear], sound);
            _nextNear = (_nextNear + 1) % _near.Length;
        }

        public void PlayAt(Sound sound, Vector3 position)
        {
            if (sound.Clip == null) return;
            AudioSource source = _placed[_nextPlaced];
            source.transform.position = position;
            Begin(source, sound);
            _nextPlaced = (_nextPlaced + 1) % _placed.Length;
        }

        private void Begin(AudioSource source, Sound sound)
        {
            source.clip = sound.Clip;
            source.volume = sound.Volume * MasterVolume;
            source.pitch = 1f + Random.Range(-_sounds.PitchJitter, _sounds.PitchJitter);
            source.Play();
        }
    }
}
