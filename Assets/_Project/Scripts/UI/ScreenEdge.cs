using UnityEngine;

namespace ARLaserTag.UI
{
    /// <summary>Tìm hướng tới vật nằm ngoài màn hình và đặt mũi tên chỉ về phía đó.</summary>
    public static class ScreenEdge
    {
        /// <param name="edge">Phần mép màn hình vẫn coi là ngoài tầm nhìn, theo tỉ lệ.</param>
        /// <param name="direction">Hướng trên màn hình tới vật, dài 1 đơn vị.</param>
        public static bool IsOffScreen(Camera camera, Vector3 worldPosition, float edge, out Vector2 direction)
        {
            // Hướng tính theo góc nhìn chứ không theo điểm chiếu, vì điểm chiếu bị lật khi vật ở sau lưng.
            Vector3 local = camera.transform.InverseTransformPoint(worldPosition);
            var side = new Vector2(local.x, local.y);
            direction = side.sqrMagnitude > 1e-6f ? side.normalized : Vector2.right;
            if (local.z <= 0f)
            {
                // Ở sau lưng thì chỉ sang trái hoặc phải để người chơi quay người.
                direction = local.x < 0f ? Vector2.left : Vector2.right;
                return true;
            }
            Vector3 view = camera.WorldToViewportPoint(worldPosition);
            return view.x < edge || view.x > 1f - edge || view.y < edge || view.y > 1f - edge;
        }

        /// <param name="ratio">Khoảng cách từ giữa màn hình, theo tỉ lệ nửa chiều rộng và nửa chiều cao.</param>
        public static void Place(RectTransform arrow, Vector2 direction, Vector2 ratio)
        {
            Vector2 half = ((RectTransform)arrow.parent).rect.size * 0.5f;
            arrow.anchoredPosition = Vector2.Scale(direction, Vector2.Scale(half, ratio));
            arrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        }
    }
}
