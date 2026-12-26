#if UNITY_EDITOR
using System.Collections.Generic;
using ARLaserTag.Bootstrap;
using ARLaserTag.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static ARLaserTag.Editor.UiKit;

namespace ARLaserTag.Editor
{
    /// <summary>Dựng các bảng hiện trên hình camera: trạng thái AR, căn chỉnh, đặt sân và giao diện bắn.</summary>
    internal static class ArPanelsBuilder
    {
        private const float k_StatusBarWidth = 1200f;
        private const float k_BannerTop      = 250f; // dưới thanh trạng thái hai dòng và thanh máu boss

        internal static SessionStatusPanel BuildSessionStatusPanel(Transform parent)
        {
            Transform root = BuildRect("SessionStatusPanel", parent);

            // Gốc trong suốt để không che hình camera; chỉ có một thanh gọn ở mép trên.
            Transform content = BuildRect("Content", root);
            RectTransform bar = BuildPanel("StatusBar", content, BarColor).rectTransform;
            Place(bar, TopCenter, new Vector2(0f, -24f), new Vector2(k_StatusBarWidth, 0f));
            StackVertically(bar.gameObject, 12f);

            TextMeshProUGUI status = BuildText("StatusText", bar, 40f, Color.white);
            GameObject retry = BuildButton(bar, "Thử lại", AccentColor, ButtonTextColor, "RetryButton");
            GameObject settings = BuildButton(bar, "Mở Cài đặt", FireColor, ButtonTextColor, "SettingsButton");

            Button home = BuildIconButton(content, "home", BarColor, Color.white, "HomeButton");
            Place((RectTransform)home.transform, TopLeft, new Vector2(16f, -24f), new Vector2(180f, MinTouch));

            // Nằm riêng vì phần này xem được cả khi đang bắn, lúc thanh trạng thái đã ẩn.
            TextMeshProUGUI diagnostics = BuildText("DiagnosticsText", root, 26f, MutedTextColor);
            diagnostics.alignment = TextAlignmentOptions.Left;
            Place(diagnostics.rectTransform, new Vector2(0f, 0.5f), new Vector2(24f, 60f), new Vector2(560f, 120f));

            var panel = root.gameObject.AddComponent<SessionStatusPanel>();
            Wire(panel,
                ("_content", content.gameObject), ("_statusText", status), ("_diagnosticsText", diagnostics),
                ("_retryButton", retry.GetComponent<Button>()), ("_openSettingsButton", settings.GetComponent<Button>()),
                ("_homeButton", home));
            root.gameObject.SetActive(false);
            return panel;
        }

        // -------------------------------------------------------------------------
        // Xây dựng Calibration Panel
        // -------------------------------------------------------------------------

