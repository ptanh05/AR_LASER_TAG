# Kế hoạch M2 — Mặt phẳng, marker và gốc tọa độ sân

**Trạng thái:** ĐÃ PHÊ DUYỆT ngày 25/12/2026. Phần A xong, mức `PLAYMODE TESTED`. Phần B chờ điện thoại thật.

---

## 1. Mục tiêu

- Phát hiện sàn nhà.
- Quét một marker in giấy để đặt gốc tọa độ sân (`ArenaCoordinateSystem`). Mọi gameplay từ M3 dùng hệ tọa độ này.
- Đo được sai số thật bằng một marker thứ hai đặt cách marker gốc 5 m theo thước.
- Mất theo dõi AR thì báo cho người chơi và phục hồi đúng cách.

M2 chia làm hai phần vì chưa có điện thoại:

| Phần | Nội dung | Khi nào làm |
|---|---|---|
| **A** | Code, marker, giao diện, test trên máy tính, APK | Ngay sau khi duyệt |
| **B** | Bảng sai số đo bằng thước, thử che camera, thử khoảng cách nhận marker | Khi có điện thoại, máy in và chỗ trống từ 5 m |

Xong phần A thì M2 đạt `PLAYMODE TESTED`. M2 chỉ hoàn thành khi xong phần B.

---

## 2. Phương án kỹ thuật

### 2.1 Hai marker

| Marker | Vị trí | Vai trò |
|---|---|---|
| **A** | Dán phẳng trên sàn, giữa sân | Gốc tọa độ và hướng sân |
| **B** | Dán trên sàn, cách A đúng 5,00 m theo thước, cùng chiều với A | Kiểm tra: so vị trí đo được với vị trí thật |

Quét một marker chỉ cho biết các mẫu dao động ít hay nhiều, không cho biết gốc sân lệch bao nhiêu. Marker B cho ra sai số thật, đúng với mục 5.5 của `M0_PROJECT_AUDIT.md`.

Marker in 180 × 250 mm trên giấy A4 dọc, chừa lề vì phần lớn máy in không in được sát mép. Trang in có vạch 100 mm để kiểm tra máy in không tự co giãn, và mũi tên để đặt thẳng hàng với thước.

### 2.2 Tính gốc sân

1. Bấm "Bắt đầu căn chỉnh", đưa máy lại gần marker A.
2. Lấy 30 mẫu trong khoảng 3 giây. Chỉ nhận mẫu khi marker đang được theo dõi tốt, đúng khoảng cách và máy không nghiêng quá.
3. Bỏ mẫu lệch, lấy trung bình vị trí và góc xoay ngang.
4. Chỉ lấy vị trí và góc xoay ngang từ marker. Phương thẳng đứng theo trọng lực, nên marker hơi nghiêng không làm nghiêng cả sân.
5. Gắn gốc sân vào một `ARAnchor`.

