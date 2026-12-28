using System;
using UnityEngine;
using UnityEngine.UI;

namespace ARLaserTag.UI
{
    /// <summary>Một màn hình hoặc hộp thoại, mờ dần khi mở và đóng.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasGroup))]
    public class UiScreen : MonoBehaviour
    {
        [Tooltip("Hiện đè lên màn hình bên dưới thay vì thay thế nó.")]
        [SerializeField] private bool _overlay;
        [SerializeField, Min(0.01f)] private float _fadeSeconds = 0.18f;
        [Tooltip("Có thể để trống nếu màn hình không có nút quay lại.")]
        [SerializeField] private Button _backButton;
        [Tooltip("Có thể để trống nếu màn hình không có ô nhập chữ.")]
        [SerializeField] private KeyboardLift _keyboard;

        private CanvasGroup _group;

        public bool IsOverlay => _overlay;
        public bool IsOpen { get; private set; }

        /// <summary>Người chơi bấm nút quay lại trên màn hình này.</summary>
        public event Action BackRequested;

        // Màn hình nằm trong scene ở trạng thái tắt nên Awake chưa chắc đã chạy.
        private CanvasGroup Group => _group != null ? _group : _group = GetComponent<CanvasGroup>();

        public void Open()
        {
            if (!IsOpen)
            {
                IsOpen = true;
                gameObject.SetActive(true);
                Group.blocksRaycasts = true;
            }
            OnOpened();
        }

        /// <summary>Đóng ngay với ngón tay, còn hình thì mờ dần.</summary>
        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            Group.blocksRaycasts = false;
        }

        /// <summary>
        /// Màn hình bị hộp thoại đè phải thôi nhận chạm ngay: Unity chỉ chạm được vào hộp thoại sau khi đã vẽ nó,
        /// nên cú chạm liền sau sẽ trúng lại nút bên dưới.
        /// </summary>
        public void SetTouchable(bool touchable) => Group.blocksRaycasts = touchable;

        /// <summary>Đóng bàn phím ảo nếu người chơi đang gõ.</summary>
        /// <returns>False nếu không có gì để đóng.</returns>
        public bool TryCloseKeyboard() => _keyboard != null && _keyboard.TryClose();

        protected virtual void OnOpened() { }

        protected virtual void Awake()
        {
            if (_backButton != null) _backButton.onClick.AddListener(() => BackRequested?.Invoke());
        }

        // Dùng thời gian thực vì màn hình tạm dừng mở khi thời gian của game đang đứng.
        protected virtual void Update()
        {
            float target = IsOpen ? 1f : 0f;
            if (Group.alpha != target)
                Group.alpha = Mathf.MoveTowards(Group.alpha, target, Time.unscaledDeltaTime / _fadeSeconds);
            else if (!IsOpen)
                gameObject.SetActive(false);
        }
    }
}
