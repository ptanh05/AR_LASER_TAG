using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARLaserTag.UI
{
    /// <summary>Một hàng nút mà chỉ một nút được chọn.</summary>
    [DisallowMultipleComponent]
    public sealed class ChoiceRow : MonoBehaviour
    {
        [SerializeField] private Button[] _buttons;
        [SerializeField] private TMP_Text[] _labels;
        [SerializeField] private GameObject[] _marks;

        public IReadOnlyList<Button> Buttons => _buttons;
        public int Selected { get; private set; }

        public event Action<int> Changed;

        public void Setup(IReadOnlyList<string> labels, int selected)
        {
            if (labels.Count != _buttons.Length)
                throw new ArgumentException($"{name} có {_buttons.Length} nút nhưng nhận {labels.Count} lựa chọn.");
            for (int i = 0; i < _buttons.Length; i++)
            {
                int index = i;
                _labels[i].text = labels[i];
                _buttons[i].onClick.AddListener(() => Select(index));
            }
            Select(selected);
        }

        public void Select(int index)
        {
            Selected = index;
            for (int i = 0; i < _marks.Length; i++) _marks[i].SetActive(i == index);
            Changed?.Invoke(index);
        }
    }
}
