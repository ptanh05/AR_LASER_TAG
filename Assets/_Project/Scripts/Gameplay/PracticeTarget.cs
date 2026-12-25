using UnityEngine;

namespace ARLaserTag.Gameplay
{
    /// <summary>Một mục tiêu tập bắn: tấm bia lơ lửng, cột mảnh và vòng tròn đánh dấu trên sàn.</summary>
    [DisallowMultipleComponent]
    public sealed class PracticeTarget : MonoBehaviour
    {
        [SerializeField] private Transform _board;
        [SerializeField] private Transform _pole;

        /// <summary>Tâm tấm bia trong tọa độ thế giới.</summary>
        public Vector3 BoardPosition => _board.position;

        /// <summary>Đặt mục tiêu theo tọa độ sân. Đối tượng cha phải trùng với khung tọa độ sân.</summary>
        public void Place(TargetPlacement placement)
        {
            Vector3 p = placement.Position;
            transform.localPosition = new Vector3(p.x, 0f, p.z);
            transform.localRotation = Quaternion.AngleAxis(placement.YawDegrees, Vector3.up);
            _board.localPosition = new Vector3(0f, p.y, 0f);

            // Cột là khối lập phương đơn vị kéo từ sàn tới tâm bia.
            Vector3 scale = _pole.localScale;
            _pole.localScale = new Vector3(scale.x, p.y, scale.z);
            _pole.localPosition = new Vector3(0f, p.y * 0.5f, 0f);
        }
    }
}
