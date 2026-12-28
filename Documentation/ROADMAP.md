# Lộ trình triển khai — AR Laser Tag

Nguồn gốc: sao chép từ mục 10 của `M0_PROJECT_AUDIT.md`. Mỗi milestone kết thúc bằng báo cáo. Ngày 25/12/2026 Developer đã duyệt trước toàn bộ các milestone, nên không phải chờ duyệt từng bước.

**Trạng thái hiện tại:** M0 đã được phê duyệt ngày 25/12/2026. M1, phần A của M2 đến M9 và M13, và M11 đã xong phần code và kiểm thử trên máy tính. Ngày 26/12/2026 bản thử chạy được trên một Galaxy J5 Pro: nhận marker, chơi trọn một trận, vào phòng qua Wi-Fi. Khi đang bắn máy này giữ khoảng 30 FPS. Còn thiếu: đo độ trôi, đo nóng máy lâu, và trận thật giữa hai điện thoại.

---

## Trạng thái kiểm thử

| Trạng thái | Bằng chứng cần có |
|---|---|
| `IMPLEMENTED` | Code đã viết |
| `COMPILED` | Unity biên dịch, Console 0 lỗi, 0 cảnh báo |
| `UNIT TESTED` | Test EditMode chạy và đạt |
| `PLAYMODE TESTED` | Test PlayMode hoặc XR Simulation chạy và đạt |
| `DEVICE VERIFIED` | Chạy trên điện thoại thật; phải có ảnh, video hoặc log |
| `PRODUCTION READY` | Đạt cả hiệu năng, ổn định và nghiệm thu milestone |

---

## M0 — Kiểm tra chỉ đọc

**Trạng thái:** HOÀN THÀNH — được phê duyệt ngày 25/12/2026

**Mục tiêu:** Đọc toàn bộ project và môi trường, lập báo cáo kiểm tra.

**Tiêu chí nghiệm thu:** Báo cáo `M0_PROJECT_AUDIT.md` được phê duyệt.

**Phạm vi M0:** Chỉ đọc. Không cài package, không tải asset, không tạo hoặc sửa scene, không viết gameplay code, không chạy build. File duy nhất tạo ra là báo cáo.

---

## M1 — AR Foundation và build Android

**Trạng thái:** ĐANG THỰC HIỆN (bắt đầu 25/12/2026) — chờ kiểm tra trên điện thoại thật

**Mức kiểm thử đã đạt:** `PLAYMODE TESTED` (XR Simulation). Chưa `DEVICE VERIFIED`. Máy ảo chỉ xác nhận được giao diện và nhánh báo lỗi; xem mục 7.1 của `BUILD_GUIDE.md`.

**Mục tiêu:** Một APK chạy trên điện thoại thật, hiển thị hình camera và theo dõi vị trí.

**Các bước kỹ thuật:**
1. Cài Unity 6000.3.31f1 kèm module Android; tạo project URP mới tại `C:\Workspace\ARLaserTag`.
2. Khởi tạo Git repository trên máy, cấu hình `.gitignore` và Git LFS.
3. Cài AR Foundation 6.3.5 và ARCore 6.3.5 qua Package Manager.
4. Chuyển sang nền tảng Android; đặt API tối thiểu 29, API mục tiêu 36; bật AR Required; khóa hướng màn hình.
5. Thêm `ARBackgroundRendererFeature` và `ARCommandBufferSupportRendererFeature` vào `Mobile_Renderer`.
6. Chạy `ProjectConfigurator.ConfigureAll()`.
7. Chạy `SmokeTestSceneBuilder.Build()` để tạo scene thử.
8. Build APK phát triển bằng `AndroidBuilder.BuildDevelopmentApk()`.
9. Cài APK lên điện thoại qua USB; đọc logcat lọc theo `[ARLT]`.
10. Kiểm tra căn chỉnh trang nhớ 16 KB bằng `Tools/check-16kb.py`.