Vị trí **và hướng** của sân được đọc lại từ anchor ở mỗi khung hình. ARCore có thể chỉnh lại tọa độ thế giới bất cứ lúc nào, nên lưu cứng một góc xoay sẽ làm sân lệch dần ([tài liệu `Pose`](https://developers.google.com/ar/reference/java/com/google/ar/core/Pose)).

Google khuyên không đặt vật xa anchor quá 8 m ([nguồn](https://developers.google.com/ar/develop/anchors)). M3 cần tính giới hạn này khi chọn kích thước sân.

### 2.3 Các trạng thái căn chỉnh

| Trạng thái | Ý nghĩa | Chuyển tiếp |
|---|---|---|
| `NotStarted` | Chưa căn chỉnh | Bấm nút → `SearchingMarker` |
| `SearchingMarker` | Đang tìm marker A | Thấy → `Sampling`; quá 30 giây kể từ lúc bấm nút → `Failed` |
| `Sampling` | Đang lấy mẫu | Đủ → `Calibrated`; mất marker → `SearchingMarker`; mẫu quá dao động → `Failed` |
| `Calibrated` | Có gốc sân | Mất theo dõi → `Suspended` |
| `Suspended` | Mất theo dõi, tọa độ sân không đáng tin | Theo dõi và anchor đều phục hồi → `Calibrated`; quá hạn → `NeedsRescan` |
| `NeedsRescan` | Phải quét lại marker A | Bấm nút → `SearchingMarker` |
| `Failed` | Căn chỉnh hỏng, có lý do | Bấm "Thử lại" → `SearchingMarker` |

Khi vừa phục hồi, màn hình gợi ý quét lại một marker để kiểm tra. Có bắt buộc quét lại trong trận hay không sẽ quyết định sau khi có số đo ở phần B.

### 2.4 Giao diện

Một bảng tiếng Việt hiện sau khi phiên AR chạy:

- Hướng dẫn theo từng trạng thái, ví dụ "Đưa máy lại gần marker A", "Giữ yên máy: 12/30", "Mất theo dõi. Hãy từ từ nhìn quanh phòng".
- Nút "Bắt đầu căn chỉnh", "Căn chỉnh lại", "Kiểm tra bằng marker B". Nút không dùng được thì ẩn.
- Nút − và + để nhập khoảng cách thước, mặc định 5,00 m.
- Kết quả đo ghi rõ là **độ dao động mẫu** (từ marker A) hay **sai số thật** (từ marker B), không gộp hai số này.

Trong bản build phát triển, mỗi lần đo marker B được ghi thêm một dòng vào file CSV trên điện thoại và vào log `[ARLT]`. Bản phát hành không ghi.

### 2.5 Việc chuyển từ M1

- `ARTrackingMonitor`: khi bị tắt, phát sự kiện `NotAvailable` nếu trạng thái trước đó khác.
- `ARSessionManager`: khi bị tắt, trở về `NotStarted` và phát sự kiện, để lần bật sau chạy lại được.

---

## 3. File sẽ tạo

**Core** (`Assets/_Project/Scripts/Core/`), không phụ thuộc AR Foundation:

| File | Nhiệm vụ |
|---|---|
| `CalibrationPhase.cs`, `CalibrationFailureReason.cs` | Trạng thái và lý do hỏng |
| `MarkerViewIssue.cs`, `MarkerCheckPhase.cs` | Vì sao mẫu bị bỏ (quá xa, quá gần, quá nghiêng); trạng thái của lượt đo marker B |
| `CalibrationQuality.cs` | Số mẫu, độ dao động vị trí và góc |
| `MarkerCheckResult.cs` | Sai số vị trí, độ lệch ngang và sai số góc tại marker B |
| `ArenaFrame.cs` | Phép đổi tọa độ thế giới ↔ sân, thuần toán học |
| `IArenaCoordinateSystem.cs`, `IArenaCalibrationService.cs`, `IArPlaneService.cs` | Interface cho giao diện và gameplay |

**AR** (`Assets/_Project/Scripts/AR/`):

| File | Nhiệm vụ |
|---|---|
| `CalibrationSettings.cs` | ScriptableObject chứa mọi ngưỡng |
| `CalibrationFlow.cs` | Máy trạng thái thuần C#, cùng kiểu với `ArSessionFlow` |
| `PoseSampleFilter.cs` | Bỏ mẫu lệch, lấy trung bình, xử lý góc quanh ±180° |
| `IMarkerTracker.cs`, `ARMarkerTracker.cs` | Đọc marker từ `ARTrackedImageManager`; interface để test thay bằng bản giả |
| `ArenaCoordinateSystem.cs` | Gốc sân gắn với anchor |
| `IArenaAnchor.cs`, `ARAnchorProvider.cs` | Tạo, đọc và gỡ anchor; interface để test thay bằng bản giả |
| `ArenaCalibration.cs` | Nối các phần trên, tạo anchor, đo marker B; thuần C# |
| `ArenaCalibrationBehaviour.cs` | Component trong scene, gọi `ArenaCalibration` mỗi khung hình |
| `DetachedRoutine.cs` | Để việc kiểm tra và cài dịch vụ AR luôn chạy hết dù component bị tắt giữa chừng |
| `ArPlaneDetector.cs` | Bật, tắt và đếm mặt phẳng ngang |

**Bootstrap** (`Assets/_Project/Scripts/Bootstrap/`): `CalibrationPanel.cs`, `CalibrationText.cs`, `MeasurementLog.cs`.

**Editor** (`Assets/_Project/Scripts/Editor/`): `ArenaMarkerLibraryBuilder.cs` tạo thư viện marker, `MarkerRoomBuilder.cs` tạo phòng thử marker.

**Test:**
- EditMode: `ArenaFrameTests`, `CalibrationFlowTests`, `PoseSampleFilterTests`, `MarkerCheckResultTests`, `CalibrationTextTests`, `ArSessionStopTests`, `ArenaCoordinateSystemTests`, `ArenaCalibrationLogicTests`, `MeasurementLogTests`; bản giả nằm trong `CalibrationFakes.cs`.
- PlayMode: `ArenaCalibrationTests`, `ArComponentLifecycleTests`, `XrSimulationFixture.cs` (phần khởi tạo XR tách từ `ARSmokeTests` để dùng chung) và `SlowSessionLoader.cs` (phiên AR giả trả lời chậm, để thử việc tắt component giữa lúc đang kiểm tra hoặc cài dịch vụ AR).
- `Assets/_Project/Tests/PlayMode/Environments/MarkerRoom.prefab`: phòng thử có hai marker, không vào APK.

**Công cụ và asset:**
- `Tools/generate_markers.py`
- `Assets/_Project/Art/Markers/ArenaMarker_A.png`, `ArenaMarker_B.png`, `ArenaMarkerLibrary.asset`
- `Assets/_Project/ScriptableObjects/CalibrationSettings.asset`
- `Documentation/Print/arena-markers-a4.pdf`: hai trang, in ở tỉ lệ 100%

## 4. File sẽ chỉnh sửa

| File | Thay đổi |
|---|---|
| `ARTrackingMonitor.cs`, `ARSessionManager.cs`, `ArSessionFlow.cs` | Phát sự kiện khi bị tắt (mục 2.5) |
| `AppBootstrap.cs` | Nối phần căn chỉnh và bảng giao diện mới |
| `SmokeTestSceneBuilder.cs` | Thêm thành phần M2 vào scene |
| `Assets/_Project/Scenes/ARSmokeTest.unity` | **Tạo lại (ghi đè)** bằng script trên. Bản M1 đã nằm trong Git nên khôi phục được |
| `ARSmokeTests.cs` | Dùng phần khởi tạo XR chung; giữ nguyên các kiểm tra |
| `ROADMAP.md`, `CHANGELOG.md`, `ASSET_INVENTORY.md`, `BUILD_GUIDE.md` | Cập nhật trạng thái, asset và hướng dẫn in, đo |

## 5. Package cần cài

Không có. AR Foundation 6.3.5 và ARCore 6.3.5 đã đủ. Python, Pillow và NumPy đã có trên máy.

## 6. Asset, nguồn và giấy phép

| Asset | Nguồn | Giấy phép |
|---|---|---|
| Hai ảnh marker và file PDF để in | Tự tạo bằng `Tools/generate_markers.py` | Của project, không dùng ảnh bên thứ ba |

Không tải gì từ mạng. Marker được chấm bằng `arcoreimg` có sẵn trong package ARCore và phải đạt từ 75 điểm theo [khuyến nghị của Google](https://developers.google.com/ar/develop/augmented-images). Hai marker phải khác nhau rõ rệt để không bị nhận nhầm.

---

## 7. Thông số ban đầu

Đây là ước lượng, sẽ chỉnh theo số đo ở phần B. Tất cả nằm trong `CalibrationSettings.asset`.

| Thông số | Giá trị | Lý do |
|---|---|---|
| Số mẫu / tối thiểu sau khi lọc | 30 / 15 | Khoảng 3 giây, mỗi giây 10 mẫu |
| Khoảng cách quét | 0,25–1,5 m | Xem rủi ro 2 |
| Góc lệch so với phương vuông góc marker | ≤ 45° | Nghiêng nhiều làm kết quả kém chính xác |
| Thời gian tìm marker | 30 giây | Sau đó báo hỏng và cho thử lại |
| **Sai số cho phép tại marker B** | **≤ 10 cm ở 5 m** | Đã đề xuất ở M0; tương đương lệch hướng khoảng 1,15° |

---

## 8. Rủi ro

| # | Rủi ro | Cách xử lý |
|---|---|---|
| 1 | M1 chưa chạy trên điện thoại thật, M2 xây tiếp lên trên | Khi có máy, kiểm tra M1 trước. Phần toán học và máy trạng thái không phụ thuộc điện thoại |
| 2 | Phải đứng gần mới nhận được marker. Google yêu cầu ảnh chiếm ít nhất 25% khung hình lúc nhận lần đầu; tôi ước tính khoảng 0,4 m với camera thông thường | Marker chỉ cần quét gần một lần, sau đó đi lại tự do. Đo khoảng cách thật ở phần B |
| 3 | Lệch hướng tăng theo khoảng cách: 1° gây sai 8,7 cm ở 5 m | Đo riêng độ lệch ngang tại B. Nếu vượt ngưỡng, lấy hướng sân từ đường nối A → B thay vì từ một marker; thay đổi này sẽ xin duyệt riêng |
| 4 | Đặt marker và kéo thước cũng có sai số | Có mũi tên canh hàng; lặp lại nhiều lượt; ghi sai số của thước vào bảng |
| 5 | XR Simulation luôn báo theo dõi tốt, không giả lập được mất theo dõi | Test bằng bản giả của interface; thử thật bằng cách che camera ở phần B |
| 6 | Không thử được ARCore trên máy ảo | Package ARCore của Unity chỉ có thư viện cho chip ARM, còn Google chỉ hỗ trợ ứng dụng x86 trên [máy ảo](https://developers.google.com/ar/develop/java/emulator). Máy ảo chỉ dùng để kiểm tra ứng dụng vẫn mở được |

---

## 9. Kế hoạch kiểm thử

### Phần A — trên máy tính

| Loại | Nội dung |
|---|---|
| EditMode | Đổi tọa độ hai chiều ở nhiều góc; sân vẫn đúng khi anchor bị dịch và xoay; marker nghiêng không làm nghiêng sân |
| EditMode | Lọc mẫu lệch; trung bình góc quanh ±180°; không đủ mẫu thì báo hỏng |
| EditMode | Mọi chuyển trạng thái hợp lệ; sự kiện sai lúc bị bỏ qua; mỗi lần chuyển chỉ phát một sự kiện |
| PlayMode | Tắt `ARTrackingMonitor` và `ARSessionManager` giữa chừng, rồi bật lại |
| PlayMode | Trong phòng giả lập: phát hiện sàn, quét A ra gốc sân, quét B ra sai số gần 0 |
| PlayMode | Marker B được cố ý đặt lệch 15 cm phải cho ra sai số khoảng 15 cm và báo vượt ngưỡng 10 cm |
| EditMode, PlayMode | Mất theo dõi (bản giả) → `Suspended` → phục hồi, và trường hợp quá hạn → `NeedsRescan` |
| Hồi quy | Toàn bộ 156 test EditMode và 3 test PlayMode của M1 vẫn đạt |
| Build | Build APK, kiểm tra 16 KB, mở ứng dụng trên máy ảo |
| Marker | Điểm `arcoreimg` từ 75; kích thước trang PDF đúng |

### Phần B — cần điện thoại

| Bài đo | Cách làm | Kết quả cần có |
|---|---|---|
| Sai số ở 5 m, hướng dọc | Quét A, đi tới B, quét B; 5 lượt, mỗi lượt căn chỉnh lại | Bảng trung bình và lớn nhất; mục tiêu ≤ 10 cm |
| Sai số hướng ngang | Như trên, nhưng xoay cả đường thước 90° so với phòng. A và B vẫn nằm dọc cùng một đường và cùng chiều, vì vạch gióng nằm ở cạnh phải của mỗi tờ | Như trên |
| Sau khi mất theo dõi | Che camera 5 giây, bỏ ra, quét lại B; 5 lượt | Báo đúng, phục hồi đúng, sai số trước và sau |
| Khoảng cách và góc nhận marker | Lùi dần từ 0,3 m; nghiêng 0°, 30°, 45° | Bảng khoảng cách nhận được |

Bạn cần chuẩn bị: điện thoại Android 10 trở lên có hỗ trợ ARCore, máy in A4 (giấy mờ, không bóng), thước dây từ 5 m, băng dính.

---

## 10. Kết quả mong đợi

Sau phần A:
- Ứng dụng có luồng căn chỉnh hoàn chỉnh, chạy đúng trong phòng giả lập.
- Có file PDF để in và hướng dẫn đo từng bước cho một người.
- Có APK mới. Khi có điện thoại chỉ cần cài và đo.

## 11. Không làm trong M2

- Đặt sân, mục tiêu và gameplay (M3).
- Đồng bộ tọa độ giữa hai máy (M8).
- Cloud Anchors, marker treo tường, mặt phẳng đứng.

## 12. Git

Làm trên nhánh mới `m2-arena-calibration` tách từ `m1-ar-foundation`. Test đạt mới lưu commit trên máy, kèm cả file kế hoạch này. Không đẩy lên mạng.
