using ARLaserTag.Multiplayer;

namespace ARLaserTag.UI
{
    /// <summary>Tên chế độ, tên đội và luật chơi của phòng bằng chữ, dùng chung cho các màn hình phòng.</summary>
    internal static class RoomTexts
    {
        public static string ModeName(TextCatalog texts, RoomMode mode) => texts.Get(mode switch
        {
            RoomMode.Teams => "room_mode.teams.name",
            RoomMode.Survival => "room_mode.survival.name",
            _ => "room_mode.free_for_all.name"
        });

        public static string ModeDescription(TextCatalog texts, RoomMode mode) => texts.Get(mode switch
        {
            RoomMode.Teams => "room_mode.teams.desc",
            RoomMode.Survival => "room_mode.survival.desc",
            _ => "room_mode.free_for_all.desc"
        });

        public static string TeamName(TextCatalog texts, int team) => texts.Get(team == 0 ? "team.first" : "team.second");

        public static string TeamNameUpper(TextCatalog texts, int team) => TeamName(texts, team).ToUpperInvariant();

        /// <summary>Chữ cho giới hạn điểm hạ; 0 là không giới hạn.</summary>
        public static string KillLimit(TextCatalog texts, int limit) =>
            limit > 0 ? texts.Format("room.kill_limit", limit) : texts.Get("room.no_kill_limit");

        public static string Rules(TextCatalog texts, RoomRules rules) => rules.Mode == RoomMode.Survival
            ? texts.Format("lobby.rules_waves", ModeName(texts, rules.Mode), rules.Waves)
            : texts.Format("lobby.rules", ModeName(texts, rules.Mode), rules.DurationSeconds / 60,
                KillLimit(texts, rules.KillLimit));
    }
}
