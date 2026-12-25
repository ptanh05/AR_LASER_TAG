# Kế hoạch M4 — Bắn và trúng đạn

**Trạng thái:** Developer đã duyệt trước toàn bộ các milestone ngày 25/12/2026. Kết quả nằm trong `CHANGELOG.md`.

---

## 1. Mục tiêu

- Bắn được sáu loại súng bằng hai cơ chế: tia laser trúng ngay và đạn bay có vụ nổ.
- Nạp đạn, đổi súng, mục tiêu mất máu, vỡ rồi xuất hiện lại.
- Có giao diện bắn: tâm ngắm, nút bắn, nạp đạn, đổi súng, số đạn.

Chưa có mô hình súng, âm thanh và hiệu ứng chính thức (M5), điểm số và thời gian (M7).

## 2. Phương án kỹ thuật

| Việc | Cách làm |
|---|---|
| Hướng bắn | Tia đi từ giữa màn hình. Tia sáng nhìn thấy đi từ góc dưới bên phải, nơi M5 sẽ đặt nòng súng |
| Tia laser | Raycast tới tầm bắn của súng |
| Đạn bay | Vị trí lưu trong tọa độ sân, mỗi khung hình quét đoạn đường vừa bay nên đạn nhanh không xuyên qua mục tiêu |
| Vụ nổ | Trúng trực tiếp nhận đủ sát thương, càng xa tâm nổ càng giảm, ở mép còn 30% |
| Sàn nhà | Chặn cả tia laser và đạn bay. Tường và đồ vật thật thì chưa: game không biết chúng ở đâu |
| Tốc độ bắn | Giữ đúng số phát mỗi giây dù FPS cao hay thấp |
| Hết đạn | Tự nạp. Đổi súng giữa chừng thì hủy lần nạp đó |
| Mất theo dõi AR | Khóa bắn, xóa đạn đang bay, vì vị trí lúc đó không đáng tin |

### Module mới

| Module | Nội dung | Tham chiếu |
|---|---|---|
| `ARLaserTag.Combat` | Máu, sát thương | Core, Utilities |
| `ARLaserTag.Weapons` | Thông số súng, bắn, nạp, đổi súng, đạn bay | Core, Utilities, Combat |

`Gameplay` được tham chiếu thêm `Combat` để mục tiêu nhận sát thương. Module `Player` để tới M7, khi người chơi có máu.

## 3. File sẽ tạo và chỉnh sửa

- **Tạo:** `Scripts/Combat/`, `Scripts/Weapons/`, `Scripts/Gameplay/PracticeTargetSettings.cs`, `Scripts/Bootstrap/ShootingHud.cs`, `HoldButton.cs`, `Scripts/Editor/WeaponAssetBuilder.cs`, sáu file thông số súng trong `ScriptableObjects/Weapons/`, test EditMode và PlayMode.
- **Sửa:** `PracticeTarget.cs`, `ArenaView.cs`, `ArenaSetupPanel.cs`, `AppBootstrap.cs`, `ArenaArtBuilder.cs`, `SmokeTestSceneBuilder.cs`, `ArchitectureTests.cs`, tài liệu.
- **Tạo lại (ghi đè):** `ARSmokeTest.unity`, `PracticeTarget.prefab`. Bản cũ có trong Git.

**Package cần cài:** không có. **Asset cần tải:** không có; hiệu ứng tạm dùng khối dựng sẵn của Unity.

## 4. Thông số

Sát thương, tốc độ bắn, tầm, băng đạn và thời gian nạp lấy từ bảng cân bằng trong `M0_PROJECT_AUDIT.md`. Thông số thêm ở M4:

| Thông số | Giá trị |
|---|---|
| Tốc độ đạn plasma / đại bác | 12 m/s / 8 m/s |
| Bán kính đạn plasma / đại bác | 0,05 m / 0,1 m |
| Thời gian đổi súng | 0,35 giây |
| Máu mục tiêu | 100 |
| Mục tiêu xuất hiện lại sau | 2 giây |

Các số này chưa thử trên điện thoại, có thể phải chỉnh.

## 5. Rủi ro

| Rủi ro | Xử lý |
|---|---|
| Bắn xuyên tường thật | Chấp nhận ở M4. Sân được đặt trong vùng trống nên ít gặp |
| Người chơi mải bắn mà ra khỏi sân | Cảnh báo biên vẫn hiện trong lúc bắn |
| Nhiều tia sáng làm giảm FPS | Hiệu ứng dùng lại đối tượng có sẵn, không tạo mới khi bắn. Phải đo trên máy thật |

## 6. Kiểm thử và kết quả mong đợi

1. EditMode: máu, sát thương, tốc độ bắn ở nhiều mức FPS, nạp đạn, đổi súng, thông số sáu súng.
2. PlayMode: bấm nút thật trên giao diện để bắn cả sáu súng vào mục tiêu; đạn bay, vụ nổ, bắn trượt, mất theo dõi.
3. Ảnh chụp giao diện ở hai tỉ lệ màn hình, build APK, kiểm tra 16 KB, mở trên máy ảo.
4. Phần B, cần điện thoại: cảm giác ngắm, độ trễ và FPS khi bắn.
