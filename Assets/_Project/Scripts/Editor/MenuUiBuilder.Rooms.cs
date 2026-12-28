using System.Collections.Generic;
using ARLaserTag.Bootstrap;
using ARLaserTag.Multiplayer;
using ARLaserTag.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static ARLaserTag.Editor.UiKit;

namespace ARLaserTag.Editor
{
    /// <summary>Các màn hình nhiều người chơi: tìm phòng, tạo phòng, phòng chờ, menu trong trận, kết quả.</summary>
    internal static partial class MenuUiBuilder
    {
        /// <summary>Dựng các màn hình của phòng vào menu có sẵn và nối vào <paramref name="flow"/>.</summary>
        internal static void BuildRooms(MenuFlow menu, RoomFlow flow, NetSession session, MultiplayerSettings settings)
        {
            Transform area = menu.transform.Find("Screens");
            AvatarSet avatars = GetOrCreateAvatars();
            Wire(flow,
                ("_session", session),
                ("_join", BuildJoinRoom(area)),
                ("_create", BuildCreateRoom(area, settings)),
                ("_lobby", BuildLobby(area, avatars, settings)),
                ("_matchMenu", BuildMatchMenu(area)),
                ("_result", BuildRoomResult(area, avatars, settings)));
            // Hộp hỏi và cài đặt phải nằm trên các màn hình vừa thêm.
            area.Find("Settings").SetAsLastSibling();
            area.Find("Dialog").SetAsLastSibling();
        }

        private static JoinRoomScreen BuildJoinRoom(Transform area)
        {
            RectTransform root = BuildScreen("JoinRoom", area);
            Button back = BuildHeader(root, "join.title");

            RectTransform list = BuildColumn("List", root, 0f, 0.58f);
            TextMeshProUGUI listTitle = BuildLabel("join.list", list, 32f, AccentColor);
            listTitle.alignment = TextAlignmentOptions.Left;
            Place(listTitle.rectTransform, TopLeft, new Vector2(32f, -16f), new Vector2(900f, 52f));
            RectTransform grid = BuildRect("Rows", list);
            Inset(grid, 24f, 24f, 24f, 80f);
            var rows = new List<Object>();
            for (int i = 0; i < 4; i++)
            {
                Button cell = BuildCell($"Room{i}", grid);
                PlaceInGrid((RectTransform)cell.transform, i, 1, 4, k_Gap);
                BuildOutline(cell.transform, new Color(0f, 0.9f, 1f, 0.55f));
                TextMeshProUGUI roomName = BuildText("NameText", cell.transform, 42f, Color.white);
                roomName.fontStyle = FontStyles.Bold;
                roomName.alignment = TextAlignmentOptions.BottomLeft;
                FitOneLine(roomName, 28f);
                Fill(roomName.rectTransform, new Vector2(0f, 0.46f), Vector2.one, 36f, 0f, 36f, 14f);
                TextMeshProUGUI status = BuildText("StatusText", cell.transform, 30f, MutedTextColor);
                status.alignment = TextAlignmentOptions.TopLeft;
                Fill(status.rectTransform, Vector2.zero, new Vector2(1f, 0.44f), 36f, 8f, 36f);
                var row = cell.gameObject.AddComponent<RoomRow>();
                Wire(row, ("_button", cell), ("_nameText", roomName), ("_statusText", status));
                rows.Add(row);
            }
            TextMeshProUGUI empty = BuildText("ListText", list, 36f, MutedTextColor);
            Inset(empty.rectTransform, 80f, 80f, 80f, 100f);

            RectTransform side = BuildColumn("Side", root, 0.58f, 1f);
            TextMeshProUGUI codeTitle = BuildLabel("join.code", side, 32f, AccentColor);
            codeTitle.alignment = TextAlignmentOptions.Left;
            Place(codeTitle.rectTransform, TopLeft, new Vector2(32f, -16f), new Vector2(600f, 52f));
            TMP_InputField input = BuildNameInput(side);
            input.name = "CodeInput";
            input.contentType = TMP_InputField.ContentType.Standard;
            Fill((RectTransform)input.transform, new Vector2(0f, 1f), Vector2.one, 28f, -80f - MinTouch, 28f, 80f);
            TextMeshProUGUI codeText = BuildText("CodeText", side, 28f, MutedTextColor);
            Fill(codeText.rectTransform, new Vector2(0f, 1f), Vector2.one, 28f, -306f, 28f, 224f);
            Button join = BuildMenuButton("join.join", side, "right", AccentColor, ButtonTextColor, "JoinButton");
            Fill((RectTransform)join.transform, new Vector2(0f, 1f), Vector2.one, 28f, -450f, 28f, 314f);

            Button create = BuildMenuButton("join.create", side, null, FireColor, ButtonTextColor, "CreateButton");
            Fill((RectTransform)create.transform, Vector2.zero, new Vector2(1f, 0f), 28f, 28f, 28f, -178f);
            var createLabel = create.GetComponentInChildren<TextMeshProUGUI>();
            createLabel.font = TitleFont;
            createLabel.fontSize = 60f;
            TextMeshProUGUI note = BuildLabel("join.note", side, 28f, MutedTextColor);
            Fill(note.rectTransform, Vector2.zero, new Vector2(1f, 0f), 28f, 188f, 28f, -296f);

            (Image busy, Button cancel) = BuildBusy(root);
            return Finish<JoinRoomScreen>(root,
                ("_backButton", back), ("_rows", rows), ("_listText", empty), ("_codeInput", input), ("_codeText", codeText),
                ("_codeHintColor", MutedTextColor), ("_codeErrorColor", FireColor),
                ("_joinButton", join), ("_createButton", create), ("_busy", busy.gameObject), ("_cancelButton", cancel),
                ("_keyboard", AddKeyboardLift(input, side)));
        }

