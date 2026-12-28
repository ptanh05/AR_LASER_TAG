#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ARLaserTag.Bootstrap;
using ARLaserTag.Gameplay;
using ARLaserTag.Player;
using ARLaserTag.UI;
using ARLaserTag.Weapons;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static ARLaserTag.Editor.UiKit;

namespace ARLaserTag.Editor
{
    /// <summary>
    /// Dựng các màn hình menu. Bố cục tính theo Canvas nhỏ nhất khoảng 1660 × 940 đơn vị
    /// (điện thoại dài thì hẹp chiều cao, máy tính bảng thì hẹp chiều ngang).
    /// </summary>
    internal static partial class MenuUiBuilder
    {
        private const string k_AvatarSetPath = "Assets/_Project/ScriptableObjects/AvatarSet.asset";
        private const string k_LicensePath   = "Assets/_Project/Localization/licenses.txt";
        private const string k_PrivacyPath   = "Assets/_Project/Localization/privacy.txt";
        private const string k_AudioDir      = "Assets/_Project/Audio";

        private const float k_Margin = 24f;
        private const float k_Gap    = 20f;

        /// <summary>Phần đầu màn hình gồm nút quay lại và tiêu đề.</summary>
        private const float k_HeaderHeight = k_Margin + MinTouch + k_Margin;

        internal static MenuFlow Build(Transform canvas, MatchSettings matches)
        {
            WeaponSettings weapons = WeaponAssetBuilder.GetOrCreateSettings();
            foreach (WeaponDefinition weapon in weapons.Weapons) Wire(weapon, ("_icon", WeaponIcon(weapon.name)));
            AvatarSet avatars = GetOrCreateAvatars();

            Transform root = BuildRect("Menu", canvas);
            UiScreen background = BuildBackground(root);

            RectTransform area = BuildRect("Screens", root);
            area.gameObject.AddComponent<SafeAreaFitter>();

            var flow = root.gameObject.AddComponent<MenuFlow>();
            Wire(flow,
                ("_background", background),
                ("_splash", BuildSplash(area)),
                ("_welcome", BuildWelcome(area, avatars)),
                ("_home", BuildHome(area, avatars)),
                ("_profile", BuildProfile(area, avatars)),
                ("_modeSelect", BuildModeSelect(area, matches)),
                ("_loadout", BuildLoadout(area, weapons)),
                ("_armory", BuildArmory(area, weapons)),
                ("_leaderboard", BuildLeaderboard(area, avatars, matches)),
                ("_safety", BuildSafety(area)),
                ("_pause", BuildPause(area)),
                ("_result", BuildResult(area)),
                ("_settings", BuildSettings(area)),
                ("_licenses", BuildLicenses(area)),
                ("_privacy", BuildPrivacy(area)),
                ("_dialog", BuildDialog(area)));
            return flow;
        }

        // ---------------------------------------------------------------------
        // Khung màn hình
        // ---------------------------------------------------------------------

        private static UiScreen BuildBackground(Transform root)
        {
            Image image = BuildImage("Background", root, UiSprite("UI_Background"), Color.white);
            image.raycastTarget = true;
            // Phủ kín mọi tỉ lệ màn hình mà không méo hình; phần thừa nằm ngoài màn hình.
            var fitter = image.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode  = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = image.sprite.rect.width / image.sprite.rect.height;
            var screen = image.gameObject.AddComponent<UiScreen>();
            Hide(screen);
            return screen;
        }

        private static RectTransform BuildScreen(string name, Transform area) => BuildRect(name, area);

        /// <summary>Hộp thoại ở giữa, nền tối phủ kín cả phần ngoài vùng an toàn.</summary>
        private static (RectTransform root, RectTransform panel) BuildOverlay(string name, Transform area, Vector2 size)
        {
            RectTransform root = BuildRect(name, area);
            Image dim = BuildImage("Dim", root, null, new Color(0f, 0.01f, 0.05f, 0.72f));
            dim.preserveAspect = false;
            dim.raycastTarget  = true;
            Inset(dim.rectTransform, -600f, -600f, -600f, -600f);

            RectTransform panel = BuildPanel("Panel", root, new Color(0.04f, 0.07f, 0.17f)).rectTransform;
            Place(panel, Center, Vector2.zero, size);
            BuildOutline(panel, AccentColor);
            return (root, panel);
        }

        private static T Finish<T>(RectTransform root, params (string, object)[] fields) where T : UiScreen
        {
            var screen = root.gameObject.AddComponent<T>();
            Wire(screen, fields);
            Hide(screen);
            return screen;
        }

        private static void Hide(UiScreen screen)
        {
            var group = screen.GetComponent<CanvasGroup>();
            group.alpha          = 0f;
            group.blocksRaycasts = false;
            screen.gameObject.SetActive(false);
        }

        private static Button BuildHeader(Transform root, string titleKey)
        {
            Button back = BuildIconButton(root, "left", CellColor, Color.white, "BackButton");
            Place((RectTransform)back.transform, TopLeft, new Vector2(k_Margin, -k_Margin), new Vector2(MinTouch, MinTouch));
            TextMeshProUGUI title = BuildTitle(titleKey, root, 60f, Color.white);
            title.alignment = TextAlignmentOptions.Left;
            Place(title.rectTransform, TopLeft, new Vector2(k_Margin * 2f + MinTouch, -k_Margin), new Vector2(620f, MinTouch));
            return back;
        }

        private static Image BuildOutline(Transform parent, Color color) =>
            BuildImage("Outline", parent, UiSprite("UI_Outline"), color);

        /// <summary>Ô tối bấm được, nội dung do bên gọi thêm vào.</summary>
        private static Button BuildCell(string name, Transform parent)
        {
            GameObject go = BuildButton(parent, "", CellColor, Color.white, name);
            Object.DestroyImmediate(go.GetComponentInChildren<TextMeshProUGUI>().gameObject);
            go.GetComponent<Image>().sprite = UiSprite("UI_Panel");
            return go.GetComponent<Button>();
        }

        // ---------------------------------------------------------------------
        // Khởi động, trang chủ, hồ sơ
        // ---------------------------------------------------------------------

        private static SplashScreen BuildSplash(Transform area)
        {
            RectTransform root = BuildScreen("Splash", area);
            Image touch = BuildImage("SkipButton", root, null, Color.clear);
            touch.raycastTarget  = true;
            touch.preserveAspect = false;
            Inset(touch.rectTransform, -600f, -600f, -600f, -600f);
            var skip = touch.gameObject.AddComponent<Button>();
            skip.transition = Selectable.Transition.None;

            Place(BuildImage("Glow", root, UiSprite("UI_Glow"), new Color(0f, 0.9f, 1f, 0.35f)).rectTransform,
                Center, new Vector2(0f, 60f), new Vector2(1500f, 700f));
            Place(BuildTitle("app.title", root, 190f, Color.white).rectTransform, Center, new Vector2(0f, 80f), new Vector2(1600f, 230f));
            Place(BuildLabel("app.subtitle", root, 44f, AccentColor).rectTransform, Center, new Vector2(0f, -70f), new Vector2(1400f, 70f));
            Place(BuildLabel("splash.hint", root, 32f, MutedTextColor).rectTransform, BottomCenter, new Vector2(0f, 60f), new Vector2(900f, 60f));
            return Finish<SplashScreen>(root, ("_skipButton", skip));
        }

        private static WelcomeScreen BuildWelcome(Transform area, AvatarSet avatars)
        {
            const float top = 220f, bottom = k_Margin + 150f + k_Gap;
            RectTransform root = BuildScreen("Welcome", area);
            Place(BuildTitle("welcome.title", root, 84f, Color.white).rectTransform, TopCenter, new Vector2(0f, -36f), new Vector2(1600f, 100f));
            Place(BuildLabel("welcome.subtitle", root, 36f, AccentColor).rectTransform, TopCenter, new Vector2(0f, -144f), new Vector2(1600f, 56f));

            RectTransform left = BuildPanel("Identity", root, PanelColor).rectTransform;
            Fill(left, Vector2.zero, new Vector2(0.42f, 1f), k_Margin, bottom, k_Gap / 2f, top);
            Image avatar = BuildImage("Avatar", left, avatars.Get(0), Color.white);
            Place(avatar.rectTransform, TopCenter, new Vector2(0f, -24f), new Vector2(190f, 190f));
            BuildOutline(avatar.transform, AccentColor);
            TextMeshProUGUI nameLabel = BuildLabel("welcome.name", left, 32f, MutedTextColor);
            nameLabel.alignment = TextAlignmentOptions.Left;
            Fill(nameLabel.rectTransform, new Vector2(0f, 1f), Vector2.one, 32f, -278f, 32f, 232f);
            TMP_InputField input = BuildNameInput(left, "welcome.name_empty");
            Fill((RectTransform)input.transform, new Vector2(0f, 1f), Vector2.one, 32f, -286f - MinTouch, 32f, 286f);
            TextMeshProUGUI hint = BuildLabel("welcome.name_hint", left, 28f, MutedTextColor);
            hint.alignment = TextAlignmentOptions.TopLeft;
            Inset(hint.rectTransform, 32f, 20f, 32f, 286f + MinTouch + 18f);

            RectTransform right = BuildPanel("Avatars", root, PanelColor).rectTransform;
            Fill(right, new Vector2(0.42f, 0f), Vector2.one, k_Gap / 2f, bottom, k_Margin, top);
            TextMeshProUGUI avatarLabel = BuildLabel("profile.avatar", right, 32f, MutedTextColor);
            avatarLabel.alignment = TextAlignmentOptions.Left;
            Fill(avatarLabel.rectTransform, new Vector2(0f, 1f), Vector2.one, 28f, -66f, 28f, 20f);
            AvatarPicker picker = BuildAvatarPicker(right, avatars);
            Inset((RectTransform)picker.transform, 28f, 28f, 28f, 78f);

            Button start = BuildMenuButton("welcome.start", root, "right", FireColor, ButtonTextColor, "StartButton");
            Place((RectTransform)start.transform, BottomRight, new Vector2(-k_Margin, k_Margin), new Vector2(520f, 150f));
            return Finish<WelcomeScreen>(root,
                ("_avatars", avatars), ("_avatar", avatar), ("_picker", picker), ("_nameInput", input), ("_startButton", start),
                ("_keyboard", AddKeyboardLift(input, left)));
        }