**Tiêu chí nghiệm thu:**
- APK cài được lên điện thoại (không lỗi khi cài).
- Ứng dụng mở, hiện cảnh báo an toàn bằng tiếng Việt.
- Người dùng chấp nhận, ứng dụng xin quyền camera.
- Sau khi cấp quyền, hiển thị hình camera thật và trạng thái theo dõi AR bằng tiếng Việt.
- Khi di chuyển điện thoại, trạng thái cập nhật đúng (Đang khởi tạo → Theo dõi tốt).
- Log `[ARLT]` xuất hiện đúng lúc thay đổi trạng thái (không log mỗi frame).
- Console Unity 0 lỗi, 0 cảnh báo khi biên dịch.

**Kế hoạch kiểm thử:**

| Bước | Trạng thái đạt được |
|---|---|
| Unity biên dịch, Console 0 lỗi | COMPILED |
| Test EditMode cho logic trạng thái phiên AR | UNIT TESTED |
| Chạy scene với XR Simulation trong Editor | PLAYMODE TESTED |
| Cài APK, thấy camera, di chuyển và quan sát theo dõi, lưu log | DEVICE VERIFIED |

**Rủi ro M1:**
- `GameActivity` không tương thích ARCore → thử chuyển sang `Activity`.
- Camera đen trên Vulkan → thử OpenGLES3.
- Điện thoại không có trong danh sách hỗ trợ ARCore → không làm gì được.
- Lỗi Gradle khi build → xem log và cập nhật cấu hình Gradle.

---

## M2 — Theo dõi, mặt phẳng, căn chỉnh marker

**Trạng thái:** PHẦN A XONG, CHỜ PHẦN B (kế hoạch: `M2_PLAN.md`)

| Phần | Nội dung | Trạng thái |
|---|---|---|
| A | Code, marker, file in, kiểm thử trên máy tính, APK | `PLAYMODE TESTED` |
| B | In marker, đo bằng thước trên điện thoại thật, chỉnh ngưỡng | CHƯA BẮT ĐẦU (cần điện thoại hỗ trợ ARCore) |

**Mục tiêu:** Phát hiện mặt phẳng; quét marker để lấy gốc tọa độ sân; đo và ghi nhận sai số.

**Tiêu chí nghiệm thu** (chưa tiêu chí nào đạt, vì đều cần đo trên điện thoại thật):
- Có bảng sai số đo bằng thước (vị trí và góc xoay tại cự ly tối thiểu 5 m).
- Mất theo dõi AR được phát hiện và phục hồi đúng cách.
- Marker A4 được nhận diện ổn định ở khoảng cách và góc hợp lý.

**Đã làm ngày 26/12/2026:** nhận diện marker chỉ bật khi đang tìm hoặc lấy mẫu, và bỏ qua vị trí cũ khi bật lại. Vẫn cần đo nhiệt và FPS trên điện thoại.

**Việc chuyển từ M1 (đã xử lý ở phần A):** khi `ARSessionManager` hoặc `ARTrackingMonitor` bị tắt giữa chừng, trạng thái về lại ban đầu và có sự kiện báo ra ngoài.

---

## M3 — Đặt sân và mục tiêu

**Trạng thái:** PHẦN A XONG, CHỜ PHẦN B (kế hoạch: `M3_PLAN.md`)

| Phần | Nội dung | Trạng thái |
|---|---|---|
| A | Sân, mục tiêu, cảnh báo biên, đo độ trôi, kiểm thử trên máy tính, APK | `PLAYMODE TESTED` |
| B | Đi quanh mục tiêu và đo độ trôi trên điện thoại thật | CHƯA BẮT ĐẦU (cần điện thoại hỗ trợ ARCore) |

**Mục tiêu:** Người chơi đặt sân đấu bằng marker; mục tiêu ở đúng vị trí khi đi quanh.

**Tiêu chí nghiệm thu:**
- Mục tiêu giữ nguyên vị trí trong hệ tọa độ sân khi người chơi đi quanh (đạt trong XR Simulation, chưa kiểm tra trên điện thoại).
- Đo được độ trôi (drift) của tọa độ theo thời gian.

---

## M4 — Bắn và trúng đạn

**Trạng thái:** PHẦN A XONG, CHỜ PHẦN B (kế hoạch: `M4_PLAN.md`)

