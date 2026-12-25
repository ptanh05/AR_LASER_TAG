using System;
using UnityEngine;

namespace ARLaserTag.Weapons
{
    /// <summary>
    /// Giữ mô hình của mọi khẩu súng trước camera và cho chúng giật, nạp đạn, đổi súng theo <see cref="WeaponInventory"/>.
    /// Mô hình là con của camera để không bị trễ khi vị trí camera được cập nhật ngay trước lúc vẽ.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WeaponRig : MonoBehaviour
    {
        [SerializeField] private WeaponSettings _settings;

        private WeaponInventory _inventory;
        private WeaponView[] _views;

        // Số thứ tự trong danh sách súng của game, không phải trong túi súng đang mang.
        private int _shown = -1;
        private int _outgoing;
        private int _current;
        private float _sinceShot = float.MaxValue;
        private float _sinceLeftShot = float.MaxValue;
        private float _breathing;

        /// <summary>Súng đang hiện trên màn hình; null khi súng đang tắt.</summary>
        public WeaponView VisibleView => _shown >= 0 ? _views[_shown] : null;

        public void Setup(WeaponInventory inventory, Camera playerCamera)
        {
            _views = new WeaponView[_settings.Weapons.Count];
            for (int i = 0; i < _views.Length; i++)
            {
                WeaponPresentation presentation = _settings.Weapons[i].Presentation;
                _views[i] = Instantiate(presentation.ViewPrefab, playerCamera.transform, false);
                _views[i].Setup(presentation);
                _views[i].gameObject.SetActive(false);
            }
            SetInventory(inventory);
        }

        /// <summary>Đổi túi súng; chỉ gọi khi súng đang ẩn.</summary>
        public void SetInventory(WeaponInventory inventory) =>
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));

        /// <summary>Hiện khẩu đang cầm ở tư thế nghỉ, hoặc ẩn tất cả.</summary>
        public void SetVisible(bool visible)
        {
            _current = _outgoing = CurrentView();
            ForgetShots();
            Show(visible ? _current : -1);
            if (visible) Tick(0f, true);
        }

        public Vector3 MuzzlePosition(bool left) => _views[_current].MuzzlePosition(left);

        public void OnFired(bool left)
        {
            if (left) _sinceLeftShot = 0f;
            else _sinceShot = 0f;
        }

        /// <param name="ready">false thì phần phát sáng tối đi, báo rằng súng đang bị khóa.</param>
        public void Tick(float deltaTime, bool ready)
        {
            if (_shown < 0) return;

            int current = CurrentView();
            if (current != _current)
            {
                // Bấm đổi liên tiếp: khẩu đang thấy trên màn hình mới là khẩu phải hạ xuống.
                _outgoing = _shown;
                _current = current;
                ForgetShots();
            }
            float switching = _inventory.SwitchProgress;
            Show(switching < 0.5f ? _outgoing : _current);

            WeaponPresentation look = _settings.Weapons[_shown].Presentation;
            float reload = _inventory.Current.ReloadProgress;
            float kick = WeaponMotion.Kick(_sinceShot, look.KickSeconds);
            float leftKick = WeaponMotion.Kick(_sinceLeftShot, look.KickSeconds);
            float bodyKick = Mathf.Max(kick, leftKick);
            float lowered = WeaponMotion.Lowered(switching);
            float tilt = WeaponMotion.ReloadTilt(reload);
            _breathing = Mathf.Repeat(_breathing + deltaTime / _settings.BreathingSeconds, 1f);

            Vector3 position = look.HoldPosition;
            position.y += Mathf.Sin(_breathing * Mathf.PI * 2f) * _settings.BreathingMeters;
            position.y -= lowered * _settings.LowerMeters;
            position.z -= bodyKick * look.KickMeters;
            Vector3 angles = look.HoldAngles + _settings.ReloadAngles * tilt;
            angles.x += lowered * _settings.LowerDegrees - bodyKick * look.KickDegrees;

            WeaponView view = _views[_shown];
            view.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(angles));
            view.Pose(kick, leftKick, WeaponMotion.MagazineOut(reload), _settings.MagazineDropMeters, deltaTime);
            view.SetGlow(!ready ? _settings.LockedGlow : Mathf.Lerp(1f, _settings.ReloadGlow, tilt) + bodyKick * _settings.KickGlow);

            _sinceShot += deltaTime;
            _sinceLeftShot += deltaTime;
        }

        private int CurrentView()
        {
            WeaponDefinition weapon = _inventory.Current.Definition;
            for (int i = 0; i < _settings.Weapons.Count; i++)
                if (_settings.Weapons[i] == weapon) return i;
            throw new InvalidOperationException($"Súng '{weapon.Id}' không có trong cấu hình.");
        }

        private void ForgetShots() => _sinceShot = _sinceLeftShot = float.MaxValue;

        private void Show(int index)
        {
            if (index == _shown) return;
            if (_shown >= 0) _views[_shown].gameObject.SetActive(false);
            if (index >= 0) _views[index].gameObject.SetActive(true);
            _shown = index;
        }
    }
}