        private static HomeScreen BuildHome(Transform area, AvatarSet avatars)
        {
            RectTransform root = BuildScreen("Home", area);

            Button profile = BuildCell("ProfileButton", root);
            Place((RectTransform)profile.transform, TopLeft, new Vector2(k_Margin, -k_Margin), new Vector2(760f, 196f));
            Image avatar = BuildImage("Avatar", profile.transform, avatars.Get(0), Color.white);
            Place(avatar.rectTransform, new Vector2(0f, 0.5f), new Vector2(20f, 0f), new Vector2(136f, 136f));
            Image frame = BuildOutline(avatar.transform, Color.white);
            TextMeshProUGUI playerName = BuildText("NameText", profile.transform, 42f, Color.white);
            playerName.alignment = TextAlignmentOptions.Left;
            playerName.fontStyle = FontStyles.Bold;
            FitOneLine(playerName, 22f);
            Fill(playerName.rectTransform, new Vector2(0f, 1f), Vector2.one, 180f, -68f, 20f, 12f);
            TextMeshProUGUI summary = BuildText("SummaryText", profile.transform, 28f, MutedTextColor);
            summary.alignment = TextAlignmentOptions.Left;
            Fill(summary.rectTransform, new Vector2(0f, 1f), Vector2.one, 180f, -106f, 20f, 68f);
            LevelBar level = BuildLevelBar(profile.transform, frame);
            Fill((RectTransform)level.transform, Vector2.zero, new Vector2(1f, 0f), 180f, 20f, 28f, -84f);

            Button settings = BuildIconButton(root, "gear", CellColor, Color.white, "SettingsButton");
            Place((RectTransform)settings.transform, TopRight, new Vector2(-k_Margin, -k_Margin), new Vector2(MinTouch, MinTouch));

            TextMeshProUGUI title = BuildTitle("app.title", root, 128f, Color.white);
            title.alignment = TextAlignmentOptions.Left;
            Place(title.rectTransform, new Vector2(0f, 0.5f), new Vector2(40f, 150f), new Vector2(1000f, 150f));
            TextMeshProUGUI subtitle = BuildLabel("app.subtitle", root, 36f, AccentColor);
            subtitle.alignment = TextAlignmentOptions.Left;
            Place(subtitle.rectTransform, new Vector2(0f, 0.5f), new Vector2(44f, 56f), new Vector2(900f, 60f));

            RectTransform missions = BuildPanel("Missions", root, PanelColor).rectTransform;
            Place(missions, BottomLeft, new Vector2(40f, 276f), new Vector2(860f, 206f));
            TextMeshProUGUI missionsLabel = BuildLabel("quest.title", missions, 28f, AccentColor);
            missionsLabel.alignment = TextAlignmentOptions.Left;
            Fill(missionsLabel.rectTransform, new Vector2(0f, 1f), Vector2.one, 28f, -48f, 28f, 10f);
            RectTransform missionRows = BuildRect("Rows", missions);
            Inset(missionRows, 28f, 12f, 28f, 50f);
            var quests = new List<Object>();
            for (int i = 0; i < ProgressionSettings.QuestsPerDay; i++) quests.Add(BuildQuestRow(missionRows, i));

            Button play = BuildButton(root, "", FireColor, ButtonTextColor, "PlayButton").GetComponent<Button>();
            Place((RectTransform)play.transform, BottomLeft, new Vector2(40f, 40f), new Vector2(860f, 220f));
            var playLabel = play.GetComponentInChildren<TextMeshProUGUI>();
            Localize(playLabel, "home.play");
            playLabel.font     = TitleFont;
            playLabel.fontSize = 88f;
            Fill(playLabel.rectTransform, new Vector2(0f, 0.36f), Vector2.one);
            TextMeshProUGUI playDetail = BuildText("PlayDetailText", play.transform, 28f, ButtonTextColor);
            FitOneLine(playDetail, 20f);
            Fill(playDetail.rectTransform, Vector2.zero, new Vector2(1f, 0.38f), 36f, 24f, 36f);

            Button versus = SideButton("home.versus", "star", "VersusButton", 3);
            Button practice = SideButton("home.practice", "target", "PracticeButton", 2);
            Button armory = SideButton("home.armory", "wrench", "ArmoryButton", 1);
            Button leaderboard = SideButton("home.leaderboard", "trophy", "LeaderboardButton", 0);

            return Finish<HomeScreen>(root,
                ("_avatar", avatar), ("_avatars", avatars), ("_nameText", playerName), ("_summaryText", summary),
                ("_playDetailText", playDetail), ("_level", level), ("_quests", quests), ("_playButton", play), ("_versusButton", versus), ("_practiceButton", practice),
                ("_armoryButton", armory), ("_leaderboardButton", leaderboard), ("_profileButton", profile),
                ("_settingsButton", settings));

            Button SideButton(string key, string icon, string name, int fromBottom)
            {
                Button button = BuildMenuButton(key, root, icon, CellColor, Color.white, name);
                BuildOutline(button.transform, new Color(0f, 0.9f, 1f, 0.55f));
                Place((RectTransform)button.transform, BottomRight,
                    new Vector2(-40f, 40f + fromBottom * (150f + k_Gap)), new Vector2(600f, 150f));
                return button;
            }
        }

        private static ProfileScreen BuildProfile(Transform area, AvatarSet avatars)
        {
            RectTransform root = BuildScreen("Profile", area);
            Button back = BuildHeader(root, "profile.title");
            RectTransform left = BuildColumn("Identity", root, 0f, 0.58f);
            RectTransform right = BuildColumn("Stats", root, 0.58f, 1f);

            Image avatar = BuildImage("Avatar", left, avatars.Get(0), Color.white);
            Place(avatar.rectTransform, TopLeft, new Vector2(28f, -28f), new Vector2(210f, 210f));
            Image frame = BuildOutline(avatar.transform, Color.white);
            TextMeshProUGUI nameLabel = BuildLabel("profile.name", left, 30f, MutedTextColor);
            nameLabel.alignment = TextAlignmentOptions.Left;
            Fill(nameLabel.rectTransform, new Vector2(0f, 1f), Vector2.one, 264f, -66f, 28f, 22f);
            TMP_InputField input = BuildNameInput(left);
            Fill((RectTransform)input.transform, new Vector2(0f, 1f), Vector2.one, 264f, -72f - MinTouch, 28f, 72f);
            TextMeshProUGUI hint = BuildLabel("profile.name_hint", left, 24f, MutedTextColor);
            hint.alignment = TextAlignmentOptions.Left;
            Fill(hint.rectTransform, new Vector2(0f, 1f), Vector2.one, 264f, -252f, 28f, 212f);

            LevelBar level = BuildLevelBar(left, frame);
            Fill((RectTransform)level.transform, new Vector2(0f, 1f), Vector2.one, 28f, -340f, 28f, 272f);

            TextMeshProUGUI avatarLabel = BuildLabel("profile.avatar", left, 30f, MutedTextColor);
            avatarLabel.alignment = TextAlignmentOptions.Left;
            Fill(avatarLabel.rectTransform, new Vector2(0f, 1f), Vector2.one, 28f, -400f, 28f, 356f);
            AvatarPicker picker = BuildAvatarPicker(left, avatars);
            Inset((RectTransform)picker.transform, 28f, 28f, 28f, 412f);

            TextMeshProUGUI statsLabel = BuildLabel("profile.stats", right, 36f, AccentColor);
            Fill(statsLabel.rectTransform, new Vector2(0f, 1f), Vector2.one, 28f, -84f, 28f, 20f);
            RectTransform stats = BuildRect("Rows", right);
            Inset(stats, 28f, 28f, 28f, 96f);
            TMP_Text matches = StatRow("profile.matches", 0), kills = StatRow("profile.kills", 1);
            TMP_Text accuracy = StatRow("profile.accuracy", 2), time = StatRow("profile.time", 3);
            TMP_Text versus = StatRow("profile.versus", 4), survival = StatRow("profile.survival", 5);
            TMP_Text soloSurvival = StatRow("profile.survival_solo", 6);

            return Finish<ProfileScreen>(root,
                ("_backButton", back), ("_avatars", avatars), ("_avatar", avatar), ("_nameInput", input), ("_level", level),
                ("_picker", picker), ("_matchesText", matches), ("_killsText", kills),
                ("_accuracyText", accuracy), ("_timeText", time), ("_versusText", versus), ("_survivalText", survival),
                ("_soloSurvivalText", soloSurvival), ("_keyboard", AddKeyboardLift(input, left)));

            TMP_Text StatRow(string key, int row)
            {
                Image panel = BuildPanel(key, stats, CellColor);
                PlaceInGrid(panel.rectTransform, row, 1, 7, 14f);
                TextMeshProUGUI label = BuildLabel(key, panel.transform, 32f, MutedTextColor);
                label.alignment = TextAlignmentOptions.Left;
                FitOneLine(label, 24f);
                Inset(label.rectTransform, 28f, 0f, 14f, 0f);
                label.rectTransform.anchorMax = new Vector2(0.5f, 1f);
                TextMeshProUGUI value = BuildText("Value", panel.transform, 48f, Color.white);
                value.font      = TitleFont;
                value.alignment = TextAlignmentOptions.Right;
                FitOneLine(value, 24f);
                Inset(value.rectTransform, 0f, 0f, 28f, 0f);
                value.rectTransform.anchorMin = new Vector2(0.5f, 0f);
                return value;
            }
        }