        /// <summary>Thanh lệnh căn chỉnh sát đáy; phần nội dung ẩn tới khi phiên AR chạy.</summary>
        internal static CalibrationPanel BuildCalibrationPanel(Transform parent)
        {
            // Panel root: trong suốt, luôn active, full-stretch trong SafeArea
            var panelRoot = new GameObject("CalibrationPanel");
            panelRoot.transform.SetParent(parent, false);
            var panelRootRt = panelRoot.AddComponent<RectTransform>();
            SetFullStretch(panelRootRt);

            // _content: thanh tối ở đáy, kích thước dọc tự động, bắt đầu ẩn
            var content = BuildBottomBar(panelRoot.transform);

            var instructionTmp = BuildText("InstructionText", content.transform, 36f, Color.white);
            var resultTmp = BuildText("ResultText", content.transform, 28f, new Color(0.8f, 0.8f, 0.8f));

            // Hàng đo: – | thước đo | + | Kiểm tra marker B | Đo độ trôi
            var tapeRow = BuildRow("TapeRow", content.transform);
            var tapeMinusBtn = BuildStepButton(tapeRow, "–", "TapeMinusButton");
            var tapeTmp = BuildRowText("TapeText", tapeRow, "Thước đo từ A đến B: 5,00 m");
            var tapePlusBtn = BuildStepButton(tapeRow, "+", "TapePlusButton");
            var checkBtn = BuildRowButton(tapeRow, "Kiểm tra bằng marker B", SecondaryColor, "CheckButton");
            checkBtn.GetComponentInChildren<TextMeshProUGUI>().fontSize = 32f;
            var driftBtn = BuildRowButton(tapeRow, "Đo độ trôi", SecondaryColor, "DriftButton");

            // Hàng lệnh: Đặt sân ở đây | Quét marker A | Đặt sân
            var buttonRow = BuildRow("ButtonRow", content.transform);
            var floorBtn = BuildRowButton(buttonRow, "Đặt sân ở đây", AccentColor, "FloorButton");
            var startBtn = BuildRowButton(buttonRow, "Quét marker A", SecondaryColor, "StartButton");
            var startBtnLabel = startBtn.GetComponentInChildren<TextMeshProUGUI>();
            var continueBtn = BuildRowButton(buttonRow, "Đặt sân", AccentColor, "ContinueButton");

            // Hình marker A đứng ngay trên thanh, để người chơi biết phải tìm hình nào.
            Image picture = BuildImage("MarkerPicture", content.transform, UiSprite("UI_MarkerA"), Color.white);
            picture.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Place(picture.rectTransform, TopLeft, new Vector2(24f, 16f), new Vector2(216f, 300f));
            picture.rectTransform.pivot = Vector2.zero;
            picture.rectTransform.anchoredPosition = new Vector2(24f, 16f);

            content.SetActive(false);

            var panel = panelRoot.AddComponent<CalibrationPanel>();
            Wire(panel,
                ("_content", content), ("_instructionText", instructionTmp), ("_resultText", resultTmp),
                ("_startButton", startBtn), ("_startButtonLabel", startBtnLabel), ("_checkButton", checkBtn),
                ("_tapeRow", tapeRow.gameObject), ("_tapeMinusButton", tapeMinusBtn), ("_tapeText", tapeTmp),
                ("_tapePlusButton", tapePlusBtn), ("_driftButton", driftBtn), ("_continueButton", continueBtn),
                ("_continueText", continueBtn.GetComponentInChildren<TextMeshProUGUI>()),
                ("_floorButton", floorBtn), ("_markerPicture", picture.gameObject));
            return panel;
        }

        // -------------------------------------------------------------------------
        // Xây dựng Arena Setup Panel
        // -------------------------------------------------------------------------

        internal static ArenaSetupPanel BuildArenaSetupPanel(Transform parent)
        {
            var panelRoot = new GameObject("ArenaSetupPanel");
            panelRoot.transform.SetParent(parent, false);
            SetFullStretch(panelRoot.AddComponent<RectTransform>());

            var content = BuildBottomBar(panelRoot.transform);
            var instructionTmp = BuildText("InstructionText", content.transform, 36f, Color.white);

            // Hàng kích thước: – | rộng | + | – | dài | +
            var sizeRow = BuildRow("SizeRow", content.transform);
            var widthMinusBtn  = BuildStepButton(sizeRow, "–", "WidthMinusButton");
            var widthTmp       = BuildRowText("WidthText", sizeRow, "Rộng: 4,0 m");
            var widthPlusBtn   = BuildStepButton(sizeRow, "+", "WidthPlusButton");
            var lengthMinusBtn = BuildStepButton(sizeRow, "–", "LengthMinusButton");
            var lengthTmp      = BuildRowText("LengthText", sizeRow, "Dài: 5,0 m");
            var lengthPlusBtn  = BuildStepButton(sizeRow, "+", "LengthPlusButton");

            var buttonRow = BuildRow("ButtonRow", content.transform);
            var markerBtn  = BuildRowButton(buttonRow, "Kiểm tra marker", SecondaryColor, "MarkerButton");
            var editBtn    = BuildRowButton(buttonRow, "Chỉnh lại sân", SecondaryColor, "EditButton");
            var confirmBtn = BuildRowButton(buttonRow, "Xác nhận sân", AccentColor, "ConfirmButton");
            var playBtn    = BuildRowButton(buttonRow, "Bắt đầu tập bắn", AccentColor, "PlayButton");
            content.SetActive(false);

            // Dải cảnh báo biên nằm ngay dưới thanh trạng thái, hiện độc lập với phần nội dung.
            Image bannerImg = BuildPanel("BoundaryBanner", panelRoot.transform, Color.white);
            GameObject bannerGo = bannerImg.gameObject;
            Place(bannerImg.rectTransform, TopCenter, new Vector2(0f, -k_BannerTop), new Vector2(k_StatusBarWidth, 96f));
            var bannerTmp = BuildText("BoundaryText", bannerGo.transform, 40f, Color.white);
            bannerTmp.fontStyle = FontStyles.Bold;
            Inset(bannerTmp.rectTransform, 24f, 8f, 24f, 8f);
            bannerGo.SetActive(false);

            var panel = panelRoot.AddComponent<ArenaSetupPanel>();
            var so = new SerializedObject(panel);
            SetObjectProp(so, "_content",           content);
            SetObjectProp(so, "_instructionText",   instructionTmp);
            SetObjectProp(so, "_sizeRow",           sizeRow.gameObject);
            SetObjectProp(so, "_widthMinusButton",  widthMinusBtn);
            SetObjectProp(so, "_widthPlusButton",   widthPlusBtn);
            SetObjectProp(so, "_widthText",         widthTmp);
            SetObjectProp(so, "_lengthMinusButton", lengthMinusBtn);
            SetObjectProp(so, "_lengthPlusButton",  lengthPlusBtn);
            SetObjectProp(so, "_lengthText",        lengthTmp);
            SetObjectProp(so, "_confirmButton",     confirmBtn);
            SetObjectProp(so, "_editButton",        editBtn);
            SetObjectProp(so, "_markerButton",      markerBtn);
            SetObjectProp(so, "_markerText",        markerBtn.GetComponentInChildren<TextMeshProUGUI>());
            SetObjectProp(so, "_playButton",        playBtn);
            SetObjectProp(so, "_playText",          playBtn.GetComponentInChildren<TextMeshProUGUI>());
            SetObjectProp(so, "_boundaryBanner",    bannerImg);
            SetObjectProp(so, "_boundaryText",      bannerTmp);
            so.ApplyModifiedPropertiesWithoutUndo();
            return panel;
        }