        private static (Image, Button) BuildBusy(Transform root)
        {
            Image busy = BuildImage("Busy", root, null, new Color(0f, 0.01f, 0.05f, 0.82f));
            busy.preserveAspect = false;
            busy.raycastTarget = true;
            Inset(busy.rectTransform, -600f, -600f, -600f, -600f);
            RectTransform panel = BuildPanel("Panel", busy.transform, new Color(0.04f, 0.07f, 0.17f)).rectTransform;
            Place(panel, Center, Vector2.zero, new Vector2(900f, 380f));
            BuildOutline(panel, AccentColor);
            Place(BuildLabel("join.connecting", panel, 44f, Color.white).rectTransform, TopCenter, new Vector2(0f, -50f),
                new Vector2(820f, 100f));
            Button cancel = BuildMenuButton("common.cancel", panel, null, CellColor, Color.white, "CancelButton");
            Place((RectTransform)cancel.transform, BottomCenter, new Vector2(0f, 40f), new Vector2(420f, 140f));
            busy.gameObject.SetActive(false);
            return (busy, cancel);
        }

        private static CreateRoomScreen BuildCreateRoom(Transform area, MultiplayerSettings settings)
        {
            RectTransform root = BuildScreen("CreateRoom", area);
            Button back = BuildHeader(root, "create.title");
            RectTransform column = BuildColumn("Rules", root, 0f, 1f);

            ChoiceRow modes = Choices(column, "create.mode", "Modes", System.Enum.GetValues(typeof(RoomMode)).Length, 12f, 0f, 1f);
            TextMeshProUGUI modeText = BuildText("ModeText", column, 32f, Color.white);
            modeText.alignment = TextAlignmentOptions.TopLeft;
            Fill(modeText.rectTransform, new Vector2(0f, 1f), Vector2.one, 40f, -254f, 40f, 208f);
            FitOneLine(modeText, 24f);
            RectTransform versusRules = RuleGroup("VersusRules"), survivalRules = RuleGroup("SurvivalRules");
            ChoiceRow durations = Choices(versusRules, "create.duration", "Durations", settings.DurationsSeconds.Count, 268f, 0f, 0.46f);
            ChoiceRow limits = Choices(versusRules, "create.kill_limit", "KillLimits", settings.KillLimits.Count, 268f, 0.46f, 1f);
            ChoiceRow waves = Choices(
                survivalRules, "create.waves", "Waves", settings.Survival.WaveOptions.Count, 268f, 0f, 1f);
            survivalRules.gameObject.SetActive(false);

            TextMeshProUGUI note = BuildLabel("create.note", column, 32f, MutedTextColor);
            note.alignment = TextAlignmentOptions.Left;
            Fill(note.rectTransform, Vector2.zero, new Vector2(1f, 0f), 40f, 32f, 740f, -230f);
            Button create = BuildMenuButton("create.open", column, null, FireColor, ButtonTextColor, "CreateButton");
            Place((RectTransform)create.transform, BottomRight, new Vector2(-32f, 32f), new Vector2(660f, 180f));
            var label = create.GetComponentInChildren<TextMeshProUGUI>();
            label.font = TitleFont;
            label.fontSize = 64f;

            return Finish<CreateRoomScreen>(root,
                ("_backButton", back), ("_settings", settings), ("_modes", modes), ("_modeText", modeText),
                ("_versusRules", versusRules.gameObject), ("_durations", durations), ("_killLimits", limits),
                ("_survivalRules", survivalRules.gameObject), ("_waves", waves),
                ("_createButton", create));

            RectTransform RuleGroup(string name)
            {
                RectTransform group = BuildRect(name, column);
                SetFullStretch(group);
                return group;
            }

            ChoiceRow Choices(Transform parent, string key, string name, int count, float top, float from, float to)
            {
                TextMeshProUGUI title = BuildLabel(key, parent, 34f, AccentColor);
                title.alignment = TextAlignmentOptions.Left;
                float left = from > 0f ? k_Gap / 2f : 32f, right = to < 1f ? k_Gap / 2f : 32f;
                Fill(title.rectTransform, new Vector2(from, 1f), new Vector2(to, 1f), left + 8f, -top - 50f, right, top);
                RectTransform row = BuildRect(name, parent);
                Fill(row, new Vector2(from, 1f), new Vector2(to, 1f), left, -top - 54f - MinTouch, right, top + 54f);
                return BuildChoices(row, count, count, 40f);
            }
        }

