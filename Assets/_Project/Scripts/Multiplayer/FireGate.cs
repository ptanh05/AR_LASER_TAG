using System;
using ARLaserTag.Weapons;

namespace ARLaserTag.Multiplayer
{
    /// <summary>
    /// Chủ phòng tự đếm nhịp bắn và băng đạn của từng khẩu, để máy khách sửa game cũng không bắn nhanh
    /// hơn súng cho phép. Có dung sai vì gói tin tới không đều.
    /// </summary>
    internal sealed class FireGate
    {
        private readonly WeaponDefinition _weapon;
        private readonly MultiplayerSettings _settings;
        private double _lastShot;
        private double _tokens;
        private int _fired;

        public FireGate(WeaponDefinition weapon, MultiplayerSettings settings)
        {
            _weapon = weapon;
            _settings = settings;
            Refill();
        }

        private double MaxTokens => 1.0 + _weapon.ShotsPerSecond * _settings.BurstSeconds;

        public void Refill()
        {
            _fired = 0;
            _tokens = MaxTokens;
            _lastShot = double.NegativeInfinity;
        }

        public ShotVerdict TryFire(double now)
        {
            double gap = now - _lastShot;
            double tokens = double.IsInfinity(gap)
                ? MaxTokens
                : Math.Min(MaxTokens, _tokens + gap * _weapon.ShotsPerSecond * _settings.FireRateTolerance);
            if (tokens < 1.0) return ShotVerdict.TooFast;

            // Máy khách không báo lúc nạp đạn: đủ lâu không bắn thì coi như đã nạp.
            bool reloaded = gap >= _weapon.ReloadSeconds - _settings.ReloadToleranceSeconds;
            if (!reloaded && _fired >= _weapon.MagazineSize) return ShotVerdict.EmptyMagazine;

            _fired = reloaded ? 1 : _fired + 1;
            _tokens = tokens - 1.0;
            _lastShot = now;
            return ShotVerdict.Accepted;
        }
    }

    /// <summary>Kết luận của chủ phòng về một phát bắn.</summary>
    public enum ShotVerdict
    {
        Accepted,
        NotPlaying,
        Dead,
        NotCarried,
        BadAim,
        WrongPlace,
        TooFast,
        EmptyMagazine
    }
}