        // -------------------------------------------------------------------------
        // Xây dựng giao diện bắn
        // -------------------------------------------------------------------------

        private static (GameObject root, Graphic[] hitMarks) BuildCrosshair(Transform canvas)
        {
            var root = new GameObject("Crosshair");
            root.transform.SetParent(canvas, false);
            var center = new Vector2(0.5f, 0.5f);
            Place(root.AddComponent<RectTransform>(), center, Vector2.zero, new Vector2(120f, 120f));

            BuildCrosshairLine("Dot", root.transform, Vector2.zero, new Vector2(6f, 6f), 0f);
            BuildCrosshairLine("Left", root.transform, new Vector2(-28f, 0f), new Vector2(20f, 4f), 0f);
            BuildCrosshairLine("Right", root.transform, new Vector2(28f, 0f), new Vector2(20f, 4f), 0f);
            BuildCrosshairLine("Up", root.transform, new Vector2(0f, 28f), new Vector2(4f, 20f), 0f);
            BuildCrosshairLine("Down", root.transform, new Vector2(0f, -28f), new Vector2(4f, 20f), 0f);

            var marks = new Graphic[4];
            for (int i = 0; i < marks.Length; i++)
            {
                float angle = 45f + 90f * i;
                var direction = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                marks[i] = BuildMark($"HitMark{i}", root.transform, direction * 40f, new Vector2(24f, 6f), angle, Color.white);
                marks[i].enabled = false;
            }
            root.SetActive(false);
            return (root, marks);
        }

        /// <summary>Nét trắng viền đen, để nhìn rõ trên cả bia màu cyan lẫn tường sáng.</summary>
        private static void BuildCrosshairLine(string name, Transform parent, Vector2 position, Vector2 size, float angle)
        {
            Image line = BuildMark(name, parent, position, size, angle, Color.white);
            var outline = line.gameObject.AddComponent<Outline>();
            outline.effectColor    = new Color(0f, 0f, 0f, 0.8f);
            outline.effectDistance = new Vector2(2f, 2f);
        }

        private static Image BuildMark(string name, Transform parent, Vector2 position, Vector2 size, float angle, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            Place(rt, new Vector2(0.5f, 0.5f), position, size);
            rt.localRotation = Quaternion.Euler(0f, 0f, angle);
            var image = go.AddComponent<Image>();
            image.color         = color;
            image.raycastTarget = false;
            return image;
        }

