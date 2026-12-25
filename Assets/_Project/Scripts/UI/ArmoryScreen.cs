using System;
using System.Collections.Generic;
using ARLaserTag.Weapons;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARLaserTag.UI
{
    /// <summary>Kho vũ khí: xem thông số từng khẩu và trang bị.</summary>
    public sealed class ArmoryScreen : MenuScreen
    {
        [Tooltip("Mỗi ô ứng với một khẩu trong WeaponSettings, theo thứ tự.")]
        [SerializeField] private WeaponCell[] _cells;

        [Header("Khẩu đang xem")]
        [SerializeField] private Image _icon;
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _descriptionText;
        [SerializeField] private StatBar _damageBar;
        [SerializeField] private StatBar _rateBar;
        [SerializeField] private StatBar _rangeBar;
        [SerializeField] private StatBar _magazineBar;
        [SerializeField] private StatBar _reloadBar;

        [Header("Trang bị")]
        [SerializeField] private Button _primaryButton;
        [SerializeField] private TMP_Text _primaryLabel;
        [SerializeField] private Button _secondaryButton;
        [SerializeField] private TMP_Text _secondaryLabel;

        private WeaponDefinition _shown;

        protected override void OnSetup()
        {
            for (int i = 0; i < _cells.Length; i++)
            {
                WeaponDefinition weapon = Context.Weapons.Weapons[i];
                _cells[i].Button.onClick.AddListener(() =>
                {
                    _shown = weapon;
                    Refresh();
                });
            }
            _primaryButton.onClick.AddListener(() => Equip(true));
            _secondaryButton.onClick.AddListener(() => Equip(false));
        }

        protected override void Refresh()
        {
            WeaponDefinition primary = Context.Primary, secondary = Context.Secondary;
            if (_shown == null) _shown = primary;

            IReadOnlyList<WeaponDefinition> weapons = Context.Weapons.Weapons;
            for (int i = 0; i < _cells.Length; i++)
            {
                string badge = weapons[i] == primary ? Texts.Get("weapon.primary")
                    : weapons[i] == secondary ? Texts.Get("weapon.secondary") : null;
                _cells[i].Show(weapons[i], badge, weapons[i] == _shown);
            }

            _icon.sprite = _shown.Icon;
            _nameText.text = _shown.DisplayName;
            _descriptionText.text = Texts.Get($"weapon.{_shown.Id}.desc");
            _damageBar.Show(Texts.Format("format.number", _shown.Damage), Ratio(w => w.Damage));
            _rateBar.Show(Texts.Format("format.rate", _shown.ShotsPerSecond), Ratio(w => w.ShotsPerSecond));
            _rangeBar.Show(Texts.Format("format.meters", _shown.RangeMeters), Ratio(w => w.RangeMeters));
            _magazineBar.Show(Texts.Format("format.rounds", _shown.MagazineSize), Ratio(w => w.MagazineSize));
            // Nạp càng nhanh thì thanh càng dài.
            _reloadBar.Show(Texts.Format("format.seconds", _shown.ReloadSeconds), Ratio(w => 1f / w.ReloadSeconds));

            ShowEquip(_primaryButton, _primaryLabel, _shown == primary, "armory.equip_primary", "armory.is_primary");
            ShowEquip(_secondaryButton, _secondaryLabel, _shown == secondary, "armory.equip_secondary", "armory.is_secondary");
        }

        private void ShowEquip(Button button, TMP_Text label, bool equipped, string equipKey, string equippedKey)
        {
            button.interactable = !equipped;
            label.text = Texts.Get(equipped ? equippedKey : equipKey);
        }

        private float Ratio(Func<WeaponDefinition, float> stat)
        {
            float best = 0f;
            foreach (WeaponDefinition weapon in Context.Weapons.Weapons) best = Mathf.Max(best, stat(weapon));
            return best > 0f ? stat(_shown) / best : 0f;
        }

        private void Equip(bool primary)
        {
            Context.Player.Equip(_shown.Id, primary);
            Refresh();
        }
    }
}
