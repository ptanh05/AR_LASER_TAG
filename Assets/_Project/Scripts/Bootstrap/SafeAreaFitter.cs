using UnityEngine;

namespace ARLaserTag.Bootstrap
{
    /// <summary>
    /// Co RectTransform của panel cha theo vùng an toàn của màn hình thiết bị.
    /// Gắn vào một GameObject con trực tiếp của Canvas.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        RectTransform _rectTransform;
        Rect _lastSafeArea;

        void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
        }

        void Start() => Apply();

        void Update()
        {
            // Chỉ cập nhật khi safe area thay đổi (tránh tốn CPU mỗi frame)
            if (_lastSafeArea != Screen.safeArea)
                Apply();
        }

        void Apply()
        {
            var safeArea = Screen.safeArea;
            _lastSafeArea = safeArea;

            var anchorMin = safeArea.position;
            var anchorMax = anchorMin + safeArea.size;

            anchorMin.x /= Screen.width;
            anchorMin.y /= Screen.height;
            anchorMax.x /= Screen.width;
            anchorMax.y /= Screen.height;

            _rectTransform.anchorMin = anchorMin;
            _rectTransform.anchorMax = anchorMax;
            _rectTransform.offsetMin = Vector2.zero;
            _rectTransform.offsetMax = Vector2.zero;
        }
    }
}
