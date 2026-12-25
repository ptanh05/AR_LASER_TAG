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
| `Assets/_Project/Art/Markers/ArenaMarker_A.png`, `ArenaMarker_B.png` | Hai ảnh marker để máy nhận ra | Tự tạo bằng `Tools/generate_markers.py`, không dùng ảnh bên thứ ba | Của project | Căn chỉnh sân (A), kiểm tra sai số (B) | Không, APK chỉ chứa dữ liệu nhận dạng trong thư viện marker |
| `Assets/_Project/Art/Markers/ArenaMarkerLibrary.asset` | Thư viện marker cho ARCore | Tạo bằng menu **Tạo thư viện marker** từ hai ảnh trên | Của project | `ARTrackedImageManager` trong scene thử AR | Có (14,8 KB, gồm dữ liệu nhận dạng ARCore tạo lúc build) |
| `Assets/_Project/Art/Arena/` (`TargetBoard`, `FloorRing`, 4 vật liệu `Arena*` và `ShotGlow.mat`) | Mesh và vật liệu của mục tiêu, vòng sàn, biên sân; vật liệu phát sáng của tia laser, đạn và vụ nổ | Tự tạo bằng `ArenaArtBuilder` (menu **Dựng lại asset sân**) | Của project | Sân và mục tiêu tập bắn | Có |
| `Assets/_Project/Prefabs/PracticeTarget.prefab` | Mục tiêu tập bắn có collider và thanh máu | Tự tạo bằng `ArenaArtBuilder` | Của project | `ArenaView` trong scene thử AR | Có |
| `Documentation/Print/arena-markers-a4.pdf` | Hai trang A4 để in marker | Tự tạo bằng `Tools/generate_markers.py`; chữ trên trang dùng LiberationSans (SIL OFL 1.1) từ `Assets/TextMesh Pro/Fonts/` | Của project | In ra giấy, xem mục 12 của `BUILD_GUIDE.md` | Không |
| `Assets/TutorialInfo/`, `Assets/Readme.asset` | Trang giới thiệu của template | Template URP của Unity | Unity Companion | Không dùng | Chỉ script `Readme.cs` (0,1 KB) |

---

## Việc cần xử lý

Không có.

## Asset đã xoá

- **EmojiOne** (25/12/2026, đã được phê duyệt): bộ ảnh emoji mẫu đi kèm TMP Essential Resources, trò chơi không dùng và giấy phép thương mại không rõ. Đã xoá ảnh, file mô tả, sprite asset và tham chiếu trong `TMP Settings`. Nếu import lại TMP Essential Resources, bộ ảnh này sẽ quay lại và phải xoá lần nữa.

---

## Asset 3D, âm thanh, hiệu ứng

Chưa có asset tải từ ngoài. Sân, mục tiêu (M3) và hiệu ứng bắn (M4) là hình tạm tự dựng bằng code (xem bảng trên), sẽ thay bằng mẫu chính thức ở M5. Phòng thử `MarkerRoom.prefab` chỉ gồm khối dựng sẵn của Unity, dùng cho test và không vào APK.

---

*Cập nhật lần cuối: M4 phần A (25/12/2026).*
