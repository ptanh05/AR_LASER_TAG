# Nhật ký thay đổi — AR Laser Tag

Định dạng theo [Keep a Changelog](https://keepachangelog.com/vi/1.1.0/).
Phiên bản theo [Semantic Versioning](https://semver.org/lang/vi/).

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
