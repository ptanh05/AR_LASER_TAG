using System;
using UnityEngine;
using UnityEngine.UI;

namespace ARLaserTag.UI
{
    /// <summary>Màn hình khởi động; tự chuyển tiếp hoặc chạm để bỏ qua.</summary>
    public sealed class SplashScreen : UiScreen
    {
        [SerializeField, Min(0f)] private float _seconds = 1.4f;
        [SerializeField] private Button _skipButton;

        private float _elapsed;
        private bool _done;

        public event Action Finished;

        protected override void Awake()
        {
            base.Awake();
            _skipButton.onClick.AddListener(Finish);
        }

        protected override void Update()
        {
            base.Update();
            // Khung hình đầu tiên có thể rất dài vì đang nạp game, không tính nó là thời gian đã xem.
            _elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (_elapsed >= _seconds) Finish();
        }

        private void Finish()
        {
            if (_done) return;
            _done = true;
            Finished?.Invoke();
        }
    }
}
