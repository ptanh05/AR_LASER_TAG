using UnityEngine;
using UnityEngine.UI;

namespace ARLaserTag.UI
{
    /// <summary>Tiếng của giao diện và của đồng hồ ván chơi.</summary>
    [DisallowMultipleComponent]
    public sealed class UiSounds : MonoBehaviour
    {
        [SerializeField] private AudioSource _source;
        [SerializeField] private AudioClip _click;
        [SerializeField] private AudioClip _back;
        [SerializeField] private AudioClip _error;
        [SerializeField] private AudioClip _count;
        [SerializeField] private AudioClip _start;
        [SerializeField] private AudioClip _finish;

        /// <summary>Âm lượng do người chơi chọn, từ 0 tới 1.</summary>
        public float Volume { get; set; } = 1f;

        public void Back() => Play(_back);
        public void Error() => Play(_error);
        public void Count() => Play(_count);
        public void MatchStart() => Play(_start);
        public void MatchFinish() => Play(_finish);

        /// <summary>Thêm tiếng bấm cho mọi nút bên trong một phần giao diện.</summary>
        public void AttachTo(Component root)
        {
            foreach (Button button in root.GetComponentsInChildren<Button>(true))
                button.onClick.AddListener(() => Play(_click));
        }

        private void Play(AudioClip clip)
        {
            if (Volume > 0f) _source.PlayOneShot(clip, Volume);
        }
    }
}
