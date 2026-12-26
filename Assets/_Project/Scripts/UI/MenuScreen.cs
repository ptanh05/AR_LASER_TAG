using System;
using System.Collections.Generic;
using ARLaserTag.Core;
using ARLaserTag.Gameplay;
using ARLaserTag.Player;
using ARLaserTag.Weapons;

namespace ARLaserTag.UI
{
    /// <summary>Dữ liệu mà các màn hình cùng cần.</summary>
    public sealed class MenuContext
    {
        public MenuContext(TextCatalog texts, PlayerDataService player, WeaponSettings weapons, MatchSettings matches,
            ILeaderboardService online, PlayerProgress progress)
        {
            Texts = texts ?? throw new ArgumentNullException(nameof(texts));
            Player = player ?? throw new ArgumentNullException(nameof(player));
            Weapons = weapons != null ? weapons : throw new ArgumentNullException(nameof(weapons));
            Matches = matches != null ? matches : throw new ArgumentNullException(nameof(matches));
            Online = online ?? throw new ArgumentNullException(nameof(online));
            Progress = progress ?? throw new ArgumentNullException(nameof(progress));
        }

        public TextCatalog Texts { get; }
        public PlayerDataService Player { get; }
        public WeaponSettings Weapons { get; }
        public MatchSettings Matches { get; }
        public ILeaderboardService Online { get; }
        public PlayerProgress Progress { get; }

        public WeaponDefinition Primary => Weapons.Find(Player.PrimaryWeapon) ?? FirstExcept(Player.SecondaryWeapon);

        public WeaponDefinition Secondary
        {
            get
            {
                WeaponDefinition primary = Primary;
                WeaponDefinition saved = Weapons.Find(Player.SecondaryWeapon);
                return saved != null && saved != primary ? saved : FirstExcept(primary.Id);
            }
        }

        /// <summary>Súng mang vào ván: hai khẩu đã chọn, hoặc mọi khẩu khi tập tự do.</summary>
        public IReadOnlyList<WeaponDefinition> LoadoutFor(MatchMode mode) =>
            mode.IsTimed || mode.IsSurvival ? new[] { Primary, Secondary } : Weapons.Weapons;

        public string ModeName(MatchMode mode) => Texts.Get($"mode.{mode.Id}.name");

        // File lưu có thể chứa mã súng không còn trong game.
        private WeaponDefinition FirstExcept(string id)
        {
            foreach (WeaponDefinition weapon in Weapons.Weapons)
                if (weapon.Id != id) return weapon;
            throw new InvalidOperationException("Cần ít nhất hai khẩu súng.");
        }
    }

    /// <summary>Màn hình có nội dung lấy từ <see cref="MenuContext"/>, làm mới mỗi lần mở.</summary>
    public abstract class MenuScreen : UiScreen
    {
        protected MenuContext Context { get; private set; }
        protected TextCatalog Texts => Context.Texts;

        /// <summary>Gọi một lần trước khi mở lần đầu.</summary>
        public void Setup(MenuContext context)
        {
            Context = context ?? throw new ArgumentNullException(nameof(context));
            OnSetup();
        }

        protected virtual void OnSetup() { }
        protected virtual void Refresh() { }
        protected sealed override void OnOpened() => Refresh();
    }
}