        /// <summary>Lấp đầy một vùng bằng các nút chỉ chọn được một.</summary>
        private static ChoiceRow BuildChoices(RectTransform area, int count, int columns, float textSize)
        {
            var buttons = new List<Object>();
            var labels = new List<Object>();
            var marks = new List<Object>();
            for (int i = 0; i < count; i++)
            {
                Button button = BuildButton(area, "", CellColor, Color.white, $"Choice{i}").GetComponent<Button>();
                PlaceInGrid((RectTransform)button.transform, i, columns, count / columns, k_Gap);
                var text = button.GetComponentInChildren<TextMeshProUGUI>();
                text.fontSize = textSize;
                FitOneLine(text, 26f);
                Inset(text.rectTransform, 16f, 8f, 16f, 8f);
                buttons.Add(button);
                labels.Add(text);
                marks.Add(BuildOutline(button.transform, FireColor).gameObject);
            }
            var choices = area.gameObject.AddComponent<ChoiceRow>();
            Wire(choices, ("_buttons", buttons), ("_labels", labels), ("_marks", marks));
            return choices;
        }

        private static LobbyScreen BuildLobby(Transform area, AvatarSet avatars, MultiplayerSettings settings)
        {
            RectTransform root = BuildScreen("Lobby", area);
            Button back = BuildHeader(root, "lobby.title");
            TextMeshProUGUI codeTitle = BuildLabel("lobby.code", root, 30f, MutedTextColor);
            codeTitle.alignment = TextAlignmentOptions.Right;
            Place(codeTitle.rectTransform, TopRight, new Vector2(-k_Margin - 416f, -k_Margin), new Vector2(300f, MinTouch));
            TextMeshProUGUI code = BuildText("CodeText", root, 72f, FireColor);
            code.font = TitleFont;
            code.alignment = TextAlignmentOptions.Right;
            FitOneLine(code, 40f);
            Place(code.rectTransform, TopRight, new Vector2(-k_Margin - 8f, -k_Margin), new Vector2(396f, MinTouch));

            RectTransform people = BuildColumn("People", root, 0f, 0.58f);
            RectTransform grid = BuildRect("Rows", people);
            Inset(grid, 24f, 24f, 24f, 24f);
            var rows = new List<Object>();
            for (int i = 0; i < settings.MaxPlayers; i++)
            {
                Image cell = BuildPanel($"Player{i}", grid, CellColor);
                PlaceInGrid(cell.rectTransform, i, 1, settings.MaxPlayers, k_Gap);
                rows.Add(BuildLobbyRow(cell, avatars));
            }

            RectTransform side = BuildColumn("Side", root, 0.58f, 1f);
            TextMeshProUGUI rules = BuildText("RulesText", side, 32f, AccentColor);
            FitOneLine(rules, 22f);
            Fill(rules.rectTransform, new Vector2(0f, 1f), Vector2.one, 24f, -58f, 24f, 14f);
            RectTransform slots = BuildRect("Weapons", side);
            Fill(slots, new Vector2(0f, 1f), Vector2.one, 24f, -256f, 24f, 66f);
            WeaponCell primary = BuildWeaponCell("PrimarySlot", slots, FireColor, iconTop: k_SlotIconTop);
            PlaceInGrid((RectTransform)primary.transform, 0, 2, 1, k_Gap);
            WeaponCell secondary = BuildWeaponCell("SecondarySlot", slots, FireColor, iconTop: k_SlotIconTop);
            PlaceInGrid((RectTransform)secondary.transform, 1, 2, 1, k_Gap);

            // Nút đổi đội tự ẩn khi không chia đội, nút căn chỉnh giãn ra lấp chỗ trống.
            RectTransform steps = BuildRect("Steps", side);
            Fill(steps, new Vector2(0f, 1f), Vector2.one, 24f, -272f - MinTouch, 24f, 272f);
            var stepsLayout = steps.gameObject.AddComponent<HorizontalLayoutGroup>();
            stepsLayout.spacing = k_Gap;
            stepsLayout.childControlWidth = stepsLayout.childControlHeight = true;
            stepsLayout.childForceExpandWidth = false;
            Button calibrate = Step(BuildMenuButton("lobby.calibrate", steps, "target", SecondaryColor, ButtonTextColor, "CalibrateButton"), 2f);
            Button team = Step(BuildMenuButton("lobby.switch_team", steps, null, CellColor, Color.white, "TeamButton"), 1f);
            FitOneLine(calibrate.GetComponentInChildren<TextMeshProUGUI>(), 26f);
            TextMeshProUGUI hint = BuildText("HintText", side, 32f, Color.white);
            Fill(hint.rectTransform, Vector2.zero, new Vector2(1f, 0f), 28f, 184f, 28f, -338f);
            Button ready = MainButton("lobby.get_ready", "ReadyButton", AccentColor);
            Button start = MainButton("lobby.start", "StartButton", FireColor);

            return Finish<LobbyScreen>(root,
                ("_backButton", back), ("_settings", settings), ("_teamButton", team), ("_codeText", code), ("_rulesText", rules), ("_rows", rows),
                ("_primarySlot", primary), ("_secondarySlot", secondary), ("_calibrateButton", calibrate),
                ("_calibrateText", calibrate.GetComponentInChildren<TextMeshProUGUI>()), ("_readyButton", ready),
                ("_readyText", ready.GetComponentInChildren<TextMeshProUGUI>()), ("_startButton", start), ("_hintText", hint));

            static Button Step(Button button, float share)
            {
                var layout = button.gameObject.AddComponent<LayoutElement>();
                layout.minWidth = layout.preferredWidth = 0f;
                layout.flexibleWidth = share;
                return button;
            }

            Button MainButton(string key, string name, Color color)
            {
                Button button = BuildMenuButton(key, side, null, color, ButtonTextColor, name);
                Fill((RectTransform)button.transform, Vector2.zero, new Vector2(1f, 0f), 24f, 24f, 24f, -174f);
                var label = button.GetComponentInChildren<TextMeshProUGUI>();
                label.font = TitleFont;
                label.fontSize = 60f;
                return button;
            }
        }