        internal static ShootingHud BuildShootingHud(Transform parent, Transform canvas)
        {
            // Tâm ngắm nằm ngoài vùng an toàn để đúng giữa màn hình, và nằm dưới mọi bảng.
            (GameObject crosshair, Graphic[] hitMarks) = BuildCrosshair(canvas);
            crosshair.transform.SetAsFirstSibling();

            Transform root = BuildRect("ShootingHud", parent);
            Transform content = BuildRect("Content", root);

            // Bên phải cho ngón cái phải: bắn, và nạp đạn ngay phía trên.
            GameObject fire = BuildButton<HoldButton>(content, "BẮN", FireColor, ButtonTextColor, "FireButton");
            var fireImage = fire.GetComponent<Image>();
            fireImage.sprite = UiSprite("UI_Round");
            fireImage.type   = Image.Type.Simple;
            Place((RectTransform)fire.transform, BottomRight, new Vector2(-40f, 40f), new Vector2(300f, 300f));
            var fireLabel = fire.GetComponentInChildren<TextMeshProUGUI>();
            fireLabel.font     = TitleFont;
            fireLabel.fontSize = 72f;
            GameObject reload = BuildButton(content, "Nạp năng lượng", AccentColor, ButtonTextColor, "ReloadButton");
            Place((RectTransform)reload.transform, BottomRight, new Vector2(-20f, 370f), new Vector2(340f, MinTouch));
            reload.GetComponentInChildren<TextMeshProUGUI>().fontSize = 32f;

            Button pause = BuildIconButton(content, "pause", BarColor, Color.white, "PauseButton");
            Place((RectTransform)pause.transform, TopLeft, new Vector2(16f, -24f), new Vector2(180f, MinTouch));

            // Giữa đáy: súng trước | tên súng và số đạn | súng sau.
            Image bar = BuildPanel("WeaponBar", content, BarColor);
            Place(bar.rectTransform, BottomCenter, new Vector2(0f, 40f), new Vector2(800f, 160f));
            var buttonSize = new Vector2(MinTouch, MinTouch);
            Button previous = BuildIconButton(bar.transform, "left", AccentColor, ButtonTextColor, "PreviousWeaponButton");
            Place((RectTransform)previous.transform, new Vector2(0f, 0.5f), new Vector2(12f, 0f), buttonSize);
            Button next = BuildIconButton(bar.transform, "right", AccentColor, ButtonTextColor, "NextWeaponButton");
            Place((RectTransform)next.transform, new Vector2(1f, 0.5f), new Vector2(-12f, 0f), buttonSize);
            TextMeshProUGUI weaponText = BuildText("WeaponText", bar.transform, 34f, Color.white);
            Place(weaponText.rectTransform, Center, new Vector2(0f, 44f), new Vector2(490f, 50f));
            TextMeshProUGUI ammoText = BuildText("AmmoText", bar.transform, 54f, AccentColor);
            ammoText.font = TitleFont;
            Place(ammoText.rectTransform, Center, new Vector2(0f, -12f), new Vector2(480f, 64f));

            Image reloadTrack = BuildMark("ReloadTrack", bar.transform, new Vector2(0f, -60f), new Vector2(480f, 10f), 0f,
                TrackColor);
            RectTransform reloadFill = BuildMark("ReloadFill", reloadTrack.transform, Vector2.zero, Vector2.zero, 0f, FireColor).rectTransform;
            SetFullStretch(reloadFill);
            reloadFill.anchorMax = new Vector2(0f, 1f);

            DamageOverlay damage = BuildDamageOverlay(canvas);
            BossHud boss = BuildBossHud(content, damage);
            MatchHud match = BuildMatchHud(content);
            (Transform feed, Transform ping) = BuildVersusHud(content, damage);

            // Thông báo khi mất theo dõi, ngay dưới giữa màn hình.
            Image message = BuildPanel("Message", content, PanelColor);
            Place(message.rectTransform, Center, new Vector2(0f, -150f), new Vector2(900f, 160f));
            TextMeshProUGUI messageText = BuildText("MessageText", message.transform, 36f, Color.white);
            Inset(messageText.rectTransform, 24f, 12f, 24f, 12f);
            message.gameObject.SetActive(false);
            content.gameObject.SetActive(false);

            var mirror = root.gameObject.AddComponent<MirroredLayout>();
            Wire(mirror, ("_items", new Object[] { fire.transform, reload.transform, pause.transform, feed, ping }));

            var hud = root.gameObject.AddComponent<ShootingHud>();
            Wire(hud,
                ("_content", content.gameObject), ("_crosshair", crosshair), ("_hitMarks", hitMarks),
                ("_fireButton", fire.GetComponent<HoldButton>()), ("_reloadButton", reload.GetComponent<Button>()),
                ("_previousButton", previous), ("_nextButton", next), ("_weaponText", weaponText),
                ("_ammoText", ammoText), ("_reloadFill", reloadFill), ("_pauseButton", pause), ("_match", match), ("_boss", boss), ("_damage", damage),
                ("_layout", mirror), ("_message", message.gameObject), ("_messageText", messageText));
            return hud;
        }

