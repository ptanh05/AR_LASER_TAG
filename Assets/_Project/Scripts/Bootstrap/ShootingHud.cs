using System;
using ARLaserTag.Core;
using ARLaserTag.Gameplay;
using ARLaserTag.UI;
using ARLaserTag.Weapons;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARLaserTag.Bootstrap
{
    /// <summary>Giao diện khi bắn: tâm ngắm, nút bắn, nạp đạn, đổi súng và số đạn.</summary>
    public sealed class ShootingHud : MonoBehaviour
    {
        [SerializeField] private GameObject _content;

        [Tooltip("Nằm ngoài vùng an toàn để trùng với giữa màn hình, nơi tia bắn đi qua.")]
        [SerializeField] private GameObject _crosshair;
        [SerializeField] private Graphic[] _hitMarks;
        [SerializeField] private Color _hitColor = Color.white;
        [SerializeField] private Color _killColor = new Color(1f, 0.54f, 0f);
        [Tooltip("Trúng nhưng bị khiên chặn.")]
        [SerializeField] private Color _blockedColor = new Color(0.72f, 0.45f, 1f);
        [SerializeField, Min(0.01f)] private float _hitMarkSeconds = 0.18f;

        [Header("Súng")]
        [SerializeField] private HoldButton _fireButton;
        [SerializeField] private Button _reloadButton;
        [SerializeField] private Button _previousButton;
        [SerializeField] private Button _nextButton;
        [SerializeField] private TMP_Text _weaponText;
        [SerializeField] private TMP_Text _ammoText;
        [SerializeField] private RectTransform _reloadFill;

        [Header("Khác")]
        [SerializeField] private Button _pauseButton;
        [SerializeField] private MatchHud _match;
        [SerializeField] private BossHud _boss;
        [SerializeField] private DamageOverlay _damage;
        [SerializeField] private MirroredLayout _layout;
        [SerializeField] private GameObject _message;
        [SerializeField] private TMP_Text _messageText;

        private PlayerWeapons _weapons;
        private IArenaCalibrationService _calibration;
        private bool _open;
        private float _hitMarkRemaining;
        private WeaponState _shownWeapon;
        private int _shownAmmo;
        private bool _shownReloading;

        public event Action PauseRequested;

        internal RectTransform FireButton => (RectTransform)_fireButton.transform;
        internal RectTransform ReloadButton => (RectTransform)_reloadButton.transform;

        public void Setup(PlayerWeapons weapons, IArenaCalibrationService calibration, Transform viewer)
        {
            _damage.Setup(viewer);
            _weapons = weapons;
            _calibration = calibration;
            _weapons.TargetHit += OnTargetHit;
            _calibration.Changed += RefreshMessage;

            _reloadButton.onClick.AddListener(() => _weapons.Reload());
            _previousButton.onClick.AddListener(() => _weapons.CycleWeapon(-1));
            _nextButton.onClick.AddListener(() => _weapons.CycleWeapon(1));
            _pauseButton.onClick.AddListener(() => PauseRequested?.Invoke());
            SetOpen(false);
        }

        public void SetOpen(bool open)
        {
            _open = open;
            _content.SetActive(open);
            _crosshair.SetActive(open);
            ShowHitMarks(0f);
            _shownWeapon = null;
            if (open) RefreshMessage();
        }

        public void SetMatch(PracticeMatch match) => _match.Show(match);

        /// <summary>Xóa thông báo còn lại của ván trước.</summary>
        public void ClearMessages() => _boss.Clear();

        /// <summary>Báo trúng theo kết luận của chủ phòng.</summary>
        public void ShowHit(HitSummary summary) => OnTargetHit(summary);

        /// <summary>Đặt nút bắn bên trái cho người thuận tay trái.</summary>
        public void SetLeftHanded(bool leftHanded) => _layout.SetMirrored(leftHanded);

        private void OnDestroy()
        {
            if (_weapons != null) _weapons.TargetHit -= OnTargetHit;
            if (_calibration != null) _calibration.Changed -= RefreshMessage;
        }

        private void Update()
        {
            if (!_open) return;

            bool canShoot = _weapons.CanShoot;
            // Nút bắn tắt khi đang nạp để phản hồi thị giác; IsHeld của Selectable giữ trạng thái ngón tay
            // nên khi nút bật lại (nạp xong) người chơi không cần nhấc tay rồi bấm lại.
            WeaponState weapon = _weapons.Inventory.Current;
            bool canFire = canShoot && !weapon.IsReloading;
            if (_fireButton.interactable != canFire) _fireButton.interactable = canFire;
            if (_crosshair.activeSelf != _weapons.CanAim) _crosshair.SetActive(_weapons.CanAim);
            _weapons.TriggerHeld = _fireButton.IsHeld;

            _reloadButton.interactable = canShoot && weapon.CanReload;
            RefreshWeapon(weapon);
            _reloadFill.anchorMax = new Vector2(weapon.ReloadProgress, 1f);

            if (_hitMarkRemaining > 0f) ShowHitMarks(_hitMarkRemaining - Time.deltaTime);
        }

        // Chỉ ghi lại chữ khi nội dung đổi, vì mỗi lần ghi là một lần dựng lại lưới chữ.
        private void RefreshWeapon(WeaponState weapon)
        {
            if (weapon == _shownWeapon && weapon.Ammo == _shownAmmo && weapon.IsReloading == _shownReloading) return;

            if (weapon != _shownWeapon) _weaponText.text = weapon.Definition.DisplayName;
            if (weapon.IsReloading) _ammoText.text = "Đang nạp";
            else _ammoText.SetText("{0} / {1}", weapon.Ammo, weapon.Definition.MagazineSize);

            _shownWeapon = weapon;
            _shownAmmo = weapon.Ammo;
            _shownReloading = weapon.IsReloading;
        }

        private void RefreshMessage()
        {
            bool tracked = _calibration.Phase == CalibrationPhase.Calibrated;
            _message.SetActive(!tracked);
            if (!tracked) _messageText.text = CalibrationText.ForPhase(_calibration.Phase, _calibration.FailureReason);
        }

        private void OnTargetHit(HitSummary summary)
        {
            Color color = summary.Kills > 0 ? _killColor : summary.Hits > 0 ? _hitColor : _blockedColor;
            foreach (Graphic mark in _hitMarks) mark.color = color;
            ShowHitMarks(_hitMarkSeconds);
        }

        private void ShowHitMarks(float remaining)
        {
            _hitMarkRemaining = remaining;
            bool visible = remaining > 0f;
            foreach (Graphic mark in _hitMarks)
                if (mark.enabled != visible) mark.enabled = visible;
        }
    }
}
