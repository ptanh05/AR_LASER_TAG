# Nhật ký thay đổi — AR Laser Tag

Định dạng theo [Keep a Changelog](https://keepachangelog.com/vi/1.1.0/).
Phiên bản theo [Semantic Versioning](https://semver.org/lang/vi/).

---

## [Chưa phát hành] — Săn lỗi bằng cách bấm lung tung (chờ kiểm tra trên điện thoại thật)

### Sửa lỗi
- Chạm nhanh hai lần vào nút Quay lại hoặc Đặt lại làm hộp thoại xác nhận mở hai lần rồi báo lỗi. Giờ chỉ màn hình trên cùng nhận chạm (`ScreenNavigator`, `UiScreen.SetTouchable`).
- Chạm hai lần vào nút Trang chủ trên thanh trạng thái AR gặp lỗi tương tự (`MenuFlow.Ask`).
- Chạm hai lần vào "Tạo phòng" hiện thông báo "Đang ở trong một phòng khác" dù phòng vừa tạo vẫn tốt (`RoomFlow.Create`).
- Phòng chờ chia đội: dòng "Đội Xanh · Chủ phòng · Chưa căn chỉnh" bị cắt chữ. Giờ được xuống dòng.
- Tên toàn chữ rộng (ví dụ 16 chữ W) tràn khỏi ô tên ở trang chủ. Giờ chữ tự thu nhỏ.

### Thêm mới
- `MonkeyTests`: điều khiển cả ứng dụng ngẫu nhiên trong phòng ảo để tìm lỗi. Cách chạy nằm trong `TEST_PLAN.md`.

### Lỗi đã biết, chưa sửa
- Ứng dụng bị ngắt (về màn hình chính, có cuộc gọi) trong khoảng 0,2 giây sau khi chạm ô nhập tên hoặc mã phòng, đúng lúc bàn phím đang mở, thì Unity báo `PlayerLoop internal function has been called recursively`. Từ đó mỗi khung hình có một lỗi `GL error 0x501` và bộ nhớ tăng dần tới khi tắt hẳn game. Lỗi nằm trong Unity 6000.3.31f1 (GameActivity), không nằm trong code của dự án. Mới thấy trên máy ảo dùng OpenGL ES; chưa biết điện thoại thật có bị không.

### Kết quả kiểm thử ngày 28/12/2026

| Kiểm tra | Kết quả |
|---|---|
| EditMode | 1017/1017 đạt |
| PlayMode, chạy không ra tiếng | 123/123 đạt |
| Trận giữa ba tiến trình, cả ba chế độ | Đạt; điểm trên ba máy giống hệt nhau, vị trí lệch trung bình 0,018 m, lớn nhất 0,028 m |
| `MonkeyTests` từ trang chủ, vòng cuối (hạt 31–39, mỗi hạt 140 giây) | 9/9 đạt, 14.844 bước |
| `MonkeyTests` trong trận nhiều người (hạt 1–40), có Wi-Fi trễ, mất gói, đứt | 40/40 đạt |
| Đóng gói Android (`ARLaserTag-may-cu.apk`) | Thành công, 0 lỗi, 80,4 MB; đạt căn chỉnh trang 16 KB |
| Máy ảo Android: 15.000 thao tác ngẫu nhiên | Không sập, không treo; lộ ra lỗi bàn phím ở trên |
| Máy ảo Android: khóa màn hình, ra vào liên tục, thiếu bộ nhớ, chữ to, đổi tỉ lệ, xoay máy | Đạt |
| Máy ảo Android: file lưu bị cắt, rỗng hoặc có số vô lý | Không sập; file không đọc được thì báo cho người chơi và giữ lại bản cũ |
| Máy ảo Android: mở phòng khi không có mạng, mất mạng khi đang ở phòng chờ | Đạt |
| Điện thoại thật, camera AR, hai máy | CHƯA THỬ bản này |

---

## [Chưa phát hành] — Bảng xếp hạng cho mọi người (chờ kiểm tra trên điện thoại thật)

### Thêm mới
- Thẻ **Mọi người** là thẻ mở sẵn của Bảng xếp hạng. Ai cũng xem được 50 người đầu bảng, kể cả khi chưa tham gia; danh sách kéo được và tự cuộn tới dòng của mình.
- Tham gia là điểm cao đã lưu trên máy ở cả ba chế độ tính giờ được gửi lên luôn, không phải chơi lại.
- Màn hình kết quả báo hạng trong tất cả người chơi sau mỗi ván tính giờ.
- Sau ván tính giờ đầu tiên có điểm, game hỏi một lần có tham gia không. Chưa đồng ý thì không có điểm nào được gửi.
- Cài đặt có công tắc **Tắt tiếng**: im cả nhạc lẫn tiếng súng, giữ nguyên hai mức âm lượng để bật lại.

### Thay đổi
- Thẻ "Trên mạng" đổi tên thành "Mọi người"; công tắc trong Cài đặt đổi tên thành "Bảng xếp hạng chung".
- Chính sách quyền riêng tư: mở bảng là tải bảng về từ máy chủ; điểm cao đã có trên máy được gửi khi tham gia.
- `ILeaderboardService.LoadBoard` chạy được khi chưa tham gia và không gửi khóa. Máy chủ và database không đổi.
- Test PlayMode chạy không ra tiếng trên máy tính (`SilentRun`).

### Kết quả kiểm thử ngày 28/12/2026

| Kiểm tra | Kết quả |
|---|---|
| EditMode | 1017/1017 đạt |
| PlayMode, chạy không ra tiếng | 120/120 đạt |
| Đóng gói Android (`ARLaserTag-may-cu.apk`) | Thành công, 0 lỗi, 80,4 MB; đạt căn chỉnh trang 16 KB |
| Máy ảo Android: Tắt tiếng | Bật, tắt được; tắt hẳn game rồi mở lại vẫn nhớ; hai mức âm lượng còn nguyên |
| Máy ảo Android: Bảng xếp hạng khi chưa tham gia | Tải được bảng từ máy chủ thật (đang trống); lần đầu lâu hơn 5 giây, các lần sau hiện ngay |
| Gửi điểm và xem hạng từ điện thoại thật | CHƯA THỬ |

---

## [Chưa phát hành] — Màn hình chào ở lần mở đầu tiên (chờ kiểm tra trên điện thoại thật)

### Thêm mới
- Lần đầu mở game: đặt tên, chọn ảnh đại diện rồi vào thẳng hướng dẫn. Không có tài khoản, mật khẩu hay email, không cần mạng. Người đã chơi bản cũ không bị hỏi.
- `WelcomeScreen`, `AvatarPicker` (dùng chung với Hồ sơ); `PlayerData.welcomeDone`.

### Sửa lỗi
- Bàn phím ảo che mất ô đang gõ. Giờ khung chứa ô được đẩy lên trên bàn phím trong lúc gõ (`KeyboardLift`), ở màn hình chào, Hồ sơ và ô nhập mã phòng.
- Bấm Back để đóng bàn phím thì mất chữ vừa gõ và game hỏi thoát hoặc rời màn hình. Giờ Back chỉ đóng bàn phím và giữ nguyên chữ.
- Điện thoại tắt nguồn ngay sau khi lưu có thể để lại file lưu rỗng, mất tên và tiến độ. `SafeFile` giờ ép dữ liệu xuống bộ nhớ trước khi thay file cũ.

### Kết quả kiểm thử ngày 28/12/2026

| Kiểm tra | Kết quả |
|---|---|
| Test EditMode | 1015/1015 đạt |
| Test PlayMode bằng XR Simulation | 118/118 đạt |
| Máy ảo Android 17, bàn phím ảo | Đạt: ô tên và ô mã phòng nằm trên bàn phím; Back chỉ đóng bàn phím và giữ chữ; tên và ảnh được lưu; mở lại game không hỏi lại |
| Máy ảo, tắt nguồn đột ngột ngay sau khi lưu | Đạt 2/2 lần: file lưu và tên mới còn nguyên |
| APK bản máy cũ | Dựng xong, 80,4 MB, 0 lỗi, đạt căn chỉnh 16 KB |
| Điện thoại thật, gõ tiếng Việt kiểu Telex | Chưa thử |

---

## [Chưa phát hành] — Trang web công khai và kiểm tra bảo mật thư viện

### Thêm mới
- `Tools/build_web_pages.py` và `Documentation/Web/`: tạo trang chính sách quyền riêng tư, trang xóa dữ liệu, trang tải marker và trang chủ. Mới tạo trên máy, chưa đăng.

### Thay đổi
- Chính sách quyền riêng tư: ghi rõ Neon giữ lịch sử thay đổi tối đa 6 giờ, người đã gỡ game gửi kèm điểm cao nhất khi yêu cầu xóa; phần tiếng Anh thêm cấp độ và nhiệm vụ.

### Sửa lỗi
- Sửa `privacy.txt` hoặc `licenses.txt` mà quên dựng lại scene thì game vẫn hiện chữ cũ. Đã dựng lại scene và thêm test `Scene_ShowsCurrentDocument` để báo lỗi khi quên.

### Kiểm tra bảo mật thư viện ngày 27/12/2026

| Phần | Kết quả |
|---|---|
| Thư viện của máy chủ (`npm audit`) | 0 lỗ hổng |
| Unity 6000.3.31f1 | Đã có bản vá cho CVE-2025-59489, CVE-2026-111497 (Brotli), CVE-2026-111943 (eMudhra) và CVE-2026-114938 (Java4Shell) |
| Netcode for GameObjects, Unity Transport | Không tìm thấy cảnh báo bảo mật nào được công bố |
| JDK dùng để build | Bản 17.0.9 mượn của Unity 6000.4.7f1 có lỗi Java4Shell. Đã cài JDK 17.0.21.1 cho Unity 6000.3.31f1 và chuyển sang dùng bản này |

### Kết quả kiểm thử ngày 27/12/2026

| Kiểm tra | Kết quả |
|---|---|
| Test EditMode | 1006/1006 đạt |
| Test PlayMode bằng XR Simulation | 115/115 đạt |
| APK bản máy cũ, build bằng JDK 17.0.21.1 | Dựng xong, 80,4 MB, 0 lỗi, có chính sách mới, đạt căn chỉnh 16 KB |
| Điện thoại thật | Chưa thử |

---

## [Chưa phát hành] — Cấp độ và nhiệm vụ hôm nay (chờ kiểm tra trên điện thoại thật)

### Thêm mới
- 20 cấp, năm danh hiệu và ba nhiệm vụ mỗi ngày. Trang chủ hiện cấp và nhiệm vụ, Hồ sơ hiện cấp, màn hình kết quả hiện kinh nghiệm vừa nhận. Chỉ là danh hiệu và màu khung ảnh: sáu súng vẫn mở sẵn.
- `PlayerProgress`, `ProgressionSettings.asset`, `MatchActivity`, `ProgressReport`; `PlayerData.progress`. File lưu cũ đọc được, bắt đầu từ cấp 1.
- `LevelBar`, `QuestRow`, `XpStrip`.

### Sửa lỗi
- Hồ sơ: trên màn hình 4:3, nhãn "Sinh Tồn" bị đè lên con số.

### Kết quả kiểm thử ngày 27/12/2026

Mã đã gộp cả hướng dẫn lần đầu.

| Kiểm tra | Kết quả |
|---|---|
| Test EditMode | 1004/1004 đạt |
| Test PlayMode bằng XR Simulation | 115/115 đạt |
| Đấu Tự Do, Đấu Theo Đội và Sinh Tồn Đồng Đội giữa hai tiến trình Unity trên một máy tính | Đạt: hai bên ra cùng bảng điểm, thấy nhau lệch trung bình dưới 2 cm |
| APK bản máy cũ | Dựng xong, 80,4 MB, 0 lỗi |
| Điện thoại thật | Chưa thử |

---

## [Chưa phát hành] — Hướng dẫn lần đầu (chờ kiểm tra trên điện thoại thật)

### Thêm mới
- Màn hướng dẫn 4 bước hiện trước ván một mình đầu tiên: tìm robot, bắn, bắn vỡ cầu năng lượng, nạp đạn. Bỏ qua được, xem lại được trong Cài đặt. Người đã chơi bản cũ không bị hỏi.
- `TutorialMatch`, `TutorialSteps`, `TutorialOverlay`, `TutorialSettings.asset`, `SurvivalTutorial.asset`; `PlayerData.tutorialDone`.

---

## [Chưa phát hành] — Sinh Tồn một mình (chờ kiểm tra trên điện thoại thật)

### Thêm mới
- Nghỉ AR tự động: sau 60 giây ở menu không có ván và không trong phòng, camera tắt và màn hình được phép tối; khi người chơi chọn chế độ hoặc vào phòng, AR thức lại ngay, không hỏi quyền lại. Ngưỡng lưu ở `ArTrackingSettings._menuIdleRestSeconds`.
- Máy thiếu con quay hồi chuyển được báo ngay là không hỗ trợ AR, thay vì mời cài dịch vụ AR nhiều lần mà không chạy được (gặp trên Galaxy A04s).
- Chế độ Sinh Tồn một mình trong Luyện tập: bấm là chơi ngay, không cần phòng, marker hay Wi-Fi. Robot tới từng đợt mạnh dần; hết máu thì thua; kỷ lục là số đợt đã qua, chỉ lưu trên máy.
- `SurvivalSolo.asset`: đợt 1 có 2 robot, mỗi đợt thêm 0,6 con, tối đa 4 cùng lúc; thời gian giữa hai phát bắn ngắn đi 4% mỗi đợt, không ngắn hơn 40% so với đợt đầu; hồi 20% máu sau mỗi đợt; nghỉ 7 giây; Chỉ Huy mỗi 4 đợt.
- `IMatchSession`, `SoloSession` (nối thẳng `RoomServer` và `RoomClient` trong máy, không mở mạng); `ILocalMatch`, `SoloSurvival` (Begin / Pause / Resume / Suspend / Abandon / Tick / Finished, đếm 3 giây với timeScale 0 khi chơi tiếp).
- `PlayerDataService.SoloSurvivalBestWave`, `PlayerDataService.RecordSoloSurvival`.
- Băng rôn mở đầu ván dùng khóa `survival.solo_briefing`; ô thứ ba trên HUD hiện tổng số robot đã hạ thay cho số người còn đứng.
- Bắn vỡ cầu năng lượng được hồi 10 máu; trúng hai cầu liên tiếp mà chưa bắn vỡ quả nào thì có một dòng nhắc.

### Thay đổi
- Sinh Tồn một mình: đợt 4 không còn là bức tường. Chỉ Huy ra sau cùng, đợt có Chỉ Huy chỉ còn nửa số robot thường, cầu năng lượng trúng mất 15 máu thay vì 20. Sinh Tồn chơi cùng phòng giữ nguyên luật cũ.
- Súng nghiêng ít hơn khi nạp đạn để không che tâm ngắm; nút bắn mờ đi khi đang nạp.

### Kết quả kiểm thử ngày 26/12/2026

| Kiểm tra | Kết quả |
|---|---|
| Test EditMode | 936/936 đạt |
| Test PlayMode bằng XR Simulation | 97/97 đạt, 9 bài mới cho chế độ này |
| APK bản máy cũ | Build xong, 80,3 MB, 0 lỗi |
| Máy ảo Android (không chạy được AR) | Menu, hồ sơ và cảnh báo an toàn hiện đúng; không có AR thì báo rõ, không văng |
| Galaxy J5 Pro — cài đè, menu, hồ sơ, vào màn AR rồi về trang chủ | Đạt, dữ liệu cũ còn nguyên |
| Galaxy J5 Pro — chơi trong AR (27/12/2026) | Đạt: chơi trọn một ván 56 giây, qua 3 đợt, khoảng 30 FPS, không lỗi; chưa thử tạm dừng rồi chơi tiếp |

---

## [Chưa phát hành] — Sửa sau lần chơi thử đầu tiên trên điện thoại thật

### Thêm mới
- Chơi một mình không phải đặt sân: bấm chơi là game tự đặt sân quanh chỗ đang đứng rồi đếm ngược. Chơi nhiều người vẫn quét marker A.
- Bị trúng đạn thì cả màn hình ngả đỏ, kèm vạch cong chỉ hướng bị bắn; sắp hết máu thì viền đỏ nhấp nháy.
- Máy chủ bảng xếp hạng trong `Backend/`, chạy công khai trên Neon với tài khoản database ít quyền.
- Bảng xếp hạng có thẻ **Trên mạng**: 10 người đầu bảng và hạng của mình ở mỗi chế độ tính giờ. Tắt sẵn, hỏi trước khi bật; tắt là xóa tên và điểm trên máy chủ. Mất mạng thì điểm được giữ lại để gửi sau.
- Menu **Xuất giới hạn điểm cho máy chủ**, để máy chủ loại điểm vô lý theo đúng thông số game.
- Ai muốn tự chọn sân thì tạm dừng, bấm Chỉnh sân, rồi quét marker A hoặc bấm Đặt sân ở đây.
- Bảng căn chỉnh có hình marker A, để biết cần quét hình nào.
- `marker-a-man-hinh.html`: hiện marker A đúng cỡ thật trên màn hình laptop khi chưa có máy in.
- `BuildOldPhoneApk`: bản riêng cho máy Android 9, chip 32-bit.

### Thay đổi
- Sân do game tự đặt không vẽ đường viền và không cảnh báo ra khỏi sân, vì game không biết tường ở đâu. Sân tự chọn vẫn có cả hai.
- Mất hẳn vị trí khi đang chơi một mình thì game tự đặt lại sân rồi chơi tiếp ván cũ, không mở bảng căn chỉnh nữa.
- Nút Bắt đầu căn chỉnh đổi tên thành Quét marker A; nút Căn chỉnh lại thành Quét lại marker A.
- Người trùng tên trong phòng được đánh số: Người chơi, Người chơi 2.
- Chỉ quét mặt phẳng ở màn hình căn chỉnh và chỉ nhận diện ảnh khi đang tìm marker, để đỡ tốn máy.
- `ARSmokeTest.unity` và `ShotEffects.prefab` được tạo lại.

### Sửa lỗi
- Dòng báo không thấy marker hiện hai lần.
- Chữ của màn hình phía sau lộ mờ qua nền hộp thoại, đè lên chữ của hộp thoại.
- Tên người chơi do máy chủ phòng gửi tới được lọc lại. Trước đó một bản game bị sửa có thể chèn thẻ định dạng để làm vỡ chữ trên máy khác.

### Kết quả kiểm thử ngày 26/12/2026

| Kiểm tra | Kết quả |
|---|---|
| Test EditMode | 922/922 đạt |
| Test máy chủ bảng xếp hạng trên Postgres thật | 16/16 đạt; chạy thử qua HTTP từ tạo người chơi đến xoá dữ liệu cũng đạt |
| Test PlayMode bằng XR Simulation | 88/88 đạt |
| Bảng xếp hạng từ Unity Editor tới máy chủ thật | Đạt: tạo người chơi, gửi điểm, tải bảng, xóa. **Chưa thử** trên điện thoại thật |
| Hai bản game riêng trên một máy tính | Đạt: cùng bảng điểm, tên hiện là Người chơi và Người chơi 2 |
| Galaxy J5 Pro (Android 9), bản trước khi sửa | Chạy được: nhận marker A, chơi trọn trận 60 giây, vào phòng qua Wi-Fi; menu 60 FPS, lúc tìm marker 28 FPS |
| Galaxy J5 Pro, bản có màn hình đỏ | Cài được, mở tới menu. **Chưa kiểm tra** màn hình đỏ trên máy thật vì cáp USB rớt giữa trận; mới xem qua ảnh chụp XR Simulation |
| Galaxy J5 Pro, bản tự đặt sân | Đạt: bấm CHƠI NGAY, đồng ý cảnh báo là vào trận, không có bước đặt sân. Sân đặt xong trong khoảng 2 giây từ lúc AR chạy, chân mục tiêu nằm trên sàn. Khi đang bắn khoảng 30 FPS, khung chậm nhất 50 ms, pin 30,6 °C. **Chưa kiểm tra** trường hợp mất vị trí giữa trận trên máy này |
| Galaxy J5 Pro, bản liền trước, bắn liên tục 6 phút | Trung bình 29,9 FPS, thấp nhất 26,5; pin từ 28,4 lên 30 °C |

---

## [Chưa phát hành] — M11 Đấu Theo Đội và Sinh Tồn Đồng Đội (chờ hai điện thoại thật)

### Thêm mới
- Chế độ Đấu Theo Đội: Đội Xanh và Đội Cam, điểm tính chung cả đội, đồng đội bắn trúng nhau không mất máu.
- Chế độ Sinh Tồn Đồng Đội: cả phòng cùng chống 5, 8 hoặc 12 đợt robot, mỗi đợt một khó hơn. Có ba loại robot là Trinh Sát, Hộ Vệ và Chỉ Huy. Robot bắn cầu năng lượng bay chậm, bắn vỡ được.
- Ai gục thì đứng dậy ở đợt sau; cả đội cùng gục thì trận kết thúc. Kết quả được huy chương vàng, bạc hoặc đồng theo số đợt đã qua.
- Mũi tên ở mép màn hình chỉ về phía robot ngoài tầm nhìn.
- Hồ sơ ghi đợt cao nhất và số huy chương vàng của Sinh Tồn, cũng chỉ để tự xem.
- Chọn chế độ ở màn hình Tạo phòng; nút Đổi đội ở Phòng chờ; tên đội luôn đi kèm màu.
- Hồ sơ đếm số trận đấu với bạn bè và số trận thắng. Số này chỉ để tự xem, không dùng để trao thưởng.
- `RoomTexts.cs`, `SurvivalDirector.cs`, `SurvivalSettings.asset`, ba prefab robot trong `Prefabs/Survival`, `M11_PLAN.md`.
- Test nhiều tiến trình chạy được cả ba chế độ qua biến `ARLT_VERSUS_MODE`.

### Thay đổi
- Giao thức phòng lên số 2. Hai máy khác giao thức không thấy phòng của nhau.
- `ARSmokeTest.unity` và `ShotEffects.prefab` được tạo lại.
- Bản phát hành luôn được dựng sạch, nên lâu hơn trước (khoảng 4 phút).

### Sửa lỗi
- Bộ đệm dựng cũ có thể để sót một mảnh dữ liệu trong APK, làm game treo ở màn hình tối khi mở. Trình dựng giờ báo lỗi khi gặp file như vậy.
- Chữ trên nút Căn chỉnh lại lấn quá mép ô.
- Số liệu ở Hồ sơ xuống hai dòng trên màn hình 4:3.

### Kết quả kiểm thử ngày 26/12/2026

| Kiểm tra | Kết quả |
|---|---|
| Test EditMode | 857/857 đạt |
| Test PlayMode bằng XR Simulation | 81/81 đạt, gồm một trận Đấu Theo Đội, một trận Sinh Tồn thắng trọn và một trận Sinh Tồn cả đội gục, đều chơi bằng nút bấm |
| Ba bản game riêng trên một máy tính | Đấu Theo Đội 3/3, Sinh Tồn 3/3 đạt: mọi máy có cùng bảng điểm và đều tự hạ được mục tiêu. Trận Sinh Tồn này dùng ít robot và cầu năng lượng nhẹ cho ngắn |
| Giao diện | Đã xem ảnh chụp các màn hình phòng ở 2400×1080 và 1600×1200 |
| APK phát hành | Thành công, 0 lỗi; 51,5 MB |
| Căn chỉnh trang nhớ 16 KB | `check-16kb.py` và `zipalign` đều đạt |
| Máy ảo Pixel 9, OpenGL ES 3, bản phát hành | Đạt: mở game, Cài đặt, nút Back, mở phòng Sinh Tồn. Mới thử tới Phòng chờ, vì máy ảo không có AR |
| Điện thoại thật, Wi-Fi thật | **Chưa kiểm tra** |

### Vấn đề đã biết
- Đội không tự cân lại khi có người rời giữa trận.
- Độ khó của Sinh Tồn mới tính trên giấy, chưa có người chơi thử.

---

## [Chưa phát hành] — M8 và M9 phần A (chờ hai điện thoại thật)

### Thêm mới
- Chơi nhiều người qua Wi-Fi, 2 đến 4 người trong cùng một phòng: màn hình Đấu với bạn bè, Tạo phòng, Phòng chờ.
- Chế độ Đấu Tự Do: 3, 5 hoặc 10 phút, có thể kết thúc sớm khi có người đạt 10 hoặc 20 lần hạ; hồi sinh sau 5 giây; bảng kết quả xếp hạng.
- Thấy đối thủ đúng chỗ trong sân, kèm tên, thanh máu và tia bắn.
- Máy chủ phòng xác nhận từng phát trúng. Người bị rớt mạng tự nối lại trong 60 giây và giữ nguyên điểm.
- Module `Multiplayer`, `MultiplayerSettings.asset`, `RemotePlayer.prefab`; mục 19 của `BUILD_GUIDE.md`; `M8_PLAN.md`.
- Test chạy ba bản game riêng trên một máy tính, mỗi bản có gốc sân AR khác nhau.

### Thay đổi
- Cài Netcode for GameObjects 2.14.0 thay cho kế hoạch dùng Photon.
- Ứng dụng dùng lại quyền `INTERNET`, thêm `CHANGE_WIFI_MULTICAST_STATE`; Unity tự thêm `ACCESS_NETWORK_STATE`. Cả ba không hỏi người chơi. Chính sách quyền riêng tư và bản khai Google Play đã sửa theo.
- `ARSmokeTest.unity` và `ShotEffects.prefab` được tạo lại.

### Sửa lỗi
- Kết nối tới phòng đôi khi treo mãi do lỗi của Unity Transport 2.7.5; game giờ tự thử lại.
- Chữ "Wi-Fi" bị ngắt đôi ở cuối dòng.
- Tên dài và nhãn súng bị tràn hoặc đè lên nhau ở Phòng chờ và bảng kết quả.

### Kết quả kiểm thử ngày 26/12/2026

| Kiểm tra | Kết quả |
|---|---|
| Test EditMode | 835/835 đạt |
| Test PlayMode bằng XR Simulation | 78/78 đạt, gồm trận Đấu Tự Do chơi từ đầu đến cuối bằng nút bấm và Wi-Fi xấu giả lập. Lượt chạy cuối hỏng 2 bài vì bài kiểm tra lấy nhầm bộ hiệu ứng của đối thủ; đã sửa bài kiểm tra và chạy lại nhóm bắn súng: 11/11 |
| Ba bản game riêng trên một máy tính | 3/3 đạt: thấy nhau lệch trung bình 0,02 m, tối đa 0,03 m; ba bảng điểm giống hệt nhau. Căn chỉnh bằng marker giả lập nên chưa nói được gì về độ lệch ngoài đời |
| Giao diện | Đã xem ảnh chụp các màn hình nhiều người ở 2400×1080 và 1600×1200 |
| APK phát hành | Thành công, 0 lỗi; 51,3 MB |
| Căn chỉnh trang nhớ 16 KB | `check-16kb.py` và `zipalign` đều đạt |
| Máy ảo Pixel 9, OpenGL ES 3, bản phát hành | Đạt: vào phòng do máy tính mở bằng mã phòng; mở phòng cho máy tính vào; mất mạng 12 giây và xuống nền 8 giây đều tự nối lại. Mới thử tới Phòng chờ, vì máy ảo không có AR |
| Điện thoại thật, Wi-Fi thật | **Chưa kiểm tra** |

### Vấn đề đã biết
- Chưa đo được hai điện thoại căn marker lệch nhau bao nhiêu. Lệch quá 0,3 m thì ngắm đúng vẫn trượt.
- Chủ phòng có thể gian lận, vì máy đó quyết định kết quả. Kết quả không ghi vào hồ sơ hay bảng xếp hạng.
- Đồ đạc thật không chặn đạn.
- Chủ phòng đưa game xuống nền thì trận của mọi người đứng lại. Tắt hẳn game thì không nối lại được.
- Dữ liệu trong phòng không được mã hóa.

---

## [Chưa phát hành] — M13 phần A (chờ tài khoản Google Play và điện thoại thật)

### Thêm mới
- Build bản phát hành: menu **Build APK phát hành** và **Build AAB cho Google Play**, ký bằng khóa đọc từ biến môi trường.
- Biểu tượng ứng dụng, biểu tượng và ảnh nổi bật cho Google Play.
- Trang Quyền riêng tư trong Cài đặt và ở màn hình cảnh báo an toàn, kèm thông báo về ARCore và liên kết tới chính sách của Google.
- `PRIVACY_POLICY.md`, `STORE_LISTING.md`, `ARCHITECTURE.md`, `GAME_DESIGN.md`, `TECHNICAL_DESIGN.md`, `TEST_PLAN.md`; mục 18 của `BUILD_GUIDE.md`.
- Test đo draw call, tam giác và cấp phát bộ nhớ trong ván.

### Thay đổi
- Menu chạy 60 khung hình/giây thay vì 30.
- Tắt logo Unity lúc khởi động, thay bằng nền tối.
- Bản phát hành không còn quyền `INTERNET` mà Unity tự thêm.
- `ARSmokeTest.unity` và `ShotEffects.prefab` được tạo lại.

### Sửa lỗi
- Xóa dữ liệu trong Cài đặt giờ xóa luôn bản sao của file lưu bị hỏng.
- Rút gọn cảnh báo ra khỏi sân vì bị tràn dòng.

### Kết quả kiểm thử ngày 26/12/2026

| Kiểm tra | Kết quả |
|---|---|
| Test EditMode | 804/804 đạt |
| Test PlayMode bằng XR Simulation | 62/62 đạt |
| APK phát hành | Thành công, 0 lỗi; 48,6 MB; chỉ còn quyền `CAMERA`, `VIBRATE` và một quyền nội bộ |
| AAB | Thành công, 0 lỗi; 44,4 MB; ký bằng **khóa thử tạm thời**, không dùng để tải lên |
| Căn chỉnh trang nhớ 16 KB | Đạt |
| Máy ảo Pixel 9, OpenGL ES 3, bản phát hành | Đạt: khởi động, trang chủ, Cài đặt, Quyền riêng tư, hai liên kết, nút Back, báo thiếu ARCore. Không thử được phần AR |
| Điện thoại thật | **Chưa kiểm tra** |

### Vấn đề đã biết
- Một test căn chỉnh marker hỏng một lần rồi đạt ở mọi lần chạy lại; chưa rõ nguyên nhân.

---

## [Chưa phát hành] — M7 phần A (chờ thử trên điện thoại thật)

### Thêm mới
- Bốn loại mục tiêu mới: bia trượt, quả cầu bay lên xuống, drone bay lượn, hình chiếu lúc hiện lúc tắt. Mỗi loại có máu và điểm riêng.
- Boss xuất hiện ở nửa sau của ván tính giờ: bật khiên theo chu kỳ, bắn cầu năng lượng bay chậm, bắn nhanh hơn khi còn dưới nửa máu. Hạ boss được 500 điểm.
- Bắn vỡ cầu năng lượng được 25 điểm; để nó chạm tới thì mất 25 điểm và mất chuỗi nhân điểm.
- Thanh máu boss, thông báo boss tới và boss bị hạ, mũi tên chỉ mối nguy ngoài khung hình, chớp đỏ khi trúng đạn.
- Bảng kết quả cho biết đã hạ được boss hay chưa.
- Ba mô hình 3D, shader hình chiếu và sáu âm thanh.
- Menu **Dựng lại mục tiêu và boss**; mục 17 của `BUILD_GUIDE.md`.

### Thay đổi
- Điểm hạ mục tiêu tính theo từng loại, không còn 100 điểm cho mọi loại.
- Dải cảnh báo biên sân thấp và mỏng hơn để không che thanh máu boss.
- `ARSmokeTest.unity`, `Drone.prefab` và `Boss.prefab` được tạo lại.

### Kết quả kiểm thử ngày 26/12/2026

| Kiểm tra | Kết quả |
|---|---|
| Biên dịch | 0 lỗi, 0 cảnh báo C# |
| Test EditMode | 802/802 đạt |
| Test PlayMode bằng XR Simulation | 61/61 đạt, gồm một ván 1 phút từ đếm ngược, hạ boss, tới bảng xếp hạng |
| Giao diện | Đã xem ảnh chụp mục tiêu, boss và bảng kết quả ở 2400×1080 và 1600×1200 |
| Build APK phát triển | Thành công, 0 lỗi; APK 75,4 MB |
| Căn chỉnh trang nhớ 16 KB | `check-16kb.py` và `zipalign` đều đạt |
| Máy ảo Pixel 9, OpenGL ES 3 | Đạt: mở ứng dụng, Bảng xếp hạng, nút Back. Không thử được phần AR, nên chưa thấy boss chạy trên Android |
| Điện thoại thật | **Chưa kiểm tra** |

### Vấn đề đã biết
- Độ khó mới tính trên giấy và thử bằng test tự động, chưa có người chơi thật.
- Sáu âm thanh mới chưa ai nghe duyệt.

---

## [Chưa phát hành] — M6 phần A (chờ thử trên điện thoại thật)

### Thêm mới
- 13 màn hình giao diện mới: khởi động, trang chủ, hồ sơ, kho vũ khí, chọn vũ khí, chọn chế độ, bảng xếp hạng, cài đặt, quét môi trường, căn chỉnh sân, chiến đấu, tạm dừng, kết quả. Thêm trang giấy phép và hộp thoại xác nhận.
- Ván Luyện tập 1, 2, 3 phút có đếm ngược, tính giờ, tính điểm, nhân điểm khi hạ liên tiếp. Tập tự do không giới hạn thời gian và không ghi điểm.
- Hồ sơ, cài đặt, hai súng đã chọn và điểm cao được lưu trên máy. File hỏng được giữ lại một bản và báo cho người chơi.
- Nhạc nền ở menu và khi chơi, tiếng bấm nút, rung; chỉnh riêng được âm lượng nhạc và hiệu ứng.
- Chế độ dành cho người thuận tay trái.
- Chữ của các màn hình mới nằm trong `Localization/vi.txt`, sẵn sàng thêm ngôn ngữ khác.
- Nút Back của Android hoạt động ở mọi màn hình; ở trang chủ thì hỏi trước khi thoát.

### Thay đổi
- `ARSmokeTest.unity` được tạo lại với giao diện mới; các màn hình quét, đặt sân và bắn đổi theo.
- Phòng chờ, Tạo phòng và Tham gia phòng chuyển sang M8.
- Khi chơi có tính giờ, chỉ mang hai súng đã chọn.

### Sửa lỗi
- Lần bấm Back đầu tiên sau khi mở ứng dụng bị bỏ qua.

### Kết quả kiểm thử ngày 26/12/2026

| Kiểm tra | Kết quả |
|---|---|
| Biên dịch | 0 lỗi, 0 cảnh báo C# |
| Test EditMode | 780/780 đạt |
| Test PlayMode bằng XR Simulation | 59/59 đạt |
| Giao diện | Đã xem ảnh chụp mọi màn hình ở 2400×1080 và 1600×1200; không có chữ bị cắt hoặc thiếu dấu |
| Build APK phát triển | Thành công, 0 lỗi; APK 75,4 MB |
| Căn chỉnh trang nhớ 16 KB | `check-16kb.py` và `zipalign` đều đạt |
| Máy ảo Pixel 9, OpenGL ES 3 | Đạt: đi qua các menu, trang bị súng, nút Back. Không thử được phần AR |
| Điện thoại thật | **Chưa kiểm tra** |

### Vấn đề đã biết
- Nhạc và tiếng bấm chưa ai nghe duyệt.
- Chữ của các màn hình quét, căn chỉnh và đặt sân (có từ M2, M3) còn nằm trong code, chưa chuyển sang `vi.txt`.

---

## [Chưa phát hành] — M5 phần A (chờ thử trên điện thoại thật)

### Thêm mới
- Mô hình 3D cho sáu súng, bia, drone và boss, dựng bằng script Blender. Drone và boss mới có hình, chưa có luật chơi.
- Súng hiện trước camera; có giật, bộ phận chuyển động khi bắn, tháo lắp băng đạn khi nạp, hạ và nâng súng khi đổi. Phần phát sáng tối đi khi đang nạp và khi mất theo dõi.
- Hiệu ứng mới cho tia laser, chớp đầu nòng, tia lửa, vụ nổ và đạn bay; vẫn nhìn rõ trên tường trắng. Tối đa 288 hạt cùng lúc.
- 14 âm thanh: bắn, nổ, trúng, vỡ, nạp đạn, đổi súng.
- Menu **Dựng lại asset súng** và **Dựng lại tất cả**.
- Mục 15 của `BUILD_GUIDE.md`: các bài thử súng, hiệu ứng và âm thanh trên điện thoại.

### Thay đổi
- Tia và đạn xuất phát từ đúng đầu nòng của mô hình.
- `ARSmokeTest.unity` và `PracticeTarget.prefab` được tạo lại. Vùng trúng đạn của bia giữ nguyên.
- Bộ đệm âm thanh giảm từ 1024 xuống 256 mẫu để tiếng súng bớt trễ.

### Kết quả kiểm thử ngày 26/12/2026

| Kiểm tra | Kết quả |
|---|---|
| Biên dịch | 0 lỗi, 0 cảnh báo C# |
| Test EditMode | 739/739 đạt |
| Test PlayMode bằng XR Simulation | 42/42 đạt |
| Giao diện | Đã xem ảnh chụp cả sáu súng, lúc bắn, nạp và mất theo dõi |
| Build APK phát triển | Thành công, 0 lỗi, 7 cảnh báo (như M1); APK 75,3 MB |
| Căn chỉnh trang nhớ 16 KB | `check-16kb.py` và `zipalign` đều đạt |
| Máy ảo Pixel 9, OpenGL ES 3 | Đạt: mở được và đi tới bước cài dịch vụ ARCore. Không thử được súng và âm thanh |
| Điện thoại thật | **Chưa kiểm tra** |

### Vấn đề đã biết
- Âm thanh được chọn bằng số đo, chưa ai nghe thử.
- Khung số đạn đè lên phần thân súng. Giao diện sẽ được làm lại ở M6.
- Chưa có nhạc nền, chỉnh âm lượng và rung (M6).

---

## [Chưa phát hành] — M4 phần A (chờ thử trên điện thoại thật)

### Thêm mới
- Module `ARLaserTag.Combat`: máu, sát thương, sát thương vụ nổ theo khoảng cách.
- Module `ARLaserTag.Weapons`: thông số súng, nhịp bắn, nạp đạn, đổi súng, tia laser, đạn bay.
- Sáu súng với thông số của M0: Súng Lục, Súng Trường, Súng Bắn Tỉa, Song Súng (tia laser); Súng Plasma, Đại Bác Năng Lượng (đạn bay có vụ nổ). Chưa có mô hình súng.
- Mục tiêu có 100 máu và thanh máu; hết máu thì biến mất rồi xuất hiện lại sau 2 giây.
- Giao diện bắn: tâm ngắm, dấu trúng đạn, nút giữ để bắn, nạp đạn, đổi súng, số đạn, nút dừng.
- Mất theo dõi AR thì khóa bắn và xóa đạn đang bay.
- Mục 14 của `BUILD_GUIDE.md`: các bài thử bắn trên điện thoại.

### Thay đổi
- `ARSmokeTest.unity` và `PracticeTarget.prefab` được tạo lại.
- `Gameplay` được tham chiếu thêm `Combat`.

### Kết quả kiểm thử ngày 25/12/2026

| Kiểm tra | Kết quả |
|---|---|
| Biên dịch | 0 lỗi, 0 cảnh báo C# |
| Test EditMode | 713/713 đạt |
| Test PlayMode bằng XR Simulation | 37/37 đạt |
| Giao diện | Đã xem ảnh chụp ở 2400 × 1080 và 1600 × 1200: đủ dấu, không bị cắt, tâm ngắm nổi rõ trên bia |
| Build APK phát triển | Thành công, 0 lỗi, 7 cảnh báo (như M1); APK 75,3 MB |
| Căn chỉnh trang nhớ 16 KB | `check-16kb.py` và `zipalign` đều đạt |
| Máy ảo Pixel 9, OpenGL ES 3 | Đạt: mở được và đi tới bước cài dịch vụ ARCore. Không thử được phần bắn |
| Điện thoại thật | **Chưa kiểm tra** |

### Vấn đề đã biết
- Đạn bay xuyên qua tường và đồ vật thật vì game không biết chúng ở đâu. Sàn sân thì có chặn đạn.
- Vụ nổ không bị vật khác che chắn.
- Hiệu ứng bắn là hình tạm, chưa có âm thanh và rung; sẽ làm ở M5.

---

## [Chưa phát hành] — M3 phần A (chờ đo trên điện thoại thật)

### Thêm mới
- Module `ARLaserTag.Gameplay`, không phụ thuộc AR: `ArenaLayoutSettings`, `TargetLayout`, `ArenaLayout`, `ArenaSetupFlow`, `ArenaBoundary`, `ArenaBoundaryMonitor`, `ArenaView`, `PracticeTarget`.
- Đặt sân: đường viền trên sàn, chỉnh rộng 2–5 m và dài 2–6 m, xác nhận sân. Kích thước được giữ lại khi phải quét lại marker A.
- Năm mục tiêu tập bắn, tự dàn lại theo kích thước sân. Mục tiêu đứng yên, chưa bắn được.
- Cảnh báo khi sắp ra và khi đã ra khỏi sân.
- Đo độ trôi bằng cách quét lại marker A, ghi vào `arlt-drift.csv`. Chỉ có trong bản phát triển.
- Menu **Dựng lại asset sân**: tạo mesh, vật liệu và prefab mục tiêu bằng code.
- Mục 13 của `BUILD_GUIDE.md`: cách đo độ trôi trên điện thoại.

### Sửa lỗi
- Ở sân nhỏ nhất 2 × 2 m, hai mục tiêu chồng lên nhau. Vị trí mục tiêu đã được dàn lại.
- Đóng scene lúc đang căn chỉnh gây lỗi truy cập giao diện đã bị hủy.
- Cảnh báo "Sắp ra khỏi sân" dùng chữ trắng trên nền cam nên khó đọc. Đã đổi sang chữ đen.
- Bộ test: `ARSmokeTests` để sót camera giả lập, làm phiên AR của lớp test chạy sau không khởi động được.

### Thay đổi
- `ARSmokeTest.unity` được tạo lại để thêm phần đặt sân.

### Kết quả kiểm thử ngày 25/12/2026

| Kiểm tra | Kết quả |
|---|---|
| Biên dịch | 0 lỗi, 0 cảnh báo C# |
| Test EditMode | 656/656 đạt |
| Test PlayMode bằng XR Simulation | 21/21 đạt |
| Giao diện | Đã xem ảnh chụp ở 2400 × 1080 và 1600 × 1200: đủ dấu, không bị cắt |
| Build APK phát triển | Thành công, 0 lỗi, 7 cảnh báo (như M1); APK 75,3 MB |
| Căn chỉnh trang nhớ 16 KB | `check-16kb.py` và `zipalign` đều đạt |
| Máy ảo Pixel 9, OpenGL ES 3 | Đạt: mở được và đi tới bước cài dịch vụ ARCore. Không thử được phần đặt sân |
| Điện thoại thật | **Chưa kiểm tra** |

### Vấn đề đã biết
- XR Simulation không tạo được độ trôi, nên độ trôi thật chưa có số đo.
- Việc nhận diện marker luôn bật để phục vụ đo độ trôi. Cần đo nhiệt độ và tốc độ khung hình trên điện thoại thật.
- Ứng dụng không nhận ra tường và đồ vật; người chơi phải tự chỉnh sân cho vừa phòng.

---

## [Chưa phát hành] — M2 phần A (chờ đo trên điện thoại thật)

### Thêm mới

#### Căn chỉnh sân bằng marker
- Luồng căn chỉnh: quét marker A để đặt gốc và hướng sân, quét marker B để đo sai số thật so với thước dây.
- `ARLaserTag.Core`: trạng thái căn chỉnh, `ArenaFrame` (đổi tọa độ thế giới ↔ sân), `CalibrationQuality`, `MarkerCheckResult` và các interface `IArenaCoordinateSystem`, `IArenaCalibrationService`, `IArPlaneService`.
- `ARLaserTag.AR`: `CalibrationFlow`, `PoseSampleFilter`, `ArenaCalibration`, `ArenaCalibrationBehaviour`, `ArenaCoordinateSystem`, `ARMarkerTracker`, `ARAnchorProvider`, `ArPlaneDetector`, `CalibrationSettings`.
- Gốc sân gắn với `ARAnchor` và được đọc lại mỗi khung hình. Mất theo dõi thì tọa độ sân bị đánh dấu không đáng tin cho tới khi phục hồi hoặc quét lại.
- Giao diện: `CalibrationPanel`, `CalibrationText`. Màn hình ghi riêng độ dao động mẫu và sai số thật.
- `MeasurementLog`: ghi từng lần đo marker B vào file CSV, chỉ có trong bản phát triển.

#### Marker và công cụ
- `ArenaMarker_A.png`, `ArenaMarker_B.png`, `ArenaMarkerLibrary.asset` và file in `Documentation/Print/arena-markers-a4.pdf`.
- `Tools/generate_markers.py`: tạo và kiểm tra marker.
- Menu **Tạo thư viện marker** và **Tạo phòng thử marker**.
- Mục 12 của `BUILD_GUIDE.md`: cách in, dán và đo.

### Sửa lỗi
- Tắt `ARSessionManager` lúc đang kiểm tra hoặc cài dịch vụ AR làm lần chạy sau treo mãi ở bước kiểm tra. Việc kiểm tra và cài đặt nay luôn chạy hết nhờ `DetachedRoutine`.
- Tắt `ARSessionManager` hoặc `ARTrackingMonitor` giữa chừng không báo ra ngoài và giữ trạng thái cũ (việc chuyển từ M1).
- Dòng chẩn đoán hiển thị số theo ngôn ngữ của máy, nên dấu thập phân có thể lẫn với dấu ngăn cách tọa độ. Mọi số trên màn hình nay dùng dấu phẩy thập phân nhờ `UiNumberFormat`.
- Marker chập chờn làm bộ đếm 30 giây chạy lại từ đầu, nên việc quét có thể không bao giờ dừng. Thời gian nay tính từ lúc bấm nút.

### Thay đổi
- `ARSmokeTest.unity` được tạo lại để thêm phần căn chỉnh.
- Phần khởi tạo XR Simulation của test tách ra `XrSimulationFixture` để dùng chung.

### Kết quả kiểm thử ngày 25/12/2026

| Kiểm tra | Kết quả |
|---|---|
| Biên dịch | 0 lỗi, 0 cảnh báo C# |
| Test EditMode | 614/614 đạt |
| Test PlayMode bằng XR Simulation | 17/17 đạt |
| Chất lượng marker theo `arcoreimg` | A 100/100, B 100/100 (Google khuyên từ 75) |
| Build APK phát triển | Thành công, 0 lỗi, 7 cảnh báo (như M1); APK 75,3 MB |
| Căn chỉnh trang nhớ 16 KB | `check-16kb.py` và `zipalign` đều đạt |
| Máy ảo Pixel 9, Android 17, OpenGL ES 3 | Đạt: mở được, cảnh báo an toàn, đi tới bước cài dịch vụ ARCore. Không thử được phần căn chỉnh |
| Điện thoại thật | **Chưa kiểm tra** |

### Vấn đề đã biết
- Chưa có số đo nào trên điện thoại thật. Các ngưỡng trong `CalibrationSettings.asset` vẫn là ước lượng, sẽ chỉnh sau phần B.
- XR Simulation luôn báo theo dõi tốt, nên việc mất và phục hồi theo dõi mới được thử bằng bản giả.
- Marker B phải nằm thẳng trước, sau, trái hoặc phải marker A và cùng chiều với A. Ứng dụng tự chọn hướng gần nhất, nên đặt B ở góc chéo sẽ cho ra sai số lớn.

---

## [Chưa phát hành] — M1 (chờ kiểm tra trên điện thoại thật)

### Thêm mới

#### Hệ thống tệp và tài liệu
- `CLAUDE.md`: quy trình làm việc, quy tắc phê duyệt, hành động bị cấm, kiến trúc module và lệnh thường dùng cho mọi phiên Claude Code.
- `.gitignore`: loại trừ `Library/`, `Temp/`, `Obj/`, `Logs/`, `UserSettings/`, `Builds/`, `MemoryCaptures/`, `Recordings/`, file IDE, APK/AAB, keystore và secret; giữ nguyên `.meta`, `Packages/` và `ProjectSettings/`.
- `.gitattributes`: chuẩn hoá dấu ngắt dòng LF; UnityYAMLMerge cho scene/prefab/asset/controller; Git LFS cho file nhị phân (fbx, blend, png, psd, tga, wav, mp3, ogg, ttf, otf, dll, so, aar); file `.asset` text-serialized không vào LFS.
- `Documentation/ROADMAP.md`: lộ trình M0–M14 với tiêu chí nghiệm thu.
- `Documentation/PACKAGE_MANIFEST.md`: danh sách package theo milestone, phiên bản kế hoạch, giấy phép.
- `Documentation/BUILD_GUIDE.md`: hướng dẫn cài Editor, cài module Android, dùng lại SDK/NDK từ 6000.4, bật USB debugging, cấu hình project, build APK, cài lên máy, đọc logcat, danh sách kiểm tra M1 trên thiết bị, kiểm tra 16 KB, xử lý sự cố.
- `Documentation/ASSET_INVENTORY.md`: danh sách asset, nguồn và giấy phép.
- `Documentation/CHANGELOG.md`: file nhật ký này.

#### Assembly và core script
- `Assets/_Project/Scripts/Core/ARLaserTag.Core.asmdef`: assembly Core, không phụ thuộc gì.
- `Assets/_Project/Scripts/Core/ArSessionPhase.cs`: enum các bước của phiên AR.
- `Assets/_Project/Scripts/Core/ArFailureReason.cs`: enum lý do phiên AR thất bại.
- `Assets/_Project/Scripts/Core/TrackingStatus.cs`: struct `TrackingStatus` với `TrackingQuality` và `TrackingIssue`.
- `Assets/_Project/Scripts/Core/IArSessionService.cs`: interface dịch vụ phiên AR.
- `Assets/_Project/Scripts/Core/ITrackingMonitor.cs`: interface giám sát chất lượng tracking.

#### Chức năng chạy trong ứng dụng
- `ARLaserTag.Utilities`: `FrameRateCounter`.
- `ARLaserTag.AR`: `ArSessionFlow` (máy trạng thái thuần C#), `ARSessionManager`, `ARTrackingMonitor`, `TrackingStatusMapper`, `TrackingStatusFilter`, `CameraPermission`, `ArTrackingSettings`.
- `ARLaserTag.Bootstrap`: `AppBootstrap`, `ArStatusText`, `SafetyWarningPanel`, `SessionStatusPanel`, `SafeAreaFitter`.
- `Assets/_Project/Scenes/ARSmokeTest.unity`: scene thử tối giản.
- `Assets/_Project/ScriptableObjects/ArTrackingSettings.asset`: cài đặt tracking mặc định.
- `Assets/_Project/Art/Fonts/ARLaserTag_Vi.asset`: font có đủ chữ tiếng Việt, tạo từ LiberationSans (SIL OFL).
- `Assets/TextMesh Pro/`: TMP Essential Resources đi kèm package uGUI của Unity, đã bỏ bộ ảnh EmojiOne vì giấy phép thương mại không rõ.

#### Công cụ và kiểm thử
- `ARLaserTag.Editor`: `ProjectConfigurator`, `SmokeTestSceneBuilder`, `AndroidBuilder` (menu **AR Laser Tag** và lệnh batch mode).
- `Tools/check-16kb.py`: kiểm tra căn chỉnh trang nhớ 16 KB trong APK.
- `Tests/EditMode`: test cho máy trạng thái, bộ lọc tracking, chuỗi tiếng Việt, bộ đếm FPS và quy tắc kiến trúc.
- `Tests/PlayMode`: ba kịch bản chạy bằng XR Simulation (chạy trọn luồng, quyền bị chặn, từ chối rồi cấp quyền).

### Kết quả kiểm thử ngày 25/12/2026

| Kiểm tra | Kết quả |
|---|---|
| Biên dịch | 0 lỗi, 0 cảnh báo C# |
| `ProjectConfigurator.ConfigureAll()` | Đạt |
| Test EditMode | 156/156 đạt |
| Test PlayMode bằng XR Simulation | 3/3 đạt |
| Build APK phát triển | Thành công, 0 lỗi, 7 cảnh báo; APK 71,7 MB |
| Căn chỉnh trang nhớ 16 KB | `check-16kb.py` và `zipalign` đều đạt |
| Máy ảo Pixel 9, Android 17, trang nhớ 16 KB, OpenGL ES 3 | Đạt phần giao diện và báo lỗi; bảng chi tiết ở mục 7.1 của `BUILD_GUIDE.md` |
| Điện thoại thật | **Chưa kiểm tra** |

Sáu trong bảy cảnh báo khi build nói về thư mục trùng lặp trong bộ Android SDK của Unity 6000.4.7f1, không liên quan đến code của dự án. Cảnh báo còn lại do plugin ARCore tự sửa một file mẫu dùng để test trong package của nó (`TestReferenceImageLibrary.asset`); file này không có trong APK.

### Vấn đề đã biết
- Bản Development sập trên máy ảo Android khi dùng Vulkan, do trình điều khiển Vulkan của máy ảo. Cách mở bằng OpenGL ES 3 ở mục 7.1 của `BUILD_GUIDE.md`.
- Hộp thoại xin quyền camera, hình camera AR, Vulkan và `GameActivity` chưa được kiểm tra trên điện thoại thật.
- Giữ sáng màn hình khi AR đang chạy mới được kiểm tra bằng test PlayMode; nút "Mở Cài đặt" mới được kiểm tra phần hiển thị. Cả hai cần thử trên điện thoại thật.

### Thay đổi cấu hình dự án
- Application ID: `com.arlasertag.prototype` (tạm thời; sẽ đổi trước M13).
- Android API tối thiểu: 25 → 29 (bắt buộc cho ARCore Required với Vulkan).
- Android API mục tiêu: tự động → 36.
- Nền tảng: Windows → Android.
- Scripting Backend: IL2CPP (giữ nguyên).
- Architecture: ARM64 (giữ nguyên).
- Application Entry Point: GameActivity (thử trước; đổi sang Activity nếu không tương thích ARCore).
- XR Management: ARCore cho Android, XR Simulation cho Editor.
- Hướng màn hình: khóa nằm ngang (Landscape Left).
- Mobile_Renderer: thêm `ARBackgroundRendererFeature` và `ARCommandBufferSupportRendererFeature`; PC_Renderer: thêm `ARBackgroundRendererFeature`.

### Package cài mới ở M1
- `com.unity.xr.arfoundation` 6.3.5
- `com.unity.xr.arcore` 6.3.5
- `com.unity.xr.management` 4.6.1 (tự cài theo AR Foundation)
- `com.unity.xr.core-utils` 2.6.0 (tự cài theo ARCore)
- `com.unity.mobile.android-logcat` 1.5.0

---

## [Tiền M0] — Lịch sử thay đổi trước khi lập báo cáo kiểm tra

### Thay đổi (ghi nhận trong mục 1.4 của M0_PROJECT_AUDIT.md)

Mục này nói về **project cũ** `AR_LASER_TAG` (Unity 6000.4.7f1), không phải project hiện tại. Phiên bản package đang dùng xem ở `PACKAGE_MANIFEST.md`.

Các thay đổi sau xảy ra trước khi M0 được thực hiện, do yêu cầu sửa lỗi biên dịch `CS0117: 'BuildTarget' does not contain a definition for 'ReservedCFE'`:

- `com.unity.inputsystem`: 1.12.0 → 1.19.0
- `com.unity.timeline`: 1.8.6 → 1.8.12

Ngoài ra, `com.unity.ai.navigation` đã ở phiên bản 2.0.17 mà không rõ ai cập nhật; có thể đã cập nhật qua Package Manager trong cùng thời điểm.

---

*Định dạng: `## [phiên bản] — Tên milestone (ngày)`. Phần "Chưa phát hành" được đổi tên khi phát hành.*
