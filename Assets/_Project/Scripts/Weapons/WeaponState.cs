using System;
using UnityEngine;

namespace ARLaserTag.Weapons
{
    /// <summary>Đạn, nhịp bắn và việc nạp đạn của một khẩu súng.</summary>
    public sealed class WeaponState
    {
        private float _cooldown;
        private float _reloadRemaining;
        private bool _triggerWasHeld;

        public WeaponState(WeaponDefinition definition)
        {
            Definition = definition != null ? definition : throw new ArgumentNullException(nameof(definition));
            Ammo = definition.MagazineSize;
        }

        public WeaponDefinition Definition { get; }
        public int Ammo { get; private set; }
        public bool IsReloading { get; private set; }
        public bool CanReload => !IsReloading && Ammo < Definition.MagazineSize;

        /// <summary>Tiến độ nạp từ 0 tới 1; bằng 0 khi không nạp.</summary>
        public float ReloadProgress =>
            IsReloading ? Mathf.Clamp01(1f - _reloadRemaining / Definition.ReloadSeconds) : 0f;

        /// <summary>Tiến thời gian của súng đang cầm và trả về số phát bắn ra trong khung hình này.</summary>
        public int Tick(float deltaTime, bool trigger)
        {
            // Đang giữ cò thì phần thời gian dư của khung hình được cộng dồn, nếu không FPS thấp
            // sẽ làm súng bắn chậm hơn thông số.
            float carry = trigger && _triggerWasHeld ? deltaTime : 0f;
            _cooldown = Mathf.Max(_cooldown - deltaTime, -carry);
            _triggerWasHeld = trigger;

            if (IsReloading)
            {
                _reloadRemaining -= deltaTime;
                if (_reloadRemaining > 0f) return 0;
                IsReloading = false;
                Ammo = Definition.MagazineSize;
                _cooldown = Mathf.Max(_cooldown, 0f);
            }

            int shots = 0;
            while (trigger && Ammo > 0 && _cooldown <= 0f)
            {
                Ammo--;
                shots++;
                _cooldown += Definition.ShotInterval;
            }

            if (Ammo == 0 && _cooldown <= 0f) StartReload();
            return shots;
        }

        /// <summary>Súng đang cất vẫn phải chờ hết nhịp bắn, để đổi súng qua lại không giúp bắn nhanh hơn.</summary>
        public void TickHolstered(float deltaTime) => _cooldown = Mathf.Max(_cooldown - deltaTime, 0f);

        public bool StartReload()
        {
            if (!CanReload) return false;
            IsReloading = true;
            _reloadRemaining = Definition.ReloadSeconds;
            return true;
        }

        /// <summary>Cất súng: bỏ lần nạp đang dở, số đạn giữ nguyên.</summary>
        public void Holster()
        {
            IsReloading = false;
            _triggerWasHeld = false;
        }

        public void Refill()
        {
            Holster();
            _cooldown = 0f;
            Ammo = Definition.MagazineSize;
        }
    }
}