        private static AvatarPicker BuildAvatarPicker(Transform parent, AvatarSet avatars)
        {
            RectTransform grid = BuildRect("AvatarGrid", parent);
            var buttons = new List<Object>();
            var marks = new List<Object>();
            for (int i = 0; i < avatars.Count; i++)
            {
                Button cell = BuildCell($"Avatar{i}", grid);
                PlaceInGrid((RectTransform)cell.transform, i, 4, 2, k_Gap);
                Image image = BuildImage("Image", cell.transform, avatars.Get(i), Color.white);
                Inset(image.rectTransform, 12f, 12f, 12f, 12f);
                buttons.Add(cell);
                marks.Add(BuildOutline(cell.transform, FireColor).gameObject);
            }
            var picker = grid.gameObject.AddComponent<AvatarPicker>();
            Wire(picker, ("_avatars", avatars), ("_buttons", buttons), ("_marks", marks));
            return picker;
        }

        private static LevelBar BuildLevelBar(Transform parent, params Graphic[] tinted)
        {
            RectTransform root = BuildRect("Level", parent);
            TextMeshProUGUI level = BuildText("LevelText", root, 32f, Color.white);
            level.alignment = TextAlignmentOptions.Left;
            level.fontStyle = FontStyles.Bold;
            FitOneLine(level, 24f);
            Fill(level.rectTransform, Vector2.zero, new Vector2(0.62f, 1f), 0f, 18f);
            TextMeshProUGUI xp = BuildText("XpText", root, 28f, MutedTextColor);
            xp.alignment = TextAlignmentOptions.Right;
            FitOneLine(xp, 20f);
            Fill(xp.rectTransform, new Vector2(0.62f, 0f), Vector2.one, 0f, 18f);
            Image fill = BuildTrack(root, out RectTransform track);
            Fill(track, Vector2.zero, new Vector2(1f, 0f), 0f, 0f, 0f, -12f);

            var bar = root.gameObject.AddComponent<LevelBar>();
            Wire(bar, ("_levelText", level), ("_xpText", xp), ("_fill", fill.rectTransform),
                ("_tinted", tinted.Append(fill).ToList<Object>()), ("_plainColor", AccentColor));
            return bar;
        }

        private static QuestRow BuildQuestRow(Transform parent, int index)
        {
            RectTransform root = BuildRect($"Quest{index}", parent);
            PlaceInGrid(root, index, 1, ProgressionSettings.QuestsPerDay, 4f);
            TextMeshProUGUI questName = BuildText("NameText", root, 28f, Color.white);
            questName.alignment = TextAlignmentOptions.Left;
            FitOneLine(questName, 20f);
            Fill(questName.rectTransform, Vector2.zero, new Vector2(0.82f, 1f), 0f, 8f);
            TextMeshProUGUI amount = BuildText("AmountText", root, 28f, MutedTextColor);
            amount.alignment = TextAlignmentOptions.Right;
            FitOneLine(amount, 20f);
            Fill(amount.rectTransform, new Vector2(0.82f, 0f), Vector2.one, 0f, 8f);
            Image done = BuildImage("Done", root, Icon("checkmark"), FireColor);
            Place(done.rectTransform, new Vector2(1f, 0.5f), new Vector2(0f, 4f), new Vector2(36f, 36f));
            Image fill = BuildTrack(root, out RectTransform track);
            Fill(track, Vector2.zero, new Vector2(1f, 0f), 0f, 0f, 0f, -6f);

            var row = root.gameObject.AddComponent<QuestRow>();
            Wire(row, ("_nameText", questName), ("_amountText", amount), ("_fill", fill.rectTransform),
                ("_doneMark", done.gameObject));
            return row;
        }

        private static XpStrip BuildXpStrip(Transform parent)
        {
            Image panel = BuildPanel("Xp", parent, CellColor);
            TextMeshProUGUI gain = BuildText("GainText", panel.transform, 36f, AccentColor);
            gain.fontStyle = FontStyles.Bold;
            FitOneLine(gain, 24f);
            Fill(gain.rectTransform, Vector2.zero, new Vector2(0.3f, 1f), 20f, 0f, 8f);
            TextMeshProUGUI news = BuildText("NewsText", panel.transform, 30f, FireColor);
            news.alignment = TextAlignmentOptions.Left;
            FitOneLine(news, 20f);
            Fill(news.rectTransform, new Vector2(0.3f, 0.56f), Vector2.one, 8f, 0f, 24f, 4f);
            LevelBar level = BuildLevelBar(panel.transform);
            Fill((RectTransform)level.transform, new Vector2(0.3f, 0f), new Vector2(1f, 0.56f), 8f, 10f, 24f);

            var strip = panel.gameObject.AddComponent<XpStrip>();
            Wire(strip, ("_gainText", gain), ("_newsText", news), ("_level", level));
            return strip;
        }

        /// <summary>Thanh ngang; phần đã đầy được kéo dài bằng anchorMax.x.</summary>
        private static Image BuildTrack(Transform parent, out RectTransform track)
        {
            Image back = BuildImage("Track", parent, null, TrackColor);
            back.preserveAspect = false;
            track = back.rectTransform;
            Image fill = BuildImage("Fill", track, null, AccentColor);
            fill.preserveAspect = false;
            return fill;
        }

        /// <param name="emptyKey">Lời mời hiện khi ô trống; null thì không có.</param>
        private static TMP_InputField BuildNameInput(Transform parent, string emptyKey = null)
        {
            Image frame = BuildPanel("NameInput", parent, CellColor);
            frame.raycastTarget = true;
            BuildOutline(frame.transform, new Color(0f, 0.9f, 1f, 0.55f));
            RectTransform viewport = BuildRect("Viewport", frame.transform);
            Inset(viewport, 28f, 8f, 28f, 8f);
            viewport.gameObject.AddComponent<RectMask2D>();
            TextMeshProUGUI text = BuildText("Text", viewport, 48f, Color.white);
            text.alignment        = TextAlignmentOptions.Left;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            TextMeshProUGUI empty = null;
            if (emptyKey != null)
            {
                empty = BuildLabel(emptyKey, viewport, 40f, new Color(0.72f, 0.8f, 0.9f, 0.6f));
                empty.alignment = TextAlignmentOptions.Left;
            }

            // InputField tạo con trỏ ngay khi được bật, nên chỉ bật sau khi đã gán đủ tham chiếu.
            frame.gameObject.SetActive(false);
            var input = frame.gameObject.AddComponent<TMP_InputField>();
            input.textViewport   = viewport;
            input.textComponent  = text;
            input.placeholder    = empty;
            input.fontAsset      = BodyFont;
            input.pointSize      = 48f;
            input.targetGraphic  = frame;
            input.lineType       = TMP_InputField.LineType.SingleLine;
            input.customCaretColor = true;
            input.caretColor     = AccentColor;
            input.caretWidth     = 4;
            input.selectionColor = new Color(0f, 0.6f, 0.9f, 0.5f);
            input.navigation     = new Navigation { mode = Navigation.Mode.None };
            // Nút Back của Android tới ô nhập dưới dạng Escape; người chơi chỉ muốn đóng bàn phím, không muốn mất chữ.
            input.restoreOriginalTextOnEscape = false;
            // Không có dòng này thì trên Android ô nhập không vẽ con trỏ và phần chữ đang được chọn.
            input.shouldHideMobileInput = true;
            frame.gameObject.SetActive(true);
            return input;
        }