| Phần | Nội dung | Trạng thái |
|---|---|---|
| A | Sáu súng, hai cơ chế bắn, nạp đạn, đổi súng, giao diện bắn, kiểm thử trên máy tính, APK | `PLAYMODE TESTED` |
| B | Cảm giác ngắm, độ trễ và FPS khi bắn trên điện thoại thật | CHƯA BẮT ĐẦU (cần điện thoại hỗ trợ ARCore) |

**Mục tiêu:** Hai cơ chế bắn hoạt động; nạp đạn và đổi súng; unit test đầy đủ.

**Tiêu chí nghiệm thu:**
- Raycast và đạn bay đều hoạt động và trúng đúng mục tiêu.
- Nạp đạn hoạt động đúng thời gian.
- Đổi súng hoạt động.
- Unit test cho sát thương và cơ chế đạn chạy và đạt.

---

## M5 — 6 súng, animation, VFX, âm thanh

**Trạng thái:** PHẦN A XONG, CHỜ PHẦN B (kế hoạch: `M5_PLAN.md`)

| Phần | Nội dung | Trạng thái |
|---|---|---|
| A | Mô hình, chuyển động, hiệu ứng, âm thanh, kiểm thử trên máy tính, APK | `PLAYMODE TESTED` |
| B | FPS, độ trễ âm thanh, cỡ súng và độ nổi của hiệu ứng trên điện thoại thật | CHƯA BẮT ĐẦU (cần điện thoại hỗ trợ ARCore) |

**Mục tiêu:** Đủ 6 khẩu súng có model, animation, VFX và âm thanh; có mẫu bia, drone và boss.

**Tiêu chí nghiệm thu:**
- Đủ 6 súng trong project và chạy được trên điện thoại thật.
- Mỗi súng đúng ngân sách đồ họa (< 6.000 tam giác, 1–2 material, texture ≤ 1024).
- Có mẫu bia, drone và boss; giấy phép đã ghi vào `ASSET_INVENTORY.md`.
- Animation, VFX và âm thanh bắn/nạp đạn không làm tụt dưới 30 FPS.

---

## M6 — 16 màn hình giao diện, nhạc nền

**Trạng thái:** PHẦN A XONG, CHỜ PHẦN B (kế hoạch: `M6_PLAN.md`)

| Phần | Nội dung | Trạng thái |
|---|---|---|
| A | 13 màn hình, lưu dữ liệu, ván chơi có tính giờ và điểm, nhạc, tiếng bấm, rung, kiểm thử trên máy tính, APK | `PLAYMODE TESTED` |
| B | Dễ chạm, đọc rõ ngoài sáng, âm lượng, rung trên điện thoại thật; nghe duyệt nhạc | CHƯA BẮT ĐẦU |

Phòng chờ, Tạo phòng và Tham gia phòng chuyển sang M8, vì chưa có mạng thì các nút ở đó không có chức năng.

**Mục tiêu:** Đủ 16 màn hình UI; tiếng Việt không lỗi font; nhạc nền có giấy phép.

**Tiêu chí nghiệm thu:**
- Mọi nút bấm có chức năng hoặc không hiển thị (không có nút chết).
- Tiếng Việt có dấu hiển thị đúng trên mọi màn hình.
- Nhạc nền có giấy phép rõ ràng (CC0 hoặc tương đương), ghi vào `ASSET_INVENTORY.md`, và chỉnh được âm lượng.

---

## M7 — Hoàn thiện chế độ Luyện Tập Bắn Súng

**Trạng thái:** PHẦN A XONG, CHỜ PHẦN B (kế hoạch: `M7_PLAN.md`)

| Phần | Nội dung | Trạng thái |
|---|---|---|
| A | Năm loại mục tiêu, boss, điểm theo loại, kiểm thử trên máy tính, APK | `PLAYMODE TESTED` |
| B | Độ khó, an toàn khi có đạn bay tới, FPS khi có boss trên điện thoại thật | CHƯA BẮT ĐẦU |

**Mục tiêu:** Chơi trọn vẹn chế độ đơn người từ mở ứng dụng đến kết quả.

