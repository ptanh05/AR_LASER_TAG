using System;
using System.Collections.Generic;

namespace ARLaserTag.UI
{
    /// <summary>Ngăn xếp màn hình: màn hình trên cùng nhận thao tác, hộp thoại đè lên màn hình bên dưới.</summary>
    public sealed class ScreenNavigator
    {
        private readonly List<UiScreen> _stack = new List<UiScreen>();
        private readonly UiScreen _background;

        /// <param name="background">Nền che camera, mở khi có màn hình không phải hộp thoại.</param>
        public ScreenNavigator(UiScreen background) =>
            _background = background != null ? background : throw new ArgumentNullException(nameof(background));

        public UiScreen Current => _stack.Count > 0 ? _stack[_stack.Count - 1] : null;

        /// <summary>Bỏ mọi màn hình đang mở và mở màn hình này.</summary>
        public void Show(UiScreen screen)
        {
            CloseExcept(screen);
            _stack.Clear();
            Push(screen);
        }

        public void Push(UiScreen screen)
        {
            if (_stack.Contains(screen)) throw new InvalidOperationException($"{screen.name} đang mở.");
            _stack.Add(screen);
            Refresh();
        }

        /// <summary>Đóng màn hình trên cùng và mở lại màn hình bên dưới.</summary>
        public void Back()
        {
            if (_stack.Count == 0) return;
            Current.Close();
            _stack.RemoveAt(_stack.Count - 1);
            Refresh();
        }

        public void CloseAll()
        {
            CloseExcept(null);
            _stack.Clear();
            _background.Close();
        }

        private void CloseExcept(UiScreen kept)
        {
            foreach (UiScreen screen in _stack)
                if (screen != kept) screen.Close();
        }

        private void Refresh()
        {
            bool covered = false;
            for (int i = _stack.Count - 1; i >= 0; i--)
            {
                if (covered)
                {
                    _stack[i].Close();
                }
                else
                {
                    _stack[i].Open();
                    _stack[i].SetTouchable(_stack[i] == Current);
                }
                covered |= !_stack[i].IsOverlay;
            }
            if (covered) _background.Open();
            else _background.Close();
        }
    }
}
