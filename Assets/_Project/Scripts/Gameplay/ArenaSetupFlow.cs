using System;
using UnityEngine;

namespace ARLaserTag.Gameplay
{
    public enum ArenaSetupStep
    {
        /// <summary>Chưa có gốc sân nên chưa biết đặt sân ở đâu.</summary>
        WaitingForOrigin,

        /// <summary>Người chơi đang chỉnh kích thước cho vừa phòng.</summary>
        Adjusting,

        /// <summary>Kích thước đã được xác nhận.</summary>
        Confirmed
    }

    /// <summary>
    /// Các bước đặt sân. Kích thước đã xác nhận được giữ lại khi phải quét lại marker A,
    /// vì căn phòng không đổi.
    /// </summary>
    public sealed class ArenaSetupFlow
    {
        private readonly ArenaLayoutSettings _settings;
        private readonly int _maxWidthSteps;
        private readonly int _maxLengthSteps;

        // Lưu bằng số bước để cộng trừ nhiều lần không tích lũy sai số.
        private int _widthSteps;
        private int _lengthSteps;
        private bool _hasOrigin;
        private bool _confirmed;

        public ArenaSetupFlow(ArenaLayoutSettings settings)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            _settings = settings;
            _maxWidthSteps = Steps(settings.MaxWidthMeters - settings.MinWidthMeters);
            _maxLengthSteps = Steps(settings.MaxLengthMeters - settings.MinLengthMeters);
            _widthSteps = Mathf.Clamp(Steps(settings.DefaultWidthMeters - settings.MinWidthMeters), 0, _maxWidthSteps);
            _lengthSteps = Mathf.Clamp(Steps(settings.DefaultLengthMeters - settings.MinLengthMeters), 0, _maxLengthSteps);
        }

        public ArenaSetupStep Step =>
            !_hasOrigin ? ArenaSetupStep.WaitingForOrigin
            : _confirmed ? ArenaSetupStep.Confirmed
            : ArenaSetupStep.Adjusting;

        public ArenaSize Size => new ArenaSize(
            _settings.MinWidthMeters + _widthSteps * _settings.SizeStepMeters,
            _settings.MinLengthMeters + _lengthSteps * _settings.SizeStepMeters);

        /// <summary>Kích thước do chủ phòng quyết định, máy này không được sửa.</summary>
        public bool Locked { get; private set; }

        /// <summary>
        /// Sân do game tự đặt chứ người chơi không chọn. Biên của nó không ứng với khoảng trống nào trong phòng,
        /// nên không vẽ biên và không cảnh báo.
        /// </summary>
        public bool Automatic { get; private set; }

        /// <summary>Gọi khi bước hoặc kích thước thay đổi.</summary>
        public event Action Changed;

        public bool CanResizeWidth(int steps) => CanResize(_widthSteps, steps, _maxWidthSteps);
        public bool CanResizeLength(int steps) => CanResize(_lengthSteps, steps, _maxLengthSteps);

        /// <summary>Đổi chiều rộng; không làm gì nếu vượt giới hạn hoặc không ở bước chỉnh.</summary>
        public void ResizeWidth(int steps)
        {
            if (!CanResizeWidth(steps)) return;
            _widthSteps += steps;
            Changed?.Invoke();
        }

        /// <summary>Đổi chiều dài; không làm gì nếu vượt giới hạn hoặc không ở bước chỉnh.</summary>
        public void ResizeLength(int steps)
        {
            if (!CanResizeLength(steps)) return;
            _lengthSteps += steps;
            Changed?.Invoke();
        }

        public void Confirm()
        {
            if (Step != ArenaSetupStep.Adjusting) return;
            _confirmed = true;
            Changed?.Invoke();
        }

        /// <summary>Game vừa tự đặt gốc sân: dùng luôn kích thước hiện có, không hỏi người chơi.</summary>
        public void ConfirmAutomatic()
        {
            _hasOrigin = true;
            _confirmed = true;
            Automatic = true;
            Changed?.Invoke();
        }

        /// <summary>Người chơi muốn tự chọn sân: quay về bước chỉnh nếu sân đang là sân tự đặt.</summary>
        public void DropAutomatic()
        {
            if (!Automatic) return;
            Automatic = false;
            _confirmed = false;
            Changed?.Invoke();
        }

        /// <summary>Dùng kích thước của chủ phòng, coi như đã xác nhận.</summary>
        public void Lock(ArenaSize size)
        {
            int width = Mathf.Clamp(Steps(size.Width - _settings.MinWidthMeters), 0, _maxWidthSteps);
            int length = Mathf.Clamp(Steps(size.Length - _settings.MinLengthMeters), 0, _maxLengthSteps);
            if (Locked && width == _widthSteps && length == _lengthSteps) return;
            Locked = true;
            Automatic = false;
            _confirmed = true;
            _widthSteps = width;
            _lengthSteps = length;
            Changed?.Invoke();
        }

        /// <summary>Cho sửa lại; kích thước vừa dùng được giữ nguyên.</summary>
        public void Unlock()
        {
            if (!Locked) return;
            Locked = false;
            Changed?.Invoke();
        }

        /// <summary>Quay lại bước chỉnh kích thước.</summary>
        public void Edit()
        {
            if (Locked || Step != ArenaSetupStep.Confirmed) return;
            _confirmed = false;
            Automatic = false;
            Changed?.Invoke();
        }

        /// <summary>Báo gốc sân vừa có hoặc vừa mất.</summary>
        public void SetHasOrigin(bool hasOrigin)
        {
            if (_hasOrigin == hasOrigin) return;
            _hasOrigin = hasOrigin;
            Changed?.Invoke();
        }

        private bool CanResize(int current, int steps, int max) =>
            Step == ArenaSetupStep.Adjusting && current + steps >= 0 && current + steps <= max;

        private int Steps(float meters) => Mathf.RoundToInt(meters / _settings.SizeStepMeters);
    }
}
