using System;
using System.Collections.Generic;

namespace ARLaserTag.Weapons
{
    /// <summary>Các khẩu súng người chơi mang theo và khẩu đang cầm.</summary>
    public sealed class WeaponInventory
    {
        private readonly WeaponState[] _weapons;
        private readonly float _switchSeconds;
        private float _switchRemaining;

        public WeaponInventory(IReadOnlyList<WeaponDefinition> weapons, float switchSeconds)
        {
            if (weapons == null || weapons.Count == 0)
                throw new ArgumentException("Phải có ít nhất một khẩu súng.", nameof(weapons));

            _weapons = new WeaponState[weapons.Count];
            for (int i = 0; i < _weapons.Length; i++) _weapons[i] = new WeaponState(weapons[i]);
            _switchSeconds = switchSeconds;
        }

        public int Count => _weapons.Length;
        public int CurrentIndex { get; private set; }
        public WeaponState Current => _weapons[CurrentIndex];
        public WeaponState this[int index] => _weapons[index];
        public bool IsSwitching => _switchRemaining > 0f;

        /// <summary>Tiến độ đổi súng từ 0 tới 1; bằng 1 khi không đổi.</summary>
        public float SwitchProgress => IsSwitching ? 1f - _switchRemaining / _switchSeconds : 1f;

        /// <summary>Tiến thời gian và trả về số phát mà súng đang cầm bắn ra.</summary>
        public int Tick(float deltaTime, bool trigger)
        {
            for (int i = 0; i < _weapons.Length; i++)
                if (i != CurrentIndex) _weapons[i].TickHolstered(deltaTime);

            if (IsSwitching)
            {
                _switchRemaining -= deltaTime;
                Current.TickHolstered(deltaTime);
                return 0;
            }
            return Current.Tick(deltaTime, trigger);
        }

        /// <summary>Đổi sang khẩu cách khẩu đang cầm <paramref name="step"/> vị trí, quay vòng ở hai đầu.</summary>
        public void Cycle(int step)
        {
            int next = ((CurrentIndex + step) % Count + Count) % Count;
            if (next == CurrentIndex) return;

            Current.Holster();
            CurrentIndex = next;
            _switchRemaining = _switchSeconds;
        }

        public bool Reload() => !IsSwitching && Current.StartReload();

        /// <summary>Nạp đầy mọi súng; vẫn giữ khẩu đang cầm.</summary>
        public void RefillAll()
        {
            _switchRemaining = 0f;
            foreach (WeaponState weapon in _weapons) weapon.Refill();
        }
    }
}
