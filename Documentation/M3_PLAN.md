# Kế hoạch M3 — Đặt sân và mục tiêu

**Trạng thái:** Được phê duyệt ngày 25/12/2026. Kết quả phần A nằm trong `CHANGELOG.md`; phần B chưa bắt đầu.

**Khác với kế hoạch ban đầu:**
- Tỉ lệ vị trí mục tiêu tính trong vùng đã lùi vào 0,5 m so với biên, không tính trên cả sân. Nhờ vậy sân nhỏ nhất vẫn giữ đúng khoảng cách tới biên.
- Nút "Đo độ trôi" và nút kiểm tra marker B nằm chung ở bảng căn chỉnh, không nằm ở bảng đặt sân.

---

## 1. Mục tiêu

- Sau khi quét marker A, một sân hình chữ nhật hiện trên sàn. Người chơi chỉnh kích thước cho vừa phòng rồi xác nhận.
- Năm mục tiêu tập bắn hiện trong sân và đứng yên khi người chơi đi quanh.
- Cảnh báo khi người chơi sắp ra khỏi sân.
- Đo được gốc sân trôi bao nhiêu theo thời gian.

Chia hai phần như M2:

| Phần | Nội dung | Khi nào làm |
|---|---|---|
| **A** | Code, giao diện, test trên máy tính, APK | Ngay sau khi duyệt |
| **B** | Đo độ trôi và đi quanh mục tiêu trên điện thoại | Sau phần B của M2 |

Xong phần A thì M3 đạt `PLAYMODE TESTED`. M3 chỉ hoàn thành khi xong phần B.

---

## 2. Phương án kỹ thuật

### 2.1 Sân