        private static MatchHud BuildMatchHud(Transform parent)
        {
            Transform root = BuildRect("MatchHud", parent);
            Image bar = BuildPanel("MatchBar", root, BarColor);
            Place(bar.rectTransform, TopCenter, new Vector2(0f, -24f), new Vector2(640f, 120f));

            TextMeshProUGUI time = BuildText("TimeText", bar.transform, 72f, Color.white);
            time.font = TitleFont;
            Fill(time.rectTransform, Vector2.zero, new Vector2(0.42f, 1f));
            Image clockLine = BuildImage("Line", bar.transform, null, new Color(1f, 1f, 1f, 0.25f));
            clockLine.preserveAspect = false;
            Place(clockLine.rectTransform, new Vector2(0.42f, 0.5f), Vector2.zero, new Vector2(3f, 70f));
            TextMeshProUGUI score = BuildText("ScoreText", bar.transform, 72f, AccentColor);
            score.font = TitleFont;
            Fill(score.rectTransform, new Vector2(0.42f, 0f), Vector2.one);

            TextMeshProUGUI multiplier = BuildText("MultiplierText", root, 64f, FireColor);
            multiplier.font = TitleFont;
            multiplier.alignment = TextAlignmentOptions.Left;
            Place(multiplier.rectTransform, TopCenter, new Vector2(410f, -44f), new Vector2(140f, 80f));

            TextMeshProUGUI countdown = BuildText("CountdownText", root, 220f, Color.white);
            countdown.font = TitleFont;
            Place(countdown.rectTransform, Center, new Vector2(0f, 20f), new Vector2(500f, 260f));

            var hud = root.gameObject.AddComponent<MatchHud>();
            Wire(hud, ("_timeText", time), ("_scoreText", score), ("_multiplierText", multiplier), ("_countdownText", countdown));
            return hud;
        }