        /// <param name="panel">Khung chứa ô nhập, được đẩy lên khỏi bàn phím ảo trong lúc gõ.</param>
        private static KeyboardLift AddKeyboardLift(TMP_InputField input, RectTransform panel)
        {
            var lift = input.gameObject.AddComponent<KeyboardLift>();
            Wire(lift, ("_panel", panel.GetComponent<Image>()));
            return lift;
        }

        /// <summary>Khung tối bên dưới tiêu đề, chiếm một phần chiều ngang.</summary>
        private static RectTransform BuildColumn(string name, Transform root, float from, float to)
        {
            RectTransform column = BuildPanel(name, root, PanelColor).rectTransform;
            Fill(column, new Vector2(from, 0f), new Vector2(to, 1f),
                from > 0f ? k_Gap / 2f : k_Margin, k_Margin, to < 1f ? k_Gap / 2f : k_Margin, k_HeaderHeight);
            return column;
        }

        // ---------------------------------------------------------------------
        // Chọn chế độ, chọn súng, kho vũ khí
        // ---------------------------------------------------------------------

        private static ModeSelectScreen BuildModeSelect(Transform area, MatchSettings matches)
        {
            RectTransform root = BuildScreen("ModeSelect", area);
            Button back = BuildHeader(root, "mode.title");
            RectTransform row = BuildRect("Cards", root);
            Fill(row, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), k_Margin + 16f, -310f - 80f, k_Margin + 16f, -310f + 80f);

            var cards = new List<Object>();
            int count = matches.Modes.Count;
            for (int i = 0; i < count; i++)
            {
                MatchMode modeEntry = matches.Modes[i];
                bool timed = modeEntry.IsTimed;
                bool soloSurvival = modeEntry.IsSurvival;
                // Mỗi loại chế độ một màu và một hình để nhận ra ngay.
                Color color = timed ? AccentColor : soloSurvival ? FireColor : PurpleColor;
                string iconName = timed ? "star" : soloSurvival ? "trophy" : "target";
                Button cell = BuildCell($"Mode_{modeEntry.Id}", row);
                PlaceInGrid((RectTransform)cell.transform, i, count, 1, 24f);
                BuildOutline(cell.transform, color);
                Image icon = BuildImage("Icon", cell.transform, Icon(iconName), color);
                Place(icon.rectTransform, TopCenter, new Vector2(0f, -40f), new Vector2(130f, 130f));
                TextMeshProUGUI title = BuildText("NameText", cell.transform, 48f, Color.white);
                title.font = TitleFont;
                // Sinh Tồn một mình có tên dài hơn, cần tự co để vừa một dòng.
                FitOneLine(title, 26f);
                Fill(title.rectTransform, new Vector2(0f, 1f), Vector2.one, 16f, -270f, 16f, 190f);
                TextMeshProUGUI description = BuildText("DescriptionText", cell.transform, 30f, MutedTextColor);
                description.alignment = TextAlignmentOptions.Top;
                Inset(description.rectTransform, 28f, 110f, 28f, 290f);
                TextMeshProUGUI best = BuildText("BestText", cell.transform, 32f, color);
                Fill(best.rectTransform, Vector2.zero, new Vector2(1f, 0f), 16f, 32f, 16f, -92f);

                var card = cell.gameObject.AddComponent<ModeCard>();
                Wire(card, ("_button", cell), ("_nameText", title), ("_descriptionText", description), ("_bestText", best));
                cards.Add(card);
            }
            return Finish<ModeSelectScreen>(root, ("_backButton", back), ("_cards", cards));
        }

        private static LoadoutScreen BuildLoadout(Transform area, WeaponSettings weapons)
        {
            const float footer = 170f;
            RectTransform root = BuildScreen("Loadout", area);
            Button back = BuildHeader(root, "loadout.title");
            TextMeshProUGUI mode = BuildText("ModeText", root, 44f, FireColor);
            mode.font      = TitleFont;
            mode.alignment = TextAlignmentOptions.Right;
            Place(mode.rectTransform, TopRight, new Vector2(-k_Margin - 16f, -k_Margin), new Vector2(600f, MinTouch));

            RectTransform slots = BuildRect("Slots", root);
            Fill(slots, Vector2.zero, new Vector2(0.28f, 1f), k_Margin, footer + k_Margin, k_Gap, k_HeaderHeight);
            WeaponCell primary = BuildWeaponCell("PrimarySlot", slots, FireColor, iconTop: k_SlotIconTop);
            PlaceInGrid((RectTransform)primary.transform, 0, 1, 2, k_Gap);
            WeaponCell secondary = BuildWeaponCell("SecondarySlot", slots, FireColor, iconTop: k_SlotIconTop);
            PlaceInGrid((RectTransform)secondary.transform, 1, 1, 2, k_Gap);

            RectTransform grid = BuildRect("Weapons", root);
            Fill(grid, new Vector2(0.28f, 0f), Vector2.one, k_Gap, footer + k_Margin, k_Margin, k_HeaderHeight);
            List<Object> cells = BuildWeaponGrid(grid, weapons, 3);

            TextMeshProUGUI hint = BuildLabel("loadout.hint", root, 30f, MutedTextColor);
            hint.alignment = TextAlignmentOptions.Left;
            Fill(hint.rectTransform, Vector2.zero, new Vector2(1f, 0f), 40f, k_Margin, 600f, -footer);
            Button start = BuildButton(root, "", FireColor, ButtonTextColor, "StartButton").GetComponent<Button>();
            Place((RectTransform)start.transform, BottomRight, new Vector2(-k_Margin, k_Margin), new Vector2(540f, 150f));
            var label = start.GetComponentInChildren<TextMeshProUGUI>();
            Localize(label, "loadout.start");
            label.font     = TitleFont;
            label.fontSize = 60f;

            return Finish<LoadoutScreen>(root,
                ("_backButton", back), ("_modeText", mode), ("_primarySlot", primary), ("_secondarySlot", secondary),
                ("_cells", cells), ("_startButton", start));
        }

        private static List<Object> BuildWeaponGrid(Transform parent, WeaponSettings weapons, int columns)
        {
            var cells = new List<Object>();
            int count = weapons.Weapons.Count;
            for (int i = 0; i < count; i++)
            {
                WeaponCell cell = BuildWeaponCell($"Weapon_{weapons.Weapons[i].Id}", parent, AccentColor);
                PlaceInGrid((RectTransform)cell.transform, i, columns, Mathf.CeilToInt((float)count / columns), k_Gap);
                cells.Add(cell);
            }
            return cells;
        }

        /// <summary>Ô súng đang mang có nhãn "Súng chính/phụ" ở trên, nên hình súng phải nằm dưới nhãn.</summary>
        private const float k_SlotIconTop = 46f;

        private static WeaponCell BuildWeaponCell(string name, Transform parent, Color selectedColor, float iconTop = 14f)
        {
            Button button = BuildCell(name, parent);
            Image icon = BuildImage("Icon", button.transform, WeaponIcon("LaserPistol"), Color.white);
            Inset(icon.rectTransform, 20f, 62f, 20f, iconTop);
            TextMeshProUGUI title = BuildText("NameText", button.transform, 30f, Color.white);
            title.fontStyle = FontStyles.Bold;
            FitOneLine(title, 22f);
            Fill(title.rectTransform, Vector2.zero, new Vector2(1f, 0f), 12f, 12f, 12f, -62f);
            TextMeshProUGUI badge = BuildText("BadgeText", button.transform, 24f, FireColor);
            badge.fontStyle = FontStyles.Bold;
            badge.alignment = TextAlignmentOptions.Left;
            Place(badge.rectTransform, TopLeft, new Vector2(30f, -12f), new Vector2(220f, 36f));
            Image mark = BuildOutline(button.transform, selectedColor);

            var cell = button.gameObject.AddComponent<WeaponCell>();
            Wire(cell, ("_button", button), ("_icon", icon), ("_nameText", title), ("_badgeText", badge),
                ("_selectedMark", mark.gameObject));
            return cell;
        }