        private static LobbyRow BuildLobbyRow(Image cell, AvatarSet avatars)
        {
            TextMeshProUGUI empty = BuildLabel("lobby.empty", cell.transform, 34f, new Color(0.72f, 0.8f, 0.9f, 0.55f));
            Inset(empty.rectTransform, 24f, 8f, 24f, 8f);
            RectTransform content = BuildRect("Content", cell.transform);
            Image avatar = BuildImage("Avatar", content, avatars.Get(0), Color.white);
            Place(avatar.rectTransform, new Vector2(0f, 0.5f), new Vector2(24f, 0f), new Vector2(132f, 132f));
            TextMeshProUGUI playerName = BuildText("NameText", content, 42f, Color.white);
            playerName.fontStyle = FontStyles.Bold;
            playerName.alignment = TextAlignmentOptions.BottomLeft;
            FitOneLine(playerName, 22f);
            Fill(playerName.rectTransform, new Vector2(0f, 0.48f), Vector2.one, 180f, 0f, 300f, 12f);
            TextMeshProUGUI status = BuildText("StatusText", content, 30f, FireColor);
            status.alignment = TextAlignmentOptions.TopLeft;
            FitOneLine(status, 22f);
            // Chơi đội thì có ba phần: đội, chủ phòng, đã căn chỉnh chưa.
            status.textWrappingMode = TextWrappingModes.Normal;
            Fill(status.rectTransform, Vector2.zero, new Vector2(1f, 0.46f), 180f, 10f, 300f);
            Image primary = Weapon("PrimaryIcon", -158f), secondary = Weapon("SecondaryIcon", -24f);
            Image mark = BuildOutline(content, AccentColor);
            Image stripe = BuildTeamStripe(content);

            var row = cell.gameObject.AddComponent<LobbyRow>();
            Wire(row, ("_content", content.gameObject), ("_empty", empty.gameObject), ("_avatars", avatars), ("_avatar", avatar),
                ("_nameText", playerName), ("_statusText", status), ("_waitingColor", FireColor), ("_readyColor", AccentColor),
                ("_primary", primary), ("_secondary", secondary), ("_mark", mark.gameObject), ("_teamStripe", stripe));
            return row;

            Image Weapon(string name, float x)
            {
                Image icon = BuildImage(name, content, WeaponIcon("LaserPistol"), Color.white);
                Place(icon.rectTransform, new Vector2(1f, 0.5f), new Vector2(x, 0f), new Vector2(126f, 84f));
                return icon;
            }
        }

