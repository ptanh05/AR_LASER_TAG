using UnityEngine;

namespace ARLaserTag.UI
{
    public enum MusicTrack { None, Menu, Battle }

    /// <summary>Nhạc nền, chuyển bài bằng cách nhỏ dần bài cũ và to dần bài mới.</summary>
    [DisallowMultipleComponent]
    public sealed class MusicPlayer : MonoBehaviour
    {
        [SerializeField] private AudioSource _menuSource;
        [SerializeField] private AudioSource _battleSource;
        [SerializeField, Min(0.01f)] private float _fadeSeconds = 0.8f;

        private float _menuLevel;
        private float _battleLevel;

        public MusicTrack Track { get; private set; }

        /// <summary>Âm lượng do người chơi chọn, từ 0 tới 1.</summary>
        public float Volume { get; set; } = 1f;

        public void Play(MusicTrack track) => Track = track;

        private void Update()
        {
            Fade(_menuSource, ref _menuLevel, Track == MusicTrack.Menu);
            Fade(_battleSource, ref _battleLevel, Track == MusicTrack.Battle);
        }

        private void Fade(AudioSource source, ref float level, bool wanted)
        {
            // Tắt hẳn nhạc khi âm lượng bằng 0 để không tốn công giải mã.
            wanted &= Volume > 0f;
            level = Mathf.MoveTowards(level, wanted ? 1f : 0f, Time.unscaledDeltaTime / _fadeSeconds);
            source.volume = level * Volume;
            if (level > 0f && !source.isPlaying) source.Play();
            else if (level <= 0f && source.isPlaying) source.Stop();
        }
    }
}