        private static ArmoryScreen BuildArmory(Transform area, WeaponSettings weapons)
        {
            RectTransform root = BuildScreen("Armory", area);
            Button back = BuildHeader(root, "armory.title");
            RectTransform list = BuildRect("List", root);
            Fill(list, Vector2.zero, new Vector2(0.42f, 1f), k_Margin, k_Margin, k_Gap / 2f, k_HeaderHeight);
            List<Object> cells = BuildWeaponGrid(list, weapons, 2);

            RectTransform detail = BuildColumn("Detail", root, 0.42f, 1f);
            Image icon = BuildImage("Icon", detail, WeaponIcon("LaserPistol"), Color.white);
            Fill(icon.rectTransform, new Vector2(0f, 1f), new Vector2(0.4f, 1f), 24f, -244f, 0f, 20f);
            TextMeshProUGUI title = BuildText("NameText", detail, 48f, Color.white);
            title.font      = TitleFont;
            title.alignment = TextAlignmentOptions.Left;
            FitOneLine(title, 32f);
            Fill(title.rectTransform, new Vector2(0.4f, 1f), Vector2.one, 24f, -92f, 24f, 24f);
            TextMeshProUGUI description = BuildText("DescriptionText", detail, 28f, MutedTextColor);
            description.alignment = TextAlignmentOptions.TopLeft;
            Fill(description.rectTransform, new Vector2(0.4f, 1f), Vector2.one, 24f, -244f, 24f, 100f);

            RectTransform bars = BuildRect("Bars", detail);
            Inset(bars, 32f, MinTouch + 48f, 32f, 262f);
            StatBar damage = Bar("armory.damage", 0), rate = Bar("armory.rate", 1), range = Bar("armory.range", 2);
            StatBar magazine = Bar("armory.magazine", 3), reload = Bar("armory.reload", 4);

            (Button primary, TMP_Text primaryLabel) = EquipButton("EquipPrimaryButton", "armory.equip_primary", 0f, FireColor);
            (Button secondary, TMP_Text secondaryLabel) = EquipButton("EquipSecondaryButton", "armory.equip_secondary", 0.5f, AccentColor);

            return Finish<ArmoryScreen>(root,
                ("_backButton", back), ("_cells", cells), ("_icon", icon), ("_nameText", title),
                ("_descriptionText", description), ("_damageBar", damage), ("_rateBar", rate), ("_rangeBar", range),
                ("_magazineBar", magazine), ("_reloadBar", reload), ("_primaryButton", primary),
                ("_primaryLabel", primaryLabel), ("_secondaryButton", secondary), ("_secondaryLabel", secondaryLabel));

            StatBar Bar(string key, int row)
            {
                RectTransform line = BuildRect(key, bars);
                PlaceInGrid(line, row, 1, 5, 6f);
                TextMeshProUGUI label = BuildLabel(key, line, 28f, MutedTextColor);
                label.alignment = TextAlignmentOptions.Left;
                Fill(label.rectTransform, Vector2.zero, new Vector2(0.32f, 1f));
                Image fill = BuildTrack(line, out RectTransform track);
                Fill(track, new Vector2(0.32f, 0.5f), new Vector2(0.76f, 0.5f), 0f, -8f, 0f, -8f);
                TextMeshProUGUI value = BuildText("Value", line, 30f, Color.white);
                value.alignment = TextAlignmentOptions.Right;
                Fill(value.rectTransform, new Vector2(0.76f, 0f), Vector2.one);
                var bar = line.gameObject.AddComponent<StatBar>();
                Wire(bar, ("_valueText", value), ("_fill", fill.rectTransform));
                return bar;
            }

            (Button, TMP_Text) EquipButton(string name, string key, float from, Color color)
            {
                GameObject go = BuildButton(detail, Texts.Get(key), color, ButtonTextColor, name);
                Fill((RectTransform)go.transform, new Vector2(from, 0f), new Vector2(from + 0.5f, 0f),
                    from > 0f ? 8f : 28f, 28f, from > 0f ? 28f : 8f, -28f - MinTouch);
                var label = go.GetComponentInChildren<TextMeshProUGUI>();
                label.fontSize = 32f;
                return (go.GetComponent<Button>(), label);
            }
        }

        // ---------------------------------------------------------------------
        // Bảng xếp hạng, cài đặt, giấy phép
        // ---------------------------------------------------------------------

        private static readonly float[] s_RecordColumns = { 0f, 0.12f, 0.36f, 0.54f, 0.76f, 1f };
        private static readonly float[] s_OnlineColumns = { 0f, 0.12f, 0.22f, 0.68f, 1f };

        /// <summary>Một dòng tiêu đề và các dòng điểm.</summary>
        private const int k_RecordLines = Player.PlayerDataService.RecordsPerMode + 1;

        /// <summary>Đủ phủ bảng trên máy tính bảng 4:3, cộng một dòng.</summary>
        private const int k_OnlineLines = 14;
        private const float k_OnlineRowStep = 72f;

        private static LeaderboardScreen BuildLeaderboard(Transform area, AvatarSet avatars, MatchSettings matches)
        {
            RectTransform root = BuildScreen("Leaderboard", area);
            Button back = BuildHeader(root, "leaderboard.title");

            List<MatchMode> modes = matches.Modes.Where(m => m.IsTimed).ToList();
            var tabs = new List<Object>();
            var labels = new List<Object>();
            var marks = new List<Object>();
            for (int i = 0; i < modes.Count; i++)
            {
                Button tab = BuildButton(root, Texts.Get($"mode.{modes[i].Id}.name"), CellColor, Color.white, $"Tab_{modes[i].Id}")
                    .GetComponent<Button>();
                Place((RectTransform)tab.transform, TopRight,
                    new Vector2(-k_Margin - (modes.Count - 1 - i) * 290f, -k_Margin), new Vector2(276f, MinTouch));
                var label = tab.GetComponentInChildren<TextMeshProUGUI>();
                label.fontSize = 34f;
                tabs.Add(tab);
                labels.Add(label);
                marks.Add(BuildOutline(tab.transform, FireColor).gameObject);
            }

            const float side = 300f;
            RectTransform scopeArea = BuildRect("Scopes", root);
            Fill(scopeArea, new Vector2(0f, 1f), new Vector2(0f, 1f),
                k_Margin, -k_HeaderHeight - MinTouch * 2f - k_Gap, -k_Margin - side, k_HeaderHeight);
            ChoiceRow scopes = BuildChoices(scopeArea, 2, 1, 34f);

            RectTransform me = BuildPanel("MyPanel", root, PanelColor).rectTransform;
            Fill(me, Vector2.zero, new Vector2(0f, 1f), k_Margin, k_Margin, -k_Margin - side, k_HeaderHeight + MinTouch * 2f + k_Gap * 2f);
            TextMeshProUGUI myName = MyText("MyNameText", 34f, Color.white, 24f, 120f);
            TextMeshProUGUI myRank = MyText("MyRankText", 48f, FireColor, 156f, 64f);
            TextMeshProUGUI myScore = MyText("MyScoreText", 34f, Color.white, 224f, 50f);
            TextMeshProUGUI waiting = BuildLabel("leaderboard.waiting", me, 26f, AccentColor);
            PlaceMine(waiting, 290f, 100f);

            RectTransform join = BuildPanel("JoinPanel", root, PanelColor).rectTransform;
            Fill(join, me.anchorMin, me.anchorMax, me.offsetMin.x, me.offsetMin.y, -me.offsetMax.x, -me.offsetMax.y);
            BuildOutline(join, FireColor);
            Button joinButton = BuildMenuButton("leaderboard.join", join, null, FireColor, ButtonTextColor, "JoinButton");
            Fill((RectTransform)joinButton.transform, Vector2.zero, new Vector2(1f, 0f), 16f, 16f, 16f, -16f - MinTouch);
            TextMeshProUGUI joinText = BuildLabel("leaderboard.join_text", join, 32f, Color.white);
            Inset(joinText.rectTransform, 16f, 16f + MinTouch + 12f, 16f, 16f);
            joinText.enableAutoSizing = true;
            joinText.fontSizeMin = 24f;
            joinText.fontSizeMax = 32f;

            RectTransform table = BuildPanel("Table", root, PanelColor).rectTransform;
            Fill(table, Vector2.zero, Vector2.one, k_Margin + side + k_Gap, k_Margin, k_Margin, k_HeaderHeight);

            RectTransform local = BuildTable("LocalTable", s_RecordColumns,
                "leaderboard.rank", "leaderboard.score", "leaderboard.kills", "leaderboard.accuracy", "leaderboard.date");
            var rows = new List<Object>();
            for (int i = 1; i < k_RecordLines; i++)
            {
                RectTransform line = BuildLine(local, i);
                var texts = new TMP_Text[s_RecordColumns.Length - 1];
                for (int c = 0; c < texts.Length; c++)
                    texts[c] = BuildCellText(line, i, c, s_RecordColumns, bold: c < 2, bright: c == 1);
                var row = line.gameObject.AddComponent<RecordRow>();
                Wire(row, ("_rankText", texts[0]), ("_scoreText", texts[1]), ("_killsText", texts[2]),
                    ("_accuracyText", texts[3]), ("_dateText", texts[4]));
                rows.Add(row);
            }

            RectTransform online = BuildTable("OnlineTable", s_OnlineColumns,
                "leaderboard.rank", null, "leaderboard.player", "leaderboard.score");
            RectTransform viewport = BuildRect("Viewport", online);
            Fill(viewport, Vector2.zero, new Vector2(1f, 1f - 1f / k_RecordLines));
            viewport.gameObject.AddComponent<RectMask2D>();
            // Vùng trong suốt để kéo được ở cả chỗ không có dòng nào.
            viewport.gameObject.AddComponent<Image>().color = Color.clear;
            RectTransform content = BuildRect("Content", viewport);
            Fill(content, new Vector2(0f, 1f), Vector2.one);
            content.pivot = TopCenter;
            var scroll = online.gameObject.AddComponent<ScrollRect>();
            scroll.viewport   = viewport;
            scroll.content    = content;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 40f;
            var onlineRows = new List<Object>();
            for (int i = 1; i <= k_OnlineLines; i++)
            {
                RectTransform line = BuildLine(content, i);
                Fill(line, new Vector2(0f, 1f), Vector2.one, 0f, 4f - k_OnlineRowStep);
                line.pivot = TopCenter;
                TextMeshProUGUI rank = BuildCellText(line, i, 0, s_OnlineColumns, bold: true, bright: false);
                Image avatar = BuildImage("Avatar", line, avatars.Get(0), Color.white);
                PlaceColumn(avatar.rectTransform, 1, s_OnlineColumns);
                TextMeshProUGUI player = BuildCellText(line, i, 2, s_OnlineColumns, bold: true, bright: true);
                // Tên do máy chủ gửi về, không được hiểu thành lệnh định dạng chữ.
                player.richText = false;
                FitOneLine(player, 20f);
                TextMeshProUGUI score = BuildCellText(line, i, 3, s_OnlineColumns, bold: true, bright: true);
                var row = line.gameObject.AddComponent<OnlineRow>();
                Wire(row, ("_rankText", rank), ("_avatar", avatar), ("_nameText", player), ("_scoreText", score),
                    ("_myMark", BuildOutline(line, AccentColor).gameObject),
                    ("_firstColor", FireColor), ("_textColor", Color.white), ("_rankColor", MutedTextColor));
                onlineRows.Add(row);
            }
            var onlineList = online.gameObject.AddComponent<OnlineRowList>();
            Wire(onlineList, ("_scroll", scroll), ("_rows", onlineRows), ("_rowStep", k_OnlineRowStep), ("_avatars", avatars));

            TextMeshProUGUI message = BuildText("MessageText", table, 40f, MutedTextColor);
            Inset(message.rectTransform, 40f, 280f, 40f, 60f);
            Button retry = BuildMenuButton("leaderboard.retry", table, null, FireColor, ButtonTextColor, "RetryButton");
            Place((RectTransform)retry.transform, new Vector2(0.5f, 0f), new Vector2(0f, 110f), new Vector2(480f, MinTouch));
            TextMeshProUGUI note = BuildText("NoteText", table, 24f, MutedTextColor);
            Fill(note.rectTransform, Vector2.zero, new Vector2(1f, 0f), 0f, 14f, 0f, -52f);

            return Finish<LeaderboardScreen>(root,
                ("_backButton", back), ("_tabs", tabs), ("_tabLabels", labels), ("_tabMarks", marks), ("_scopes", scopes),
                ("_localTable", local.gameObject), ("_rows", rows), ("_onlineTable", online.gameObject),
                ("_onlineList", onlineList), ("_joinPanel", join.gameObject), ("_joinButton", joinButton), ("_myPanel", me.gameObject), ("_myNameText", myName), ("_myRankText", myRank),
                ("_myScoreText", myScore), ("_waitingMessage", waiting.gameObject), ("_messageText", message),
                ("_retryButton", retry), ("_noteText", note));

            TextMeshProUGUI MyText(string name, float size, Color color, float top, float height)
            {
                TextMeshProUGUI text = BuildText(name, me, size, color);
                text.fontStyle = FontStyles.Bold;
                text.richText = false;
                text.enableAutoSizing = true;
                text.fontSizeMin = 22f;
                text.fontSizeMax = size;
                PlaceMine(text, top, height);
                return text;
            }

            static void PlaceMine(TMP_Text text, float top, float height) =>
                Fill(text.rectTransform, new Vector2(0f, 1f), Vector2.one, 16f, -top - height, 16f, top);

            RectTransform BuildTable(string name, float[] columns, params string[] keys)
            {
                RectTransform grid = BuildRect(name, table);
                Inset(grid, 28f, 60f, 28f, 16f);
                RectTransform header = BuildRect("Header", grid);
                PlaceInGrid(header, 0, 1, k_RecordLines, 4f);
                for (int c = 0; c < keys.Length; c++)
                    if (keys[c] != null) PlaceColumn(BuildLabel(keys[c], header, 28f, AccentColor).rectTransform, c, columns);
                return grid;
            }
        }

