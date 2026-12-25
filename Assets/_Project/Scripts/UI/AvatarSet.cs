using UnityEngine;

namespace ARLaserTag.UI
{
    /// <summary>Các ảnh đại diện có sẵn. Chỉ thêm vào cuối, vì file lưu ghi số thứ tự.</summary>
    [CreateAssetMenu(menuName = "AR Laser Tag/Bộ ảnh đại diện", fileName = "AvatarSet")]
    public sealed class AvatarSet : ScriptableObject
    {
        [SerializeField] private Sprite[] _sprites = { };

        public int Count => _sprites.Length;

        /// <summary>Ảnh theo số thứ tự; số không có thì lấy ảnh đầu tiên.</summary>
        public Sprite Get(int index) => _sprites[index >= 0 && index < _sprites.Length ? index : 0];
    }
}
