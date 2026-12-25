# Kế hoạch M7 — Luyện tập bắn súng hoàn chỉnh và boss

**Trạng thái:** Developer đã duyệt trước toàn bộ các milestone ngày 25/12/2026. Kết quả nằm trong `CHANGELOG.md`.

---

## 1. Mục tiêu

- Chơi trọn vẹn chế độ đơn người, từ mở ứng dụng tới bảng kết quả.
- Đủ sáu loại mục tiêu trong yêu cầu: bia cố định, bia di chuyển, mục tiêu nổi, drone, hình chiếu (hologram) và boss.
- Boss xuất hiện ở nửa sau của mọi ván tính giờ.
- Điểm theo từng loại mục tiêu, lưu điểm cao và hiện lại khi mở lại ứng dụng.

## 2. Luật chơi

| Mục tiêu | Máu | Điểm hạ | Hành vi |
|---|---|---|---|
| Bia cố định | 100 | 100 | Đứng yên giữa sân, về phía cuối |
| Bia di chuyển | 80 | 150 | Trượt tới lui dọc mép trái |
| Mục tiêu nổi | 30 | 150 | Quả cầu nhỏ, bay lên xuống |
| Drone | 60 | 200 | Bay lượn ở cuối sân |
| Hình chiếu | 50 | 200 | Hiện 3 giây, tắt 1,2 giây rồi hiện ở chỗ khác |
| Boss | 450 | 500 | Xem bên dưới |

**Boss** đến khi ván còn 25, 45 hoặc 60 giây (ván 1, 2, 3 phút). Các mục tiêu khác rút đi cho tới khi boss bị hạ.

1. Bay vào sân trong 2,5 giây, chưa bị thương.
2. Lộ lõi 6 giây rồi bật khiên 3 giây, lặp lại. Bắn vào khiên không gây sát thương.
3. Bắn cầu năng lượng bay chậm về phía người chơi. Bắn vỡ quả cầu được 25 điểm; để nó chạm tới thì mất 25 điểm và mất chuỗi nhân điểm. Điểm không xuống dưới 0.
4. Dưới 50% máu thì bắn nhanh hơn.

**An toàn:** boss luôn ở cuối sân và không tiến lại gần. Cầu năng lượng đuổi theo người chơi nên né người không có tác dụng; cách đúng là đứng yên và bắn vỡ nó.

## 3. Phương án kỹ thuật

| Việc | Cách làm |
|---|---|
| Chuyển động | `TargetMotion`: hàm thuần của thời gian, tính theo tỉ lệ sân. Mục tiêu không bao giờ ra khỏi lề, và hai máy cùng đồng hồ sẽ thấy giống nhau (cần cho M8) |
| Thông số từng loại | Mỗi loại một `PracticeTargetSettings`; prefab gắn với vị trí trong `TargetLayout` |
| Luật của boss | `BossBrain`, class thuần; thông số trong `BossSettings` |
| Boss trong sân | `BossEncounter` nhận nhịp từ `MatchController`, nên dừng đúng khi tạm dừng, đếm ngược hoặc mất theo dõi |
| Điểm | Mục tiêu báo điểm của mình khi bị hạ; `PracticeMatch` nhân theo chuỗi |
| Hình và tiếng của boss | `BossPresenter` nghe sự kiện của `BossEncounter`, luật chơi không biết gì về hình và tiếng |
| Giao diện | `BossHud`: cảnh báo, thanh máu, mũi tên chỉ boss ngoài khung hình, nháy viền khi trúng đạn |

## 4. File sẽ tạo và chỉnh sửa

- **Tạo:** `Gameplay/TargetMotion.cs`, `BossSettings.cs`, `BossBrain.cs`, `BossTarget.cs`, `BossOrb.cs`, `BossEncounter.cs`, `Spinner.cs`, `UI/BossHud.cs`, `Bootstrap/BossPresenter.cs`, `Editor/TargetArtBuilder.cs`, `Art/Shaders/Hologram.shader`, `Art/UI/UI_Vignette.png`, prefab và thông số từng mục tiêu, test.
- **Sửa:** `PracticeTarget.cs`, `PracticeTargetSettings.cs`, `TargetLayout.cs`, `ArenaView.cs`, `PracticeMatch.cs`, `MatchSettings.cs`, `DamageResult.cs`, `HitSummary.cs`, `PlayerWeapons.cs`, `WeaponSounds.cs`, `MatchController.cs`, `ShootingHud.cs`, `AppBootstrap.cs`, `ResultScreen.cs`, `UiSounds.cs`, các builder, `vi.txt`, test cũ theo luật mới, tài liệu.
- **Tạo lại (ghi đè):** `ARSmokeTest.unity`, `Prefabs/PracticeTarget.prefab`, `Prefabs/Targets/Drone.prefab`, `Boss.prefab`. Bản cũ có trong Git.

**Package cần cài:** không có. **Asset tải từ ngoài:** không có. Ba mô hình mới (mục tiêu nổi, hình chiếu, cầu năng lượng) tự dựng bằng Blender; tiếng của boss trộn từ bộ Sci-Fi Sounds của Kenney (CC0) đã tải ở M5.

## 5. Rủi ro

| Rủi ro | Xử lý |
|---|---|
| Người chơi giật lùi khi thấy đạn bay tới | Đạn bay chậm, tối đa bốn quả; cần thử với người thật |
| Boss quá khó hoặc quá dễ | Toàn bộ số liệu nằm trong `BossSettings`; chỉnh sau khi chơi trên điện thoại |
| Mục tiêu chồng nhau ở sân 2×2 m | Test kiểm tra khoảng cách trong suốt quá trình chuyển động |
| Nhiều vật trong suốt làm giảm FPS | Chỉ hình chiếu, khiên và cầu năng lượng dùng vật liệu trong suốt; đo FPS khi có điện thoại |

**Đổi so với kế hoạch đầu:** máu boss giảm từ 600 xuống 450, vì với 600 thì người bắn trúng ba phần tư số phát bằng súng yếu nhất chỉ còn dư khoảng một giây lộ lõi trong ván 1 phút.

## 6. Kiểm thử và kết quả mong đợi

1. EditMode: chuyển động nằm trong lề ở mọi cỡ sân, luật của boss, cách tính điểm.
2. PlayMode: từng loại mục tiêu, boss xuất hiện, khiên, cầu năng lượng, hạ boss, trọn một ván rồi đọc lại điểm cao.
3. Ảnh chụp từng loại mục tiêu, boss và giao diện ở hai tỉ lệ màn hình.
4. Build APK và kiểm tra menu trên máy ảo.
5. **Cần điện thoại thật:** độ khó, cảm giác an toàn khi đạn bay tới, FPS khi có boss.