- Marker A nằm giữa cạnh gần của sân, sân trải về phía mũi tên trên marker.
- Mặc định rộng 4 m, dài 5 m. Khi đó marker B của M2 nằm đúng giữa cạnh xa.
- Chỉnh được rộng 2–5 m, dài 2–6 m, mỗi lần 0,5 m. Góc xa nhất cách gốc 6,5 m, vẫn trong giới hạn 8 m quanh anchor mà Google khuyên ([nguồn](https://developers.google.com/ar/develop/anchors)).
- Biên sân là đường viền phát sáng màu cyan trên sàn.

Ứng dụng không tự biết phòng có vừa sân hay không. Người chơi nhìn đường viền trên sàn thật để chỉnh, trước khi bấm "Xác nhận sân".

### 2.2 Mục tiêu

- Vị trí khai báo trong một ScriptableObject theo **tỉ lệ** chiều rộng và chiều dài sân, cộng chiều cao tính bằng mét. Đổi kích thước sân thì mục tiêu tự dàn lại.
- Cùng dữ liệu và cùng kích thước sân luôn cho ra cùng vị trí. M8 cần điều này để hai máy thấy mục tiêu ở cùng chỗ.
- Mọi mục tiêu nằm dưới một đối tượng gốc `ArenaRoot`, được đặt lại theo anchor mỗi khung hình. Tôi không tạo anchor riêng cho từng mục tiêu, vì các anchor có thể lệch nhau và làm méo sân.
- Dưới mỗi mục tiêu có một vòng tròn trên sàn. Vòng này giúp ước lượng khoảng cách, và ở phần B dùng để dán băng dính đánh dấu rồi đo độ trôi bằng thước.
- Mục tiêu ở M3 đứng yên và chưa bắn được. Bắn trúng thuộc M4.

### 2.3 Khi mất theo dõi

| Tình huống | Sân và mục tiêu |
|---|---|
| Mất theo dõi tạm thời | Ẩn đi, vì vị trí không còn đáng tin; giao diện báo lý do |
| Phục hồi | Hiện lại đúng chỗ, gợi ý kiểm tra lại bằng marker |
| Phải quét lại marker A | Giữ kích thước đã xác nhận, hiện lại sau khi quét xong |

### 2.4 Cảnh báo biên

Khi còn cách biên 0,5 m thì hiện cảnh báo, ra ngoài thì cảnh báo mạnh hơn. Cảnh báo chỉ tắt khi đã vào sâu hơn 0,65 m để không nhấp nháy.

### 2.5 Đo độ trôi

- Nút "Đo độ trôi": quét lại marker A và so với gốc sân đang dùng. Dùng lại bộ lọc mẫu của M2.
- Kết quả gồm độ lệch vị trí, độ lệch hướng, số phút từ lúc căn chỉnh và quãng đường đã đi.
- Mỗi lần đo ghi một dòng vào `arlt-drift.csv` và log `[ARLT]`.
- Nút và file này chỉ có trong bản phát triển.

### 2.6 Module mới

Tạo assembly `ARLaserTag.Gameplay`, chỉ tham chiếu `Core` và `Utilities`, không tham chiếu AR Foundation. Báo cáo M0 dự kiến đặt phần sân và biên trong module `AR`. Tôi đề xuất chuyển sang `Gameplay` vì các lớp này chỉ cần tọa độ sân, và nhờ vậy test được mà không cần AR.

---

## 3. File sẽ tạo

| Nơi | File | Nhiệm vụ |
|---|---|---|
| `Scripts/Core/` | `DriftResult.cs` | Kết quả đo độ trôi |
| `Scripts/Gameplay/` | `ARLaserTag.Gameplay.asmdef` | Assembly mới |
| | `ArenaLayoutSettings.cs` | Kích thước mặc định, giới hạn, bước chỉnh, ngưỡng cảnh báo biên |
| | `TargetLayout.cs` | Danh sách vị trí mục tiêu |
| | `ArenaLayout.cs` | Tính biên và vị trí mục tiêu; thuần C# |
| | `ArenaSetupFlow.cs` | Trạng thái: chờ gốc sân → chỉnh kích thước → đã xác nhận; thuần C# |
| | `ArenaBoundary.cs` | Trong sân, gần biên, ngoài sân; thuần C# |
| | `ArenaView.cs`, `PracticeTarget.cs` | Hiển thị sân và mục tiêu trong scene |
| `Scripts/Bootstrap/` | `ArenaSetupPanel.cs`, `ArenaSetupText.cs` | Giao diện tiếng Việt |
| | `DriftLog.cs`, `WalkedDistance.cs` | Ghi file CSV, tính quãng đường đã đi |
| `Scripts/Editor/` | `ArenaArtBuilder.cs` | Tạo mesh, vật liệu và prefab mục tiêu |
| `ScriptableObjects/` | `ArenaLayoutSettings.asset`, `PracticeTargetLayout.asset` | Thông số |
| `Art/Arena/`, `Prefabs/` | Mesh, vật liệu, `PracticeTarget.prefab` | Tạo bằng `ArenaArtBuilder` |
| `Tests/` | Test EditMode và PlayMode cho các phần trên | |

## 4. File sẽ chỉnh sửa

| File | Thay đổi |
|---|---|
| `ArenaCalibration.cs`, `IArenaCalibrationService.cs` | Thêm lệnh đo độ trôi |
| `AppBootstrap.cs`, `CalibrationPanel.cs` | Nối phần đặt sân; nhường chỗ khi sang bước chỉnh sân |
| `SmokeTestSceneBuilder.cs` | Thêm thành phần M3 |
| `Assets/_Project/Scenes/ARSmokeTest.unity` | **Tạo lại (ghi đè)**. Bản M2 nằm trong Git nên khôi phục được |
| `ArchitectureTests.cs`, `CLAUDE.md` | Thêm module `Gameplay` vào quy tắc phụ thuộc |
| `ROADMAP.md`, `CHANGELOG.md`, `ASSET_INVENTORY.md`, `BUILD_GUIDE.md` | Trạng thái, asset, cách đo phần B |

## 5. Package cần cài

Không có.

## 6. Asset, nguồn và giấy phép

| Asset | Nguồn | Giấy phép |
|---|---|---|
| Mesh và vật liệu của biên sân, mục tiêu, vòng trên sàn | Tự tạo bằng script trong Unity | Của project |

Không tải gì từ mạng và không chạy Blender. Đây là hình tạm nhưng dùng được; mẫu bia chính thức làm ở M5.

---

## 7. Thông số ban đầu

| Thông số | Giá trị | Lý do |
|---|---|---|
| Số mục tiêu | 5 | Đủ để thấy sai lệch ở nhiều hướng |
| Chiều cao mục tiêu | 1,0–1,7 m | Ngang tầm ngắm khi đứng |
| Khoảng cách tới biên | ≥ 0,5 m | Không đặt mục tiêu sát tường |
| Đồ họa | Dưới 5.000 tam giác cho cả sân | Còn chỗ cho súng và hiệu ứng ở M5 |
| **Độ trôi cho phép** | **≤ 10 cm sau 10 phút** | Đề xuất, cùng mức với ngưỡng của M2. Sẽ xem lại khi có số đo |

---

## 8. Rủi ro

| # | Rủi ro | Cách xử lý |
|---|---|---|
| 1 | M1 và M2 chưa chạy trên điện thoại thật. M3 là lớp thứ ba xây trên phần chưa kiểm chứng | Phần tính toán không phụ thuộc điện thoại. Nên có điện thoại trước khi làm tới M5 |
| 2 | Độ trôi thật có thể vượt 10 cm | Có số đo mới quyết định. Phương án: yêu cầu quét lại marker A giữa trận |
| 3 | Phòng nhỏ hơn sân, có đồ vật bên trong | Người chơi chỉnh theo đường viền, có cảnh báo biên và cảnh báo an toàn. Ứng dụng không nhận ra đồ vật |
| 4 | Marker A đặt trên bàn làm cả sân nằm cao hơn sàn | Giao diện nhắc đặt marker trên sàn |
| 5 | Mục tiêu vẫn hiện xuyên qua tường và người thật | Chấp nhận ở M3. Che khuất theo chiều sâu sẽ xem xét khi tối ưu, vì tốn hiệu năng |
| 6 | XR Simulation không giả lập được độ trôi | Test bằng anchor giả được dịch và xoay; đo thật ở phần B |

---

## 9. Kế hoạch kiểm thử

### Phần A — trên máy tính

| Loại | Nội dung |
|---|---|
| EditMode | Vị trí mục tiêu nằm trong sân ở mọi kích thước cho phép; cùng dữ liệu cho ra cùng kết quả |
| EditMode | Góc xa nhất của sân không quá 8 m từ gốc |
| EditMode | Cảnh báo biên bật và tắt đúng ngưỡng, không nhấp nháy |
| EditMode | Anchor giả dịch 10 cm và xoay 2° thì kết quả đo độ trôi đúng bằng mức đó |
| PlayMode | Trong phòng giả lập: quét A, chỉnh kích thước, xác nhận, thấy đủ 5 mục tiêu |
| PlayMode | Di chuyển camera quanh sân: tọa độ mục tiêu trong hệ tọa độ sân không đổi |
| PlayMode | Mất theo dõi thì mục tiêu ẩn, phục hồi thì hiện lại đúng chỗ |
| Hồi quy | Mọi test của M1 và M2 vẫn đạt |
| Build | Build APK, kiểm tra 16 KB, mở ứng dụng trên máy ảo |

### Phần B — cần điện thoại

| Bài đo | Cách làm | Kết quả cần có |
|---|---|---|
| Đứng yên khi đi quanh | Dán băng dính tại vòng tròn dưới 3 mục tiêu, đi một vòng quanh sân, đo độ lệch bằng thước | Bảng độ lệch từng mục tiêu |
| Độ trôi theo thời gian | Đo sau 1, 5 và 10 phút đi lại bình thường; 3 lượt | Bảng độ trôi, mục tiêu ≤ 10 cm sau 10 phút |
| Cảnh báo biên | Đi ra gần từng cạnh | Báo đúng ở cả bốn cạnh |

---

## 10. Kết quả mong đợi

Sau phần A: mở ứng dụng, quét marker, chỉnh sân, thấy năm mục tiêu đứng yên trong phòng giả lập. Có APK mới và hướng dẫn đo cho phần B.

## 11. Không làm trong M3

- Bắn, trúng đạn, sát thương (M4).
- Mục tiêu di chuyển, drone, boss, hiệu ứng, âm thanh (M5, M7).
- Đồng bộ giữa hai máy (M8).

## 12. Git

Làm trên nhánh mới `m3-arena-targets` tách từ `m2-arena-calibration`. Test đạt mới lưu commit trên máy, kèm file kế hoạch này. Không đẩy lên mạng.
