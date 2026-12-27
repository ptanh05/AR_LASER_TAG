using System;
using UnityEngine;
using UnityEngine.UI;

namespace ARLaserTag.UI
{
    /// <summary>Bảng các ảnh đại diện để chọn; ảnh đang dùng có viền.</summary>
    public sealed class AvatarPicker : MonoBehaviour
    {
        [SerializeField] private AvatarSet _avatars;

        [Tooltip("Mỗi nút ứng với một ảnh trong bộ, theo thứ tự.")]
        [SerializeField] private Button[] _buttons;
        [SerializeField] private GameObject[] _marks;

        /// <summary>Gọi một lần trước khi hiện lần đầu.</summary>
        public void Setup(Action<int> onPicked)
        {
            for (int i = 0; i < _buttons.Length; i++)
            {
                int index = i;
                _buttons[i].onClick.AddListener(() => onPicked(index));
            }
        }

        public void Show(int avatar)
        {
            Sprite current = _avatars.Get(avatar);
            for (int i = 0; i < _marks.Length; i++) _marks[i].SetActive(_avatars.Get(i) == current);
        }
    }
}