        private static RectTransform BuildLine(Transform grid, int rank)
        {
            Image line = BuildImage($"Row{rank}", grid, null, rank % 2 == 0 ? RowColor : RowAltColor);
            line.preserveAspect = false;
            PlaceInGrid(line.rectTransform, rank, 1, k_RecordLines, 4f);
            return line.rectTransform;
        }

        private static TextMeshProUGUI BuildCellText(Transform line, int rank, int column, float[] columns, bool bold, bool bright)
        {
            TextMeshProUGUI text = BuildText($"Column{column}", line, 34f, rank == 1 ? FireColor : bright ? Color.white : MutedTextColor);
            if (bold) text.fontStyle = FontStyles.Bold;
            PlaceColumn(text.rectTransform, column, columns);
            return text;
        }

        private static void PlaceColumn(RectTransform cell, int column, float[] columns) =>
            Fill(cell, new Vector2(columns[column], 0f), new Vector2(columns[column + 1], 1f));

        private static SettingsScreen BuildSettings(Transform area)
        {
            RectTransform root = BuildScreen("Settings", area);
            Button back = BuildHeader(root, "settings.title");
            TextMeshProUGUI version = BuildText("VersionText", root, 28f, MutedTextColor);
            version.alignment = TextAlignmentOptions.Right;
            Place(version.rectTransform, TopRight, new Vector2(-k_Margin - 16f, -k_Margin), new Vector2(500f, MinTouch));

            RectTransform grid = BuildRect("Rows", root);
            Fill(grid, new Vector2(0f, 1f), Vector2.one, k_Margin, -k_HeaderHeight - 700f, k_Margin, k_HeaderHeight);

            (Slider music, TMP_Text musicText) = SliderRow("settings.music", "musicOn", 0);
            (Slider sound, TMP_Text soundText) = SliderRow("settings.sound", "audioOn", 2);
            Toggle leftHanded = ToggleRow("settings.left_handed", "LeftHandedToggle", 1, 2);
            Toggle diagnostics = ToggleRow("settings.diagnostics", "DiagnosticsToggle", 3, 2);
            Toggle online = ToggleRow("settings.online", "OnlineToggle", 5, 2);
            // Hai công tắc này và hàng nút cuối dùng lưới bốn cột, mép trùng với lưới hai cột.
            Toggle mute = ToggleRow("settings.mute", "MuteToggle", 8, 4);
            Toggle haptics = ToggleRow("settings.haptics", "HapticsToggle", 9, 4);
            Button licenses = BuildMenuButton("settings.licenses", grid, null, CellColor, Color.white, "LicensesButton");
            PlaceInGrid((RectTransform)licenses.transform, 13, 4, 4, k_Gap);
            Button privacy = BuildMenuButton("settings.privacy", grid, null, CellColor, Color.white, "PrivacyButton");
            PlaceInGrid((RectTransform)privacy.transform, 14, 4, 4, k_Gap);
            Button reset = BuildMenuButton("settings.reset", grid, "trashcan", new Color(0.4f, 0.06f, 0.12f, 0.95f), Color.white, "ResetButton");
            PlaceInGrid((RectTransform)reset.transform, 15, 4, 4, k_Gap);
            Button reviewTutorial = BuildMenuButton("settings.review_tutorial", grid, "information", CellColor, Color.white, "ReviewTutorialButton");
            PlaceInGrid((RectTransform)reviewTutorial.transform, 12, 4, 4, k_Gap);

            return Finish<SettingsScreen>(root,
                ("_backButton", back), ("_musicSlider", music), ("_musicText", musicText), ("_soundSlider", sound),
                ("_soundText", soundText), ("_muteToggle", mute), ("_hapticsToggle", haptics), ("_leftHandedToggle", leftHanded),
                ("_diagnosticsToggle", diagnostics), ("_onlineToggle", online), ("_licensesButton", licenses), ("_privacyButton", privacy), ("_resetButton", reset),
                ("_reviewTutorialButton", reviewTutorial), ("_versionText", version));

            (Slider, TMP_Text) SliderRow(string key, string icon, int cell)
            {
                Image panel = BuildPanel(key, grid, CellColor);
                PlaceInGrid(panel.rectTransform, cell, 2, 4, k_Gap);
                Place(BuildImage("Icon", panel.transform, Icon(icon), Color.white).rectTransform,
                    new Vector2(0f, 0.5f), new Vector2(36f, 0f), new Vector2(64f, 64f));
                TextMeshProUGUI label = BuildLabel(key, panel.transform, 34f, Color.white);
                label.alignment = TextAlignmentOptions.Left;
                Place(label.rectTransform, new Vector2(0f, 0.5f), new Vector2(124f, 0f), new Vector2(210f, 60f));
                TextMeshProUGUI value = BuildText("Value", panel.transform, 34f, AccentColor);
                value.alignment = TextAlignmentOptions.Right;
                Place(value.rectTransform, new Vector2(1f, 0.5f), new Vector2(-28f, 0f), new Vector2(110f, 60f));

                RectTransform area2 = BuildRect("Slider", panel.transform);
                Inset(area2, 350f, 0f, 170f, 0f);
                // Vùng chạm cao bằng cả hàng, còn thanh vẽ thì mảnh.
                var touch = area2.gameObject.AddComponent<Image>();
                touch.color = Color.clear;
                Image track = BuildImage("Track", area2, null, TrackColor);
                track.preserveAspect = false;
                Fill(track.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), 0f, -7f, 0f, -7f);
                Image fill = BuildImage("Fill", track.transform, null, AccentColor);
                fill.preserveAspect = false;
                Image handle = BuildImage("Handle", area2, UiSprite("UI_Round"), Color.white);
                handle.preserveAspect = false;
                handle.rectTransform.sizeDelta = new Vector2(64f, -86f);

                var slider = area2.gameObject.AddComponent<Slider>();
                slider.fillRect      = fill.rectTransform;
                slider.handleRect    = handle.rectTransform;
                slider.targetGraphic = handle;
                slider.navigation    = new Navigation { mode = Navigation.Mode.None };
                slider.value         = 0.5f;
                return (slider, value);
            }