**Tiêu chí nghiệm thu:**
- Chơi hết một phiên Luyện Tập Bắn Súng mà không có lỗi.
- Có boss xuất hiện và hành vi đúng thiết kế.
- Điểm được tính và hiển thị đúng.
- Điểm cao được lưu và hiển thị khi mở lại (lưu cục bộ).

---

## M8 — Kiến trúc multiplayer

**Trạng thái:** PHẦN A XONG TRÊN MÁY TÍNH, chờ hai điện thoại (`M8_PLAN.md`)

**Phụ thuộc:** Hai điện thoại thật. Developer đã duyệt dùng Netcode for GameObjects qua Wi-Fi thay cho Photon (26/12/2026), nên không cần tài khoản.

**Mục tiêu:** Hai máy vào chung phòng và thấy vị trí của nhau.

**Tiêu chí nghiệm thu:**
- Hai điện thoại vào chung phòng và thấy vị trí nhau trong hệ tọa độ sân đấu.
- Vị trí được đồng bộ với độ trễ chấp nhận được trong mạng LAN.

---

## M9 — Chế độ Đấu Tự Do

**Trạng thái:** PHẦN A XONG TRÊN MÁY TÍNH, chờ hai điện thoại (`M8_PLAN.md`)

**Phụ thuộc:** M8 hoàn thành; hai điện thoại thật.

**Mục tiêu:** Trận nhiều người hoàn chỉnh; xác thực trúng đạn; kết nối lại được.

**Tiêu chí nghiệm thu:**
- Trận Đấu Tự Do nhiều người chơi hoàn chỉnh từ đầu đến cuối không có lỗi.
- Trúng đạn được máy chủ phòng xác thực.
- Mất kết nối và kết nối lại hoạt động không mất trận.

---

## M10 — Backend

**Trạng thái:** `PLAYMODE TESTED` với máy chủ giả; từ Unity Editor đã gửi điểm, tải bảng và xóa được trên máy chủ thật đang chạy công khai. Bản Android trên máy ảo đã tải được bảng, báo đúng khi mất mạng và tắt được. Từ 28/12/2026 ai cũng xem được bảng chung, kể cả khi chưa tham gia. Chưa thử gửi điểm từ điện thoại thật. Chi tiết ở `M10_PLAN.md`.

**Phụ thuộc:** Tài khoản Neon. Developer chọn Neon thay cho Unity Gaming Services ngày 26/12/2026.

**Mục tiêu:** Người chơi thấy điểm luyện tập của mình so với người khác; không có mạng vẫn chơi được đầy đủ.

**Tiêu chí nghiệm thu:**
- Ai cũng xem được bảng xếp hạng chung. Đồng ý tham gia là có người chơi ẩn danh, không phải đăng ký.
- Bảng hiện đúng 50 người đầu và hạng của mình; màn hình kết quả báo hạng sau mỗi ván tính giờ.
- Client bị sửa không ghi được điểm vượt giới hạn của luật chơi.
- Xóa được dữ liệu trên mạng ngay trong game.
- Mất mạng hoặc máy chủ lỗi không làm hỏng trận.

---

## M11 — Chế độ Đấu Theo Đội và Sinh Tồn Đồng Đội

**Trạng thái:** Cả hai chế độ `PLAYMODE TESTED`, chưa thử trên điện thoại thật. Kế hoạch ở `M11_PLAN.md`.

**Mục tiêu:** Hai chế độ chơi nhóm hoàn chỉnh.

**Tiêu chí nghiệm thu (nghiệm thu riêng từng chế độ):**

*Đấu Theo Đội:*
- Chơi hết một trận Đấu Theo Đội không có lỗi.
- Đội thắng được xác định đúng.
- Kết quả trận được lưu và hiển thị đúng.

*Sinh Tồn Đồng Đội:*
- Chơi hết một trận Sinh Tồn Đồng Đội không có lỗi.
- Đếm đúng số người còn sống.
- Điều kiện thua (tất cả người trong đội đã chết) kích hoạt đúng lúc và kết thúc trận.

---

## Sinh Tồn một mình (thêm sau M11)

