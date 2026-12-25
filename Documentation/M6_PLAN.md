# Kế hoạch M6 — Giao diện, nhạc nền và một ván chơi có điểm

**Trạng thái:** Developer đã duyệt trước toàn bộ các milestone ngày 25/12/2026. Kết quả nằm trong `CHANGELOG.md`.

---

## 1. Mục tiêu

- Đi trọn vòng: mở ứng dụng → trang chủ → chọn chế độ → chọn súng → đặt sân → chơi có tính giờ, tính điểm → kết quả → bảng xếp hạng.
- Giao diện sci-fi thống nhất, tiếng Việt đủ dấu, dễ chạm.
- Nhạc nền, tiếng bấm nút, rung; chỉnh được âm lượng.
- Hồ sơ, cài đặt và điểm cao được lưu trên máy.

## 2. Màn hình

| Màn hình trong yêu cầu | M6 |
|---|---|
| Khởi động, Trang chủ, Hồ sơ, Kho vũ khí, Chọn vũ khí, Chọn chế độ, Bảng xếp hạng, Cài đặt | Làm mới |
| Quét môi trường AR, Căn chỉnh khu vực chơi | Đã có từ M2 và M3, đổi sang giao diện mới |
| Giao diện chiến đấu | Có từ M4, thêm thời gian, điểm, chuỗi hạ, nút tạm dừng |
| Tạm dừng, Kết quả | Làm mới |
| **Phòng chờ, Tạo phòng, Tham gia phòng** | **Chuyển sang M8.** Chưa có mạng thì ba màn hình này chỉ là nút không chức năng |

Bảng xếp hạng là điểm của chính máy này. Cấp độ, kinh nghiệm và mở khóa súng chờ máy chủ ở M10.

## 3. Phương án kỹ thuật

| Việc | Cách làm |
|---|---|
| Module mới | `ARLaserTag.Player` (dữ liệu lưu) và `ARLaserTag.UI` (màn hình). Cả hai không biết tới AR |
| Luật tính giờ, tính điểm | `PracticeMatch`, class thuần, thông số trong `MatchSettings` |
| Lưu dữ liệu | Một file JSON; ghi ra file tạm rồi mới thay file cũ. File hỏng được giữ lại một bản và báo cho người chơi |
| Đa ngôn ngữ | Chữ trên màn hình mới lấy theo khóa từ `Localization/vi.txt`. Thêm ngôn ngữ là thêm file |
| Tạm dừng | Dừng `Time.timeScale`; phần AR dùng thời gian thực nên vẫn theo dõi phòng |
| Mất theo dõi khi đang chơi | Đồng hồ dừng, súng khóa, chơi tiếp khi theo dõi lại |
| Nút Back của Android | Mỗi màn hình có cách quay lại riêng; ở trang chủ thì hỏi trước khi thoát |

Điểm: 1 điểm cho mỗi sát thương, 100 điểm mỗi lần hạ, nhân tới 3 lần khi hạ liên tiếp trong 4 giây.
Chế độ: Luyện tập 1, 2, 3 phút với hai súng tự chọn; Tập tự do không giới hạn thời gian, đủ sáu súng, không ghi điểm.

## 4. File sẽ tạo và chỉnh sửa

- **Tạo:** `Scripts/Player/`, `Scripts/UI/`, `Gameplay/PracticeMatch.cs`, `MatchSettings.cs`, `Bootstrap/MenuFlow.cs`, `MatchController.cs`, `Editor/UiKit.cs`, `ArPanelsBuilder.cs`, `MenuUiBuilder.cs`, `Tools/make_ui_art.py`, `Tools/prepare_ui_audio.py`, `Localization/vi.txt`, `Art/UI/`, `Audio/Music/`, `Audio/UI/`, test.
- **Sửa:** `AppBootstrap.cs`, `ShootingHud.cs`, `SessionStatusPanel.cs`, `SafetyWarningPanel.cs`, các file súng, `SmokeTestSceneBuilder.cs`, test cũ theo luồng mới, tài liệu.
- **Tạo lại (ghi đè):** `ARSmokeTest.unity`, `ARLaserTag_Vi.asset`. Bản cũ có trong Git.

**Package cần cài:** không có.

## 5. Asset tải từ ngoài

| Asset | Tác giả | Nguồn | Giấy phép |
|---|---|---|---|
| Be Vietnam Pro Medium | The Be Vietnam Pro Project Authors | https://github.com/google/fonts/tree/main/ofl/bevietnampro | SIL OFL 1.1 |
| Chakra Petch Bold | The Chakra Petch Project Authors | https://github.com/google/fonts/tree/main/ofl/chakrapetch | SIL OFL 1.1 |
| Game Icons | Kenney | https://opengameart.org/content/game-icons | CC0 1.0 |
| Interface Sounds 1.0 | Kenney | https://opengameart.org/content/interface-sounds | CC0 1.0 |
| Loading screen loop | HaelDB | https://opengameart.org/content/loading-screen-loop | CC0 1.0 |
| Cyber Runner Music | ansimuz | https://opengameart.org/content/cyber-runner-music | CC0 1.0 |

## 6. Rủi ro

| Rủi ro | Xử lý |
|---|---|
| Chữ bị cắt hoặc chồng nhau ở màn hình khác tỉ lệ | Chụp mọi màn hình ở 2400×1080 và 1600×1200 rồi xem từng ảnh |
| Nhạc hợp hay không | Chưa ai nghe. Developer cần nghe và phản hồi |
| Test làm mất dữ liệu người chơi thật trên máy | Test ghi vào thư mục riêng |
| Giao diện che hình camera khi chơi | Khi chơi chỉ còn các nút sát mép, trạng thái AR ẩn đi |

## 7. Kiểm thử và kết quả mong đợi

1. EditMode: tính giờ, tính điểm, lưu và khôi phục dữ liệu, mọi khóa chữ tồn tại và vẽ được bằng cả hai phông.
2. PlayMode: đi trọn vòng bằng nút trên màn hình, tạm dừng, lưu điểm, nút Back, mọi nút đều có chức năng.
3. Ảnh chụp mọi màn hình ở hai tỉ lệ.
4. Build APK, chạy trên máy ảo: bấm qua các menu và nút Back.
5. **Cần điện thoại thật:** dễ chạm khi cầm máy, đọc rõ ngoài sáng, âm lượng, rung, FPS.