        /// <summary>Thông tin trận nhiều người. Trả về hai phần phải đổi bên theo tay cầm máy.</summary>
        private static (Transform feed, Transform ping) BuildVersusHud(Transform parent, DamageOverlay damage)
        {
            Transform root = BuildRect("VersusHud", parent);

            Image bar = BuildPanel("VersusBar", root, BarColor);
            Place(bar.rectTransform, TopCenter, new Vector2(0f, -24f), new Vector2(760f, 120f));
            (TextMeshProUGUI time, TMP_Text timeCaption) = Number("VersusTimeText", "versus.time", 0, Color.white);
            (TextMeshProUGUI kills, TMP_Text killsCaption) = Number("VersusKillsText", "versus.kills", 1, AccentColor);
            (TextMeshProUGUI rank, TMP_Text rankCaption) = Number("VersusRankText", "versus.rank", 2, FireColor);

            Image arrow = BuildImage("VersusThreatArrow", root, Icon("right"), FireColor);
            Place(arrow.rectTransform, Center, Vector2.zero, new Vector2(110f, 110f));
            arrow.gameObject.SetActive(false);

            // Máu nằm ngay trên thanh súng, gần chỗ mắt nhìn số đạn.
            Image health = BuildPanel("HealthBar", root, BarColor);
            Place(health.rectTransform, BottomCenter, new Vector2(0f, 212f), new Vector2(800f, 60f));
            Image track = BuildMark("Track", health.transform, Vector2.zero, Vector2.zero, 0f, TrackColor);
            Fill(track.rectTransform, Vector2.zero, Vector2.one, 130f, 16f, 20f, 16f);
            Image fill = BuildMark("Fill", track.transform, Vector2.zero, Vector2.zero, 0f, AccentColor);
            SetFullStretch(fill.rectTransform);
            TextMeshProUGUI healthText = BuildText("HealthText", health.transform, 42f, Color.white);
            healthText.font = TitleFont;
            Fill(healthText.rectTransform, Vector2.zero, new Vector2(0f, 1f), 10f, 0f, -120f);
            TextMeshProUGUI shield = BuildLabel("versus.protected", root, 34f, SecondaryColor);
            shield.fontStyle = FontStyles.Bold;
            Place(shield.rectTransform, BottomCenter, new Vector2(0f, 278f), new Vector2(800f, 46f));

            Image banner = BuildPanel("StateBanner", root, PanelColor);
            Place(banner.rectTransform, TopCenter, new Vector2(0f, -k_BannerTop - 104f), new Vector2(980f, 180f));
            TextMeshProUGUI bannerTitle = BuildText("TitleText", banner.transform, 56f, FireColor);
            bannerTitle.font = TitleFont;
            OneLine(bannerTitle, 32f);
            Fill(bannerTitle.rectTransform, new Vector2(0f, 0.46f), Vector2.one, 28f, 0f, 28f, 12f);
            TextMeshProUGUI bannerDetail = BuildText("DetailText", banner.transform, 36f, Color.white);
            OneLine(bannerDetail, 24f);
            Fill(bannerDetail.rectTransform, Vector2.zero, new Vector2(1f, 0.46f), 28f, 14f, 28f);

            // Nằm dưới bảng tin giữa màn hình vì hai thứ cùng hiện lúc đếm ngược.
            TextMeshProUGUI countdown = BuildText("VersusCountdownText", root, 180f, Color.white);
            countdown.font = TitleFont;
            Place(countdown.rectTransform, BottomCenter, new Vector2(0f, 280f), new Vector2(500f, 200f));

            RectTransform feed = BuildRect("KillFeed", root);
            Place(feed, TopRight, new Vector2(-20f, -20f), new Vector2(430f, 132f));
            var lines = new List<Object>();
            for (int i = 0; i < 3; i++)
            {
                TextMeshProUGUI line = BuildText($"Line{i}", feed, 28f, Color.white);
                line.alignment = TextAlignmentOptions.Right;
                OneLine(line, 18f);
                PlaceInGrid(line.rectTransform, i, 1, 3, 4f);
                lines.Add(line);
            }
            TextMeshProUGUI ping = BuildText("PingText", root, 26f, MutedTextColor);
            Place(ping.rectTransform, TopLeft, new Vector2(204f, -24f), new Vector2(140f, 44f));

            var hud = root.gameObject.AddComponent<VersusHud>();
            Wire(hud,
                ("_timeText", time), ("_timeCaption", timeCaption), ("_arrow", arrow.rectTransform), ("_killsText", kills), ("_killsCaption", killsCaption), ("_rankText", rank),
                ("_rankCaption", rankCaption), ("_pingText", ping),
                ("_healthFill", fill.rectTransform), ("_healthGraphic", fill), ("_healthText", healthText),
                ("_protectedLabel", shield.gameObject), ("_countdownText", countdown), ("_banner", banner.gameObject),
                ("_bar", bar.gameObject), ("_bannerTitle", bannerTitle), ("_bannerDetail", bannerDetail), ("_damage", damage), ("_feed", lines));
            root.gameObject.SetActive(false);
            return (feed, ping.transform);

            (TextMeshProUGUI, TMP_Text) Number(string name, string captionKey, int column, Color color)
            {
                RectTransform cell = BuildRect(name + "Cell", bar.transform);
                PlaceInGrid(cell, column, 3, 1, 0f);
                TextMeshProUGUI number = BuildText(name, cell, 60f, color);
                number.font = TitleFont;
                OneLine(number, 36f);
                Fill(number.rectTransform, new Vector2(0f, 0.3f), Vector2.one, 8f, 0f, 8f);
                TextMeshProUGUI caption = BuildLabel(captionKey, cell, 26f, MutedTextColor);
                caption.name = name.Replace("Text", "Caption");
                Fill(caption.rectTransform, Vector2.zero, new Vector2(1f, 0.34f), 0f, 8f);
                return (number, caption);
            }

            static void OneLine(TMP_Text text, float smallest)
            {
                text.textWrappingMode = TextWrappingModes.NoWrap;
                text.enableAutoSizing = true;
                text.fontSizeMin = smallest;
                text.fontSizeMax = text.fontSize;
                text.overflowMode = TextOverflowModes.Ellipsis;
            }
        }

        // Phủ cả phần ngoài vùng an toàn, và nằm dưới tâm ngắm cùng mọi bảng.
        private static DamageOverlay BuildDamageOverlay(Transform canvas)
        {
            const float k_ArcRadius = 250f; // khớp với UI_HitArc trong Tools/make_ui_art.py
            var red = new Color(0.86f, 0.05f, 0.04f);
            Transform root = BuildRect("DamageOverlay", canvas);
            root.SetAsFirstSibling();
            Image wash = BuildImage("Wash", root, null, red);
            Image edge = BuildImage("Edge", root, UiSprite("UI_Vignette"), red);
            wash.preserveAspect = edge.preserveAspect = false;

            var arcs = new List<Object>();
            for (int i = 0; i < 3; i++)
            {
                Image arc = BuildImage($"Arc{i}", root, UiSprite("UI_HitArc"), new Color(1f, 0.2f, 0.14f));
                RectTransform rt = arc.rectTransform;
                Vector2 size = arc.sprite.rect.size;
                rt.anchorMin = rt.anchorMax = Center;
                // Trục quay nằm ở giữa màn hình, tức là dưới mép ảnh.
                rt.pivot = new Vector2(0.5f, 1f - k_ArcRadius / size.y);
                rt.sizeDelta = size;
                rt.anchoredPosition = Vector2.zero;
                arcs.Add(arc);
            }
            foreach (Image image in root.GetComponentsInChildren<Image>()) image.enabled = false;

            var overlay = root.gameObject.AddComponent<DamageOverlay>();
            Wire(overlay, ("_edge", edge), ("_wash", wash), ("_arcs", arcs));
            return overlay;
        }