**Trạng thái:** `PLAYMODE TESTED`; đã chơi trọn ván trên Galaxy J5 Pro ngày 27/12/2026, còn các mục ST chưa đạt trong `TEST_PLAN.md`

Chế độ trong Luyện tập, không cần phòng hay marker. Dùng lại robot và luật Sinh Tồn; số cân bằng riêng trong `SurvivalSolo.asset`.

**Kế hoạch kiểm thử:**

| Bước | Trạng thái |
|---|---|
| Unity biên dịch, build APK 0 lỗi | Đạt ngày 26/12/2026 |
| Test EditMode (luật đợt, hồi máu, kỷ lục) | Đạt; cả bộ 936/936 |
| Test PlayMode — chơi trọn ba đợt bằng nút bấm | Đạt; cả bộ 97/97 |
| Test PlayMode — tạm dừng, đếm ngược 3 giây, chơi tiếp | Đạt |
| Điện thoại thật — một điện thoại, chơi hết đợt 1 | Đạt ngày 27/12/2026 trên Galaxy J5 Pro (qua 3 đợt) |

---

## Màn hình chào, hướng dẫn lần đầu, cấp độ và nhiệm vụ hằng ngày (thêm sau M11)

**Trạng thái:** `PLAYMODE TESTED`, chưa thử trên điện thoại thật: ST-12 đến ST-15 trong `TEST_PLAN.md`

Luật và con số ở `GAME_DESIGN.md`. Không thêm package, không tải asset.

---

## M12 — Tối ưu và kiểm thử

**Trạng thái:** CHƯA BẮT ĐẦU phần đo trên điện thoại. Đã có số đo trong Editor và test canh ngưỡng, xem `TECHNICAL_DESIGN.md`.

**Mục tiêu:** Đạt FPS mục tiêu ổn định; không quá nhiệt sau 15 phút.

**Tiêu chí nghiệm thu:**
- Đạt 60 FPS trên máy khá và 30 FPS trên máy yếu (đo bằng Unity Profiler trên thiết bị).
- Phiên chơi 15 phút không tụt FPS do nhiệt.
- Có số liệu profiling (draw call, tam giác, bộ nhớ) ghi vào tài liệu.

---

## M13 — Bản phát hành thử

**Trạng thái:** PHẦN A XONG, CHỜ PHẦN B (kế hoạch: `M13_PLAN.md`)

| Phần | Nội dung | Trạng thái |
|---|---|---|
| A | Build APK và AAB phát hành, biểu tượng, trang quyền riêng tư, nội dung cho Google Play, kiểm thử trên máy tính và máy ảo | `PLAYMODE TESTED` |
| B | Khóa ký thật, ID ứng dụng, trang chính sách công khai, ảnh chụp màn hình, thử kín | CHƯA BẮT ĐẦU (cần tài khoản Google Play) |

**Phụ thuộc:** Tài khoản Google Play Console (25 USD); trang chính sách quyền riêng tư công khai.

**Mục tiêu:** AAB ký hợp lệ, sẵn sàng cho closed test.

**Tiêu chí nghiệm thu:**
- File AAB ký với Play App Signing.
- Vượt kiểm tra trang nhớ 16 KB (tất cả `.so` đạt `2**14`).
- Đủ hồ sơ: Data safety form, phân loại IARC, chính sách quyền riêng tư.
- Closed test được tạo và ít nhất một người thử cài được.

---

## M14 — Google Play

**Trạng thái:** CHƯA BẮT ĐẦU. Đã soạn sẵn các trang web công khai (IMPLEMENTED), chưa đăng.

**Phụ thuộc:** M13 hoàn thành; 12 người thử liên tục 14 ngày.

**Mục tiêu:** Ứng dụng được phát hành trên Google Play.

**Tiêu chí nghiệm thu:**
- Đủ 12 người thử trong 14 ngày (yêu cầu tài khoản cá nhân mới).
- Ứng dụng vượt qua quá trình duyệt của Google Play.
- Ứng dụng có thể tải về từ Google Play Store.

---

*Tài liệu này được cập nhật sau mỗi milestone. Không chỉnh sửa trực tiếp — cập nhật qua báo cáo milestone.*