        private static Image BuildTeamStripe(Transform row)
        {
            Image stripe = BuildImage("TeamStripe", row, null, AccentColor);
            stripe.preserveAspect = false;
            Fill(stripe.rectTransform, Vector2.zero, new Vector2(0f, 1f), 4f, 10f, -14f, 10f);
            return stripe;
        }

        private static MatchMenuScreen BuildMatchMenu(Transform area)
        {
            (RectTransform root, RectTransform panel) = BuildOverlay("MatchMenu", area, new Vector2(900f, 780f));
            Place(BuildTitle("match_menu.title", panel, 64f, Color.white).rectTransform, TopCenter, new Vector2(0f, -28f),
                new Vector2(840f, 90f));
            Place(BuildLabel("match_menu.note", panel, 32f, FireColor).rectTransform, TopCenter, new Vector2(0f, -122f),
                new Vector2(820f, 50f));
            RectTransform grid = BuildRect("Buttons", panel);
            Inset(grid, 40f, 40f, 40f, 200f);
            Button resume = Cell("match_menu.resume", "right", FireColor, ButtonTextColor, "ResumeButton", 0);
            Button settings = Cell("match_menu.settings", "gear", CellColor, Color.white, "SettingsButton", 1);
            Button leave = Cell("match_menu.leave", "home", CellColor, Color.white, "LeaveButton", 2);
            return Finish<MatchMenuScreen>(root,
                ("_overlay", true), ("_resumeButton", resume), ("_settingsButton", settings), ("_leaveButton", leave));

            Button Cell(string key, string icon, Color background, Color text, string name, int index)
            {
                Button button = BuildMenuButton(key, grid, icon, background, text, name);
                PlaceInGrid((RectTransform)button.transform, index, 1, 3, k_Gap);
                return button;
            }
        }

        private static readonly float[] s_RankColumns = { 0f, 0.12f, 0.64f, 0.82f, 1f };

