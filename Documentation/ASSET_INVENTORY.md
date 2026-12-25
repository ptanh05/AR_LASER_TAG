# Danh sách asset — AR Laser Tag

Mỗi asset đưa vào project phải có một dòng ở đây trước khi tích hợp: tên, nguồn, giấy phép, nơi dùng.
Cột cuối lấy từ danh sách asset trong log build ngày 25/12/2026. Package của Unity nằm ở `PACKAGE_MANIFEST.md`, không ghi lại ở đây.

---

## Asset đang có trong project

| Asset | Loại | Nguồn | Giấy phép | Dùng ở đâu | Có trong APK |
|---|---|---|---|---|---|
| `Assets/_Project/Art/Fonts/ARLaserTag_Vi.asset` | Font TextMeshPro có đủ chữ tiếng Việt | Tạo từ LiberationSans bằng `SmokeTestSceneBuilder` | SIL OFL 1.1 | Toàn bộ chữ trong giao diện | Có |
| `Assets/TextMesh Pro/Fonts/LiberationSans.ttf` | Font gốc | TMP Essential Resources trong package `com.unity.ugui` 2.0.0 | SIL OFL 1.1, bản giấy phép ở `LiberationSans - OFL.txt` cùng thư mục | Nguồn tạo font tiếng Việt | Có (khoảng 345 KB), do font dự phòng của TextMeshPro tham chiếu |
| `Assets/TextMesh Pro/Resources/`, `Assets/TextMesh Pro/Shaders/` | Cài đặt, material và shader của TextMeshPro | TMP Essential Resources | Unity Companion | Hiển thị chữ | Có |
| `Assets/TutorialInfo/`, `Assets/Readme.asset` | Trang giới thiệu của template | Template URP của Unity | Unity Companion | Không dùng | Chỉ script `Readme.cs` (0,1 KB) |

---

## Việc cần xử lý

Không có.

## Asset đã xoá

- **EmojiOne** (25/12/2026, đã được phê duyệt): bộ ảnh emoji mẫu đi kèm TMP Essential Resources, trò chơi không dùng và giấy phép thương mại không rõ. Đã xoá ảnh, file mô tả, sprite asset và tham chiếu trong `TMP Settings`. Nếu import lại TMP Essential Resources, bộ ảnh này sẽ quay lại và phải xoá lần nữa.

---

## Asset 3D, âm thanh, hiệu ứng

Chưa có. M1 không dùng asset loại này.

---

*Cập nhật lần cuối: M1 (25/12/2026).*