            Toggle ToggleRow(string key, string name, int cell, int columns)
            {
                Image panel = BuildPanel(name, grid, CellColor);
                panel.raycastTarget = true;
                PlaceInGrid(panel.rectTransform, cell, columns, 4, k_Gap);
                TextMeshProUGUI label = BuildLabel(key, panel.transform, 34f, Color.white);
                label.alignment = TextAlignmentOptions.Left;
                Inset(label.rectTransform, 36f, 0f, 140f, 0f);
                Image box = BuildOutline(panel.transform, AccentColor);
                Place(box.rectTransform, new Vector2(1f, 0.5f), new Vector2(-32f, 0f), new Vector2(84f, 84f));
                Image check = BuildImage("Check", box.transform, Icon("checkmark"), FireColor);
                Inset(check.rectTransform, 8f, 8f, 8f, 8f);
                var toggle = panel.gameObject.AddComponent<Toggle>();
                toggle.targetGraphic = panel;
                toggle.graphic       = check;
                toggle.navigation    = new Navigation { mode = Navigation.Mode.None };
                return toggle;
            }
        }

        private static UiScreen BuildLicenses(Transform area)
        {
            (RectTransform root, Button back, _) = BuildDocument("Licenses", area, "licenses.title", k_LicensePath);
            return Finish<UiScreen>(root, ("_backButton", back));
        }

        // Google yêu cầu ứng dụng dùng ARCore dẫn tới hai trang này.
        private static UiScreen BuildPrivacy(Transform area)
        {
            (RectTransform root, Button back, RectTransform column) = BuildDocument("Privacy", area, "privacy.title", k_PrivacyPath);
            const float height = 140f;
            column.offsetMin += new Vector2(0f, height + k_Gap);
            RectTransform links = BuildRect("Links", root);
            Fill(links, Vector2.zero, new Vector2(1f, 0f), k_Margin, k_Margin, k_Margin, -k_Margin - height);
            Link("privacy.arcore", "ArCoreLink", "https://play.google.com/store/apps/details?id=com.google.ar.core", 0);
            Link("privacy.google", "GooglePrivacyLink", "https://policies.google.com/privacy", 1);
            return Finish<UiScreen>(root, ("_backButton", back));

            void Link(string key, string name, string url, int cell)
            {
                Button button = BuildMenuButton(key, links, "right", CellColor, Color.white, name);
                PlaceInGrid((RectTransform)button.transform, cell, 2, 1, k_Gap);
                Wire(button.gameObject.AddComponent<LinkButton>(), ("_url", url));
            }
        }

        /// <summary>Trang chữ dài kéo lên xuống được.</summary>
        private static (RectTransform root, Button back, RectTransform column) BuildDocument(
            string name, Transform area, string titleKey, string textPath)
        {
            RectTransform root = BuildScreen(name, area);
            Button back = BuildHeader(root, titleKey);
            RectTransform column = BuildColumn("Column", root, 0f, 1f);
            RectTransform viewport = BuildRect("Viewport", column);
            Inset(viewport, 32f, 24f, 32f, 24f);
            viewport.gameObject.AddComponent<RectMask2D>();
            // Vùng trong suốt để kéo được ở cả chỗ không có chữ.
            viewport.gameObject.AddComponent<Image>().color = Color.clear;

            TextMeshProUGUI text = BuildText("Text", viewport, 28f, MutedTextColor);
            text.alignment = TextAlignmentOptions.TopLeft;
            text.text      = Load<TextAsset>(textPath).text.Replace("\r", "");
            Fill(text.rectTransform, new Vector2(0f, 1f), Vector2.one);
            text.rectTransform.pivot = TopCenter;
            text.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = column.gameObject.AddComponent<ScrollRect>();
            scroll.viewport   = viewport;
            scroll.content    = text.rectTransform;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 40f;
            return (root, back, column);
        }

        // ---------------------------------------------------------------------
        // Cảnh báo an toàn, tạm dừng, kết quả, hộp thoại
        // ---------------------------------------------------------------------

        private static SafetyWarningPanel BuildSafety(Transform area)
        {
            RectTransform root = BuildScreen("SafetyWarningPanel", area);
            Image panel = BuildPanel("Panel", root, PanelColor);
            Inset(panel.rectTransform, 60f, 40f, 60f, 40f);
            BuildOutline(panel.transform, FireColor);
            Place(BuildImage("Icon", panel.transform, Icon("warning"), FireColor).rectTransform,
                TopLeft, new Vector2(60f, -36f), new Vector2(110f, 110f));
            TextMeshProUGUI title = BuildTitle("safety.title", panel.transform, 68f, FireColor);
            title.alignment = TextAlignmentOptions.Left;
            Place(title.rectTransform, TopLeft, new Vector2(200f, -36f), new Vector2(1200f, 110f));
            TextMeshProUGUI body = BuildLabel("safety.body", panel.transform, 38f, Color.white);
            body.alignment   = TextAlignmentOptions.Left;
            body.lineSpacing = 18f;
            Inset(body.rectTransform, 64f, 290f, 64f, 150f);
            TextMeshProUGUI arcore = BuildLabel("safety.arcore", panel.transform, 26f, MutedTextColor);
            arcore.alignment = TextAlignmentOptions.BottomLeft;
            Fill(arcore.rectTransform, Vector2.zero, new Vector2(1f, 0f), 64f, 204f, 64f, -284f);

            Button accept = BuildMenuButton("safety.accept", panel.transform, "checkmark", FireColor, ButtonTextColor, "AcceptButton");
            Place((RectTransform)accept.transform, BottomRight, new Vector2(-40f, 40f), new Vector2(620f, 150f));
            Button back = BuildMenuButton("common.back", panel.transform, "left", CellColor, Color.white, "BackButton");
            Place((RectTransform)back.transform, BottomLeft, new Vector2(40f, 40f), new Vector2(380f, 150f));
            Button privacy = BuildMenuButton("safety.privacy", panel.transform, "locked", CellColor, Color.white, "PrivacyButton");
            Place((RectTransform)privacy.transform, BottomLeft, new Vector2(40f + 380f + k_Gap, 40f), new Vector2(380f, 150f));
            return Finish<SafetyWarningPanel>(root,
                ("_backButton", back), ("_acceptButton", accept), ("_privacyButton", privacy));
        }

        private static PauseScreen BuildPause(Transform area)
        {
            (RectTransform root, RectTransform panel) = BuildOverlay("Pause", area, new Vector2(1000f, 760f));
            Place(BuildTitle("pause.title", panel, 72f, Color.white).rectTransform, TopCenter, new Vector2(0f, -28f), new Vector2(900f, 90f));
            TextMeshProUGUI detail = BuildText("DetailText", panel, 34f, AccentColor);
            Place(detail.rectTransform, TopCenter, new Vector2(0f, -124f), new Vector2(920f, 50f));
            RectTransform grid = BuildRect("Buttons", panel);
            Inset(grid, 40f, 40f, 40f, 200f);

            Button resume = BuildMenuButton("pause.resume", grid, "right", FireColor, ButtonTextColor, "ResumeButton");
            Fill((RectTransform)resume.transform, new Vector2(0f, 2f / 3f), Vector2.one, 0f, 14f);
            Button restart = Cell("pause.restart", "return", "RestartButton", 2), arena = Cell("pause.arena", "target", "ArenaButton", 3);
            Button settings = Cell("pause.settings", "gear", "SettingsButton", 4), home = Cell("pause.home", "home", "HomeButton", 5);
            return Finish<PauseScreen>(root,
                ("_overlay", true), ("_detailText", detail), ("_resumeButton", resume), ("_restartButton", restart),
                ("_arenaButton", arena), ("_settingsButton", settings), ("_homeButton", home));

            Button Cell(string key, string icon, string name, int index)
            {
                Button button = BuildMenuButton(key, grid, icon, CellColor, Color.white, name);
                PlaceInGrid((RectTransform)button.transform, index, 2, 3, k_Gap);
                return button;
            }
        }

        private static ResultScreen BuildResult(Transform area)
        {
            (RectTransform root, RectTransform panel) = BuildOverlay("Result", area, new Vector2(1260f, 860f));
            TextMeshProUGUI titleText = BuildTitle("result.title", panel, 72f, FireColor);
            Place(titleText.rectTransform, TopCenter, new Vector2(0f, -12f), new Vector2(1100f, 80f));
            TextMeshProUGUI mode = BuildText("ModeText", panel, 34f, MutedTextColor);
            Place(mode.rectTransform, TopCenter, new Vector2(0f, -92f), new Vector2(1100f, 42f));
            TextMeshProUGUI scoreLabelText = BuildLabel("result.score", panel, 32f, AccentColor);
            Place(scoreLabelText.rectTransform, TopCenter, new Vector2(0f, -138f), new Vector2(600f, 38f));
            TextMeshProUGUI score = BuildText("ScoreText", panel, 112f, Color.white);
            score.font = TitleFont;
            Place(score.rectTransform, TopCenter, new Vector2(0f, -172f), new Vector2(1100f, 122f));
            TextMeshProUGUI rank = BuildText("RankText", panel, 34f, FireColor);
            Place(rank.rectTransform, TopCenter, new Vector2(0f, -296f), new Vector2(1160f, 44f));
            TextMeshProUGUI online = BuildText("OnlineText", panel, 34f, AccentColor);
            Place(online.rectTransform, TopCenter, new Vector2(0f, -344f), new Vector2(1160f, 44f));

            RectTransform stats = BuildRect("Stats", panel);
            Fill(stats, new Vector2(0f, 1f), Vector2.one, 40f, -536f, 40f, 400f);
            TextMeshProUGUI bossLabel = null;
            TMP_Text kills = Stat("result.kills", 0), accuracy = Stat("result.accuracy", 1),
                     shots = Stat("result.hits", 2), boss = Stat("result.boss", 3);

            XpStrip xp = BuildXpStrip(panel);
            Fill((RectTransform)xp.transform, new Vector2(0f, 1f), Vector2.one, 40f, -654f, 40f, 552f);

            // Nút dùng HorizontalLayoutGroup để tự dàn lại khi ẩn nút Bảng xếp hạng.
            RectTransform buttons = BuildRect("Buttons", panel);
            Fill(buttons, Vector2.zero, new Vector2(1f, 0f), 40f, 40f, 40f, -40f - 150f);
            var layout = buttons.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = k_Gap;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            Button again = Cell("result.again", "return", FireColor, ButtonTextColor, "AgainButton");
            Button leaderboard = Cell("result.leaderboard", "trophy", CellColor, Color.white, "LeaderboardButton");
            Button home = Cell("result.home", "home", CellColor, Color.white, "HomeButton");
            return Finish<ResultScreen>(root,
                ("_overlay", true), ("_titleText", titleText), ("_scoreLabelText", scoreLabelText),
                ("_modeText", mode), ("_scoreText", score), ("_rankText", rank), ("_onlineText", online), ("_killsText", kills),
                ("_accuracyText", accuracy), ("_shotsText", shots), ("_bossText", boss),
                ("_bossLabelText", bossLabel), ("_xp", xp), ("_againButton", again),
                ("_leaderboardButton", leaderboard), ("_homeButton", home));

            TMP_Text Stat(string key, int index)
            {
                Image cell = BuildPanel(key, stats, CellColor);
                PlaceInGrid(cell.rectTransform, index, 4, 1, k_Gap);
                TextMeshProUGUI value = BuildText("Value", cell.transform, 52f, Color.white);
                value.font = TitleFont;
                Fill(value.rectTransform, new Vector2(0f, 0.38f), Vector2.one);
                TextMeshProUGUI label = BuildLabel(key, cell.transform, 28f, MutedTextColor);
                Fill(label.rectTransform, Vector2.zero, new Vector2(1f, 0.42f));
                // Nhãn của ô cuối (boss) được thay đổi khi hiện kết quả sinh tồn.
                if (index == 3) bossLabel = label;
                return value;
            }

            Button Cell(string key, string icon, Color background, Color text, string name)
            {
                Button button = BuildMenuButton(key, buttons, icon, background, text, name);
                button.GetComponentInChildren<TextMeshProUGUI>().fontSize = 36f;
                return button;
            }
        }

        private static ConfirmDialog BuildDialog(Transform area)
        {
            (RectTransform root, RectTransform panel) = BuildOverlay("Dialog", area, new Vector2(1060f, 540f));
            TextMeshProUGUI title = BuildText("TitleText", panel, 56f, Color.white);
            title.font = TitleFont;
            Place(title.rectTransform, TopCenter, new Vector2(0f, -36f), new Vector2(980f, 80f));
            TextMeshProUGUI body = BuildText("BodyText", panel, 34f, MutedTextColor);
            Inset(body.rectTransform, 60f, 210f, 60f, 130f);

            RectTransform buttons = BuildRect("Buttons", panel);
            Fill(buttons, Vector2.zero, new Vector2(1f, 0f), 40f, 40f, 40f, -40f - 150f);
            // Hàng nút tự căn giữa khi hộp thoại chỉ có một nút.
            var layout = buttons.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing            = k_Gap;
            layout.childAlignment     = TextAnchor.MiddleCenter;
            layout.childControlWidth  = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            Button cancel = BuildMenuButton("common.cancel", buttons, null, CellColor, Color.white, "CancelButton");
            Button confirm = BuildButton(buttons, "", FireColor, ButtonTextColor, "ConfirmButton").GetComponent<Button>();
            var confirmLabel = confirm.GetComponentInChildren<TextMeshProUGUI>();
            confirmLabel.fontSize = 40f;
            return Finish<ConfirmDialog>(root,
                ("_overlay", true), ("_titleText", title), ("_bodyText", body), ("_confirmButton", confirm),
                ("_confirmLabel", confirmLabel), ("_cancelButton", cancel));
        }

        private static void FitOneLine(TMP_Text text, float smallest)
        {
            text.enableAutoSizing = true;
            text.fontSizeMin      = smallest;
            text.fontSizeMax      = text.fontSize;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            // Co chữ tính theo bước chữ, còn nét đậm vẽ lấn ra ngoài bước chữ một chút.
            text.margin           = new Vector4(3f, 0f, 3f, 0f);
        }

        // ---------------------------------------------------------------------
        // Âm thanh và dữ liệu
        // ---------------------------------------------------------------------

        internal static MusicPlayer BuildMusic()
        {
            var go = new GameObject("Music");
            var music = go.AddComponent<MusicPlayer>();
            Wire(music, ("_menuSource", Source("MUS_Menu")), ("_battleSource", Source("MUS_Battle")));
            return music;

            AudioSource Source(string clip)
            {
                AudioSource source = AddSource(go);
                source.clip = LoadClip($"Music/{clip}.ogg", AudioClipLoadType.Streaming, AudioCompressionFormat.Vorbis);
                source.loop = true;
                return source;
            }
        }

        internal static UiSounds BuildSounds()
        {
            var go = new GameObject("UI Sounds");
            var sounds = go.AddComponent<UiSounds>();
            Wire(sounds,
                ("_source", AddSource(go)), ("_click", Clip("Click")), ("_back", Clip("Back")), ("_error", Clip("Error")),
                ("_count", Clip("Count")), ("_start", Clip("Start")), ("_finish", Clip("Finish")));
            return sounds;

            static AudioClip Clip(string name) =>
                LoadClip($"UI/UI_{name}.wav", AudioClipLoadType.DecompressOnLoad, AudioCompressionFormat.ADPCM);
        }

        private static AudioSource AddSource(GameObject go)
        {
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake  = false;
            source.spatialBlend = 0f;
            return source;
        }

        private static AudioClip LoadClip(string file, AudioClipLoadType loadType, AudioCompressionFormat format)
        {
            string path = $"{k_AudioDir}/{file}";
            if (!(AssetImporter.GetAtPath(path) is AudioImporter importer)) throw new FileNotFoundException("[ARLT] Thiếu âm thanh.", path);
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            if (settings.loadType != loadType || settings.compressionFormat != format)
            {
                settings.loadType          = loadType;
                settings.compressionFormat = format;
                settings.quality           = 0.5f;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
            }
            return Load<AudioClip>(path);
        }

        private static AvatarSet GetOrCreateAvatars()
        {
            var avatars = ArenaArtBuilder.GetOrCreateScriptableObject<AvatarSet>(k_AvatarSetPath);
            var sprites = new List<Object>();
            for (int i = 0; i < 8; i++) sprites.Add(UiSprite($"Avatars/Avatar_{i}"));
            Wire(avatars, ("_sprites", sprites));
            return avatars;
        }
    }
}
#endif