        private static RoomResultScreen BuildRoomResult(Transform area, AvatarSet avatars, MultiplayerSettings settings)
        {
            (RectTransform root, RectTransform panel) = BuildOverlay("RoomResult", area, new Vector2(1400f, 940f));
            TextMeshProUGUI headline = BuildText("HeadlineText", panel, 72f, FireColor);
            headline.font = TitleFont;
            FitOneLine(headline, 36f);
            Place(headline.rectTransform, TopCenter, new Vector2(0f, -16f), new Vector2(1300f, 96f));

            RectTransform table = BuildRect("Table", panel);
            Fill(table, Vector2.zero, Vector2.one, 40f, 308f, 40f, 116f);
            XpStrip xp = BuildXpStrip(panel);
            Fill((RectTransform)xp.transform, Vector2.zero, new Vector2(1f, 0f), 40f, 204f, 40f, -298f);
            int lines = settings.MaxPlayers + 1;
            RectTransform header = BuildRect("Header", table);
            PlaceInGrid(header, 0, 1, lines, 8f);
            string[] keys = { "room_result.rank", "room_result.name", "room_result.kills", "room_result.deaths" };
            for (int c = 0; c < keys.Length; c++) PlaceColumn(BuildLabel(keys[c], header, 30f, AccentColor), c);

            var rows = new List<Object>();
            for (int i = 1; i < lines; i++)
            {
                Image line = BuildImage($"Row{i}", table, null, i % 2 == 0 ? RowColor : RowAltColor);
                line.preserveAspect = false;
                PlaceInGrid(line.rectTransform, i, 1, lines, 8f);
                TMP_Text rank = Column(0, FireColor), playerName = Column(1, Color.white), kills = Column(2, Color.white),
                    deaths = Column(3, MutedTextColor);
                playerName.alignment = TextAlignmentOptions.Left;
                playerName.fontSize = 40f;
                FitOneLine(playerName, 22f);
                Vector2 from = playerName.rectTransform.anchorMin, to = playerName.rectTransform.anchorMax;
                Fill(playerName.rectTransform, from, to, 120f, 0f, 16f);
                Image avatar = BuildImage("Avatar", line.transform, avatars.Get(0), Color.white);
                Place(avatar.rectTransform, new Vector2(s_RankColumns[1], 0.5f), new Vector2(12f, 0f), new Vector2(88f, 88f));
                avatar.rectTransform.pivot = new Vector2(0f, 0.5f);
                Image mark = BuildOutline(line.transform, AccentColor);
                Image stripe = BuildTeamStripe(line.transform);
                var row = line.gameObject.AddComponent<RankRow>();
                Wire(row, ("_rankText", rank), ("_avatars", avatars), ("_avatar", avatar), ("_nameText", playerName),
                    ("_killsText", kills), ("_deathsText", deaths), ("_mark", mark.gameObject), ("_teamStripe", stripe));
                rows.Add(row);

                TMP_Text Column(int column, Color color)
                {
                    TextMeshProUGUI text = BuildText($"Column{column}", line.transform, 42f, color);
                    text.fontStyle = FontStyles.Bold;
                    PlaceColumn(text, column);
                    return text;
                }
            }

            RectTransform buttons = BuildRect("Buttons", panel);
            Fill(buttons, Vector2.zero, new Vector2(1f, 0f), 40f, 40f, 40f, -190f);
            Button lobby = BuildMenuButton("room_result.lobby", buttons, "return", FireColor, ButtonTextColor, "LobbyButton");
            PlaceInGrid((RectTransform)lobby.transform, 0, 2, 1, k_Gap);
            TextMeshProUGUI wait = BuildLabel("room_result.wait", buttons, 34f, MutedTextColor);
            PlaceInGrid(wait.rectTransform, 0, 2, 1, k_Gap);
            Button leave = BuildMenuButton("room_result.leave", buttons, "home", CellColor, Color.white, "LeaveButton");
            PlaceInGrid((RectTransform)leave.transform, 1, 2, 1, k_Gap);

            return Finish<RoomResultScreen>(root,
                ("_overlay", true), ("_settings", settings), ("_headlineText", headline), ("_headlineColor", FireColor), ("_rows", rows), ("_xp", xp), ("_lobbyButton", lobby),
                ("_waitText", wait.gameObject), ("_leaveButton", leave));

            static void PlaceColumn(TMP_Text text, int column) =>
                Fill(text.rectTransform, new Vector2(s_RankColumns[column], 0f), new Vector2(s_RankColumns[column + 1], 1f));
        }
    }
}