        private static BossHud BuildBossHud(Transform parent, DamageOverlay damage)
        {
            Transform root = BuildRect("BossHud", parent);

            // Ngay dưới đồng hồ: tên, thanh máu và trạng thái khiên.
            Image bar = BuildPanel("BossBar", root, BarColor);
            Place(bar.rectTransform, TopCenter, new Vector2(0f, -156f), new Vector2(760f, 84f));
            TextMeshProUGUI bossName = BuildLabel("boss.name", bar.transform, 34f, FireColor);
            bossName.font = TitleFont;
            Fill(bossName.rectTransform, Vector2.zero, new Vector2(0f, 1f), 20f, 0f, -150f);
            Image track = BuildMark("Track", bar.transform, Vector2.zero, Vector2.zero, 0f, TrackColor);
            Fill(track.rectTransform, Vector2.zero, Vector2.one, 160f, 26f, 24f, 26f);
            Image fill = BuildMark("Fill", track.transform, Vector2.zero, Vector2.zero, 0f, FireColor);
            SetFullStretch(fill.rectTransform);
            TextMeshProUGUI shield = BuildLabel("boss.shield", track.transform, 26f, Color.white);
            SetFullStretch(shield.rectTransform);

            GameObject arrived = Banner("ArrivedBanner", "boss.arrived", FireColor);
            GameObject defeated = Banner("DefeatedBanner", "boss.defeated", AccentColor);

            Image arrow = BuildImage("ThreatArrow", root, Icon("right"), FireColor);
            Place(arrow.rectTransform, Center, Vector2.zero, new Vector2(110f, 110f));

            // Cùng chỗ với hệ số nhân, vì trúng đạn thì hệ số nhân mất.
            TextMeshProUGUI penalty = BuildText("PenaltyText", root, 64f, new Color(1f, 0.35f, 0.3f));
            penalty.font = TitleFont;
            penalty.alignment = TextAlignmentOptions.Left;
            Place(penalty.rectTransform, TopCenter, new Vector2(410f, -44f), new Vector2(140f, 80f));

            foreach (GameObject hidden in new[] { bar.gameObject, arrived, defeated, arrow.gameObject, penalty.gameObject })
                hidden.SetActive(false);

            var hud = root.gameObject.AddComponent<BossHud>();
            Wire(hud,
                ("_bar", bar.gameObject), ("_fill", fill.rectTransform), ("_fillGraphic", fill), ("_shieldLabel", shield.gameObject),
                ("_arrivedBanner", arrived), ("_defeatedBanner", defeated), ("_arrow", arrow.rectTransform),
                ("_damage", damage), ("_penaltyText", penalty));
            return hud;

            GameObject Banner(string name, string key, Color color)
            {
                Image panel = BuildPanel(name, root, PanelColor);
                // Dưới dải cảnh báo biên, vì boss hay tới lúc người chơi đang lùi sát biên.
                Place(panel.rectTransform, TopCenter, new Vector2(0f, -k_BannerTop - 104f), new Vector2(720f, 92f));
                Fill(BuildTitle(key, panel.transform, 60f, color).rectTransform, Vector2.zero, Vector2.one);
                return panel.gameObject;
            }
        }

        // ---------------------------------------------------------------------
        // Thanh dưới và các hàng nút
        // ---------------------------------------------------------------------

        /// <summary>Thanh tối sát đáy màn hình, chiều cao tự theo nội dung.</summary>
        private static GameObject BuildBottomBar(Transform parent)
        {
            RectTransform rt = BuildPanel("Content", parent, PanelColor).rectTransform;
            rt.GetComponent<Image>().raycastTarget = true;
            Fill(rt, Vector2.zero, new Vector2(1f, 0f));
            rt.pivot = BottomCenter;
            StackVertically(rt.gameObject, 10f);
            return rt.gameObject;
        }

