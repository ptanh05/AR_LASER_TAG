# Kế hoạch M5 — Sáu súng, hiệu ứng và âm thanh

**Trạng thái:** Developer đã duyệt trước toàn bộ các milestone ngày 25/12/2026. Kết quả nằm trong `CHANGELOG.md`.

---

## 1. Mục tiêu

- Sáu khẩu súng có mô hình 3D riêng, cầm trên màn hình, có giật, nạp đạn và đổi súng.
- Hiệu ứng bắn, trúng và nổ chính thức thay cho hình tạm của M4.
- Âm thanh bắn, nổ, trúng, nạp đạn, đổi súng.
- Mô hình bia, drone và boss. Bia dùng ngay; drone và boss chờ luật chơi ở M7.

Chưa có nhạc nền, chỉnh âm lượng và rung (M6), drone và boss biết di chuyển (M7).

## 2. Phương án kỹ thuật

| Việc | Cách làm |
|---|---|
| Mô hình | Tự dựng bằng script Blender, nên không vướng giấy phép và sửa lại được bằng một lệnh |
| Vật liệu | Mọi mô hình dùng chung một vật liệu, không có texture: màu, độ sáng, độ kim loại và bóng tiếp xúc nằm sẵn trong đỉnh |
| Chuyển động | Điều khiển bằng code theo trạng thái súng, nên luôn khớp tốc độ bắn và thời gian nạp |
| Vị trí súng | Gắn vào camera, tia và đạn xuất phát từ đúng đầu nòng |
| Hiệu ứng | Các hệ hạt tạo sẵn, tối đa dưới 300 hạt cùng lúc, không tạo đối tượng mới khi bắn |
| Nhìn rõ trên nền sáng | Hiệu ứng vừa cộng sáng vừa che bớt nền, vì cộng sáng đơn thuần sẽ biến mất trước tường trắng |
| Âm thanh | Bộ nguồn phát tạo sẵn; tiếng nổ và tiếng trúng có vị trí trong không gian |

Thông số bắn (`WeaponDefinition`) tách khỏi phần nhìn và nghe (`WeaponPresentation`), để M8 chỉ phải đồng bộ thông số bắn.

## 3. File sẽ tạo và chỉnh sửa

- **Tạo:** `Tools/blender/`, `Tools/prepare_sfx.py`, `ArtSource/Blender/`, `Assets/_Project/Models/`, `Art/Shaders/`, `Art/Weapons/`, `Art/Effects/`, `Art/WeaponIcons/`, `Audio/`, prefab súng, drone, boss và hiệu ứng, `WeaponPresentation.cs`, `WeaponView.cs`, `WeaponRig.cs`, `WeaponMotion.cs`, `WeaponAudio.cs`, `WeaponSounds.cs`, `WeaponArtBuilder.cs`, test.
- **Sửa:** `PlayerWeapons.cs`, `ShotEffects.cs`, `WeaponSettings.cs`, `WeaponDefinition.cs`, `WeaponInventory.cs`, `PracticeTarget.cs`, `ArenaArtBuilder.cs`, `SmokeTestSceneBuilder.cs`, tài liệu.
- **Tạo lại (ghi đè):** `ARSmokeTest.unity`, `PracticeTarget.prefab`. Bản cũ có trong Git.

**Package cần cài:** không có.

## 4. Asset tải từ ngoài

| Asset | Tác giả | Nguồn | Giấy phép |
|---|---|---|---|
| Sci-Fi Sounds 1.0 | Kenney | https://opengameart.org/content/sci-fi-sounds | CC0 1.0 |
| Particle Pack | Kenney | https://opengameart.org/content/particle-pack-80-sprites | CC0 1.0 |

Chỉ chép những file thật sự dùng. Danh sách từng file nằm trong `ASSET_INVENTORY.md`.

## 5. Rủi ro

| Rủi ro | Xử lý |
|---|---|
| Súng che mất mục tiêu hoặc nút bấm | Chỉnh bằng ảnh chụp ở hai tỉ lệ màn hình, thử lại trên máy thật |
| Hiệu ứng làm giảm FPS | Giới hạn số hạt, ít vật liệu. Phải đo trên máy thật |
| Âm thanh trễ trên Android | Dùng bộ đệm âm thanh ngắn. Phải nghe trên máy thật |
| Âm thanh chọn bằng số đo, chưa nghe | Developer cần nghe và phản hồi |

## 6. Kiểm thử và kết quả mong đợi

1. Mô hình: đúng tỉ lệ, hướng, vị trí đầu nòng, màu và ngân sách dưới 6.000 tam giác mỗi súng.
2. EditMode: đường cong chuyển động, đủ mô hình và âm thanh cho cả sáu súng.
3. PlayMode: tia xuất phát từ đầu nòng, giật, nạp, đổi súng, ẩn súng khi dừng, giới hạn số hạt.
4. Ảnh chụp cả sáu súng ở hai tỉ lệ màn hình, build APK, kiểm tra 16 KB, mở trên máy ảo.
5. Phần B, cần điện thoại: FPS, độ trễ âm thanh, cỡ súng, độ nổi của hiệu ứng ngoài trời và trong nhà.
