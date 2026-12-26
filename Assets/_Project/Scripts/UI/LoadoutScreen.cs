using System;
using System.Collections.Generic;
using ARLaserTag.Gameplay;
using ARLaserTag.Multiplayer;
using ARLaserTag.Weapons;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARLaserTag.UI
{
    /// <summary>Chọn hai khẩu súng mang vào ván tính giờ.</summary>
    public sealed class LoadoutScreen : MenuScreen
    {
        [SerializeField] private TMP_Text _modeText;
        [SerializeField] private WeaponCell _primarySlot;
        [SerializeField] private WeaponCell _secondarySlot;

        [Tooltip("Mỗi ô ứng với một khẩu trong WeaponSettings, theo thứ tự.")]
        [SerializeField] private WeaponCell[] _cells;
        [SerializeField] private Button _startButton;

        private MatchMode _mode;
        private RoomMode _roomMode;
        private bool _editingPrimary = true;

        public event Action<MatchMode> StartRequested;

        public void SetMode(MatchMode mode)
        {
            _mode = mode;
            _editingPrimary = true;
        }

        /// <summary>Chọn súng cho trận nhiều người: chọn xong thì quay lại phòng chờ, không vào trận từ đây.</summary>
        public void SetForRoom(RoomMode mode)
        {
            _roomMode = mode;
            SetMode(null);
        }

        protected override void OnSetup()
        {
            _primarySlot.Button.onClick.AddListener(() => EditSlot(true));
            _secondarySlot.Button.onClick.AddListener(() => EditSlot(false));
            _startButton.onClick.AddListener(() => StartRequested?.Invoke(_mode));
            for (int i = 0; i < _cells.Length; i++)
            {
                WeaponDefinition weapon = Context.Weapons.Weapons[i];
                _cells[i].Button.onClick.AddListener(() =>
                {
                    Context.Player.Equip(weapon.Id, _editingPrimary);
                    // Chọn xong ô này thì chuyển sang ô kia để chọn tiếp mà không phải bấm thêm.
                    EditSlot(!_editingPrimary);
                });
            }
        }

        protected override void Refresh()
        {
            _modeText.text = _mode != null ? Context.ModeName(_mode) : RoomTexts.ModeName(Texts, _roomMode);
            _startButton.gameObject.SetActive(_mode != null);
            WeaponDefinition primary = Context.Primary, secondary = Context.Secondary;
            _primarySlot.Show(primary, Texts.Get("weapon.primary"), _editingPrimary);
            _secondarySlot.Show(secondary, Texts.Get("weapon.secondary"), !_editingPrimary);

            IReadOnlyList<WeaponDefinition> weapons = Context.Weapons.Weapons;
            for (int i = 0; i < _cells.Length; i++)
            {
                string badge = weapons[i] == primary ? Texts.Get("weapon.primary")
                    : weapons[i] == secondary ? Texts.Get("weapon.secondary") : null;
                _cells[i].Show(weapons[i], badge, weapons[i] == (_editingPrimary ? primary : secondary));
            }
        }

        private void EditSlot(bool primary)
        {
            _editingPrimary = primary;
            Refresh();
        }
    }
}