        private static void StackVertically(GameObject go, float spacing)
        {
            var vl = go.AddComponent<VerticalLayoutGroup>();
            vl.childAlignment         = TextAnchor.UpperCenter;
            vl.padding                = new RectOffset(32, 32, 20, 20);
            vl.spacing                = spacing;
            vl.childControlWidth      = true;
            vl.childControlHeight     = true;
            vl.childForceExpandWidth  = true;
            vl.childForceExpandHeight = false;

            var fitter = go.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit   = ContentSizeFitter.FitMode.PreferredSize;
        }

        // Chiều cao lấy từ các nút, nên hàng tự thu lại khi mọi nút ẩn và không che hình camera.
        private static Transform BuildRow(string name, Transform parent)
        {
            RectTransform row = BuildRect(name, parent);
            var hl = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.childAlignment         = TextAnchor.MiddleCenter;
            hl.spacing                = 20f;
            hl.childControlWidth      = true;
            hl.childControlHeight     = true;
            hl.childForceExpandWidth  = false;
            hl.childForceExpandHeight = true;
            return row;
        }

        private static TextMeshProUGUI BuildRowText(string name, Transform row, string text)
        {
            TextMeshProUGUI tmp = BuildText(name, row, 36f, Color.white);
            tmp.text      = text;
            tmp.fontStyle = FontStyles.Bold;
            var le = tmp.gameObject.AddComponent<LayoutElement>();
            le.minWidth       = 100f;
            le.preferredWidth = 240f;
            le.flexibleWidth  = 1f;
            return tmp;
        }

        private static Button BuildRowButton(Transform row, string label, Color color, string name)
        {
            GameObject go = BuildButton(row, label, color, ButtonTextColor, name);
            var le = go.GetComponent<LayoutElement>();
            le.preferredWidth = 420f;
            le.flexibleWidth  = 1f;
            return go.GetComponent<Button>();
        }

        /// <summary>Nút vuông để tăng hoặc giảm một nấc.</summary>
        private static Button BuildStepButton(Transform row, string label, string name)
        {
            GameObject go = BuildButton(row, label, AccentColor, ButtonTextColor, name);
            var le = go.GetComponent<LayoutElement>();
            le.minWidth       = MinTouch;
            le.preferredWidth = MinTouch;
            le.flexibleWidth  = 0f;
            go.GetComponentInChildren<TextMeshProUGUI>().fontSize = 72f;
            return go.GetComponent<Button>();
        }

        /// <summary>Lời hướng dẫn cho người chơi lần đầu, nằm đúng chỗ thanh điểm bị ẩn đi trong lúc học.</summary>
        internal static TutorialOverlay BuildTutorialOverlay(Transform parent)
        {
            RectTransform root = BuildRect("TutorialOverlay", parent);
            RectTransform content = BuildRect("Content", root);

            Image bar = BuildPanel("TutorialBar", content, BarColor);
            Place(bar.rectTransform, TopCenter, new Vector2(0f, -24f), new Vector2(1200f, 160f));
            TextMeshProUGUI counter = BuildText("TutorialCounterText", bar.transform, 48f, AccentColor);
            counter.font = TitleFont;
            Fill(counter.rectTransform, Vector2.zero, Vector2.up, 12f, 0f, -132f);
            TextMeshProUGUI step = BuildText("TutorialStepText", bar.transform, 44f, Color.white);
            step.enableAutoSizing = true;
            step.fontSizeMin = 32f;
            step.fontSizeMax = 44f;
            Inset(step.rectTransform, 144f, 8f, 252f, 8f);
            Button skip = BuildMenuButton("tutorial.skip", bar.transform, null, SecondaryColor, ButtonTextColor, "SkipTutorialButton");
            Place((RectTransform)skip.transform, new Vector2(1f, 0.5f), new Vector2(-12f, 0f), new Vector2(220f, MinTouch));

            Image pointer = BuildImage("TutorialPointer", content, Icon("right"), AccentColor);
            Place(pointer.rectTransform, Center, Vector2.zero, new Vector2(90f, 90f));
            pointer.gameObject.SetActive(false);
            content.gameObject.SetActive(false);

            var overlay = root.gameObject.AddComponent<TutorialOverlay>();
            Wire(overlay,
                ("_content", content.gameObject), ("_stepText", step), ("_counterText", counter),
                ("_skipButton", skip), ("_pointer", pointer.rectTransform));
            return overlay;
        }
    }
}
#endif
