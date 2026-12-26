# CLAUDE.md — AR Laser Tag

Tài liệu làm việc cho mọi phiên Claude Code trên project này.

---

## 1. Quy trình bắt buộc khi bắt đầu phiên

Mỗi phiên Claude Code phải thực hiện theo thứ tự sau trước khi làm bất cứ việc gì:

1. Đọc file này (`CLAUDE.md`).
2. Đọc `Documentation/ROADMAP.md`.
3. Chạy `git status` và xem các thay đổi chưa commit.
4. Xác định milestone hiện tại.
5. Báo cáo trạng thái hiện tại và đề xuất bước tiếp theo.

---

## 2. Quy tắc phê duyệt

**Phân tích → Đề xuất → Chờ phê duyệt → Triển khai → Kiểm thử → Báo cáo**

- Developer đã duyệt trước mọi milestone ngày 25/12/2026. Vẫn phải hỏi trước khi xóa asset của developer, đổi phiên bản Unity, dùng tài khoản hoặc tiền, và push.
- Mỗi lần chỉ làm một milestone.
- Trước khi thực hiện bất kỳ thay đổi quan trọng nào (thêm/xóa package, đổi cấu hình dự án, sửa scene/prefab), phải đề xuất và chờ phê duyệt.
- Nếu phát hiện vấn đề nằm ngoài phạm vi milestone hiện tại, ghi nhận lại nhưng không xử lý ngay.

---

## 3. Hành động bị cấm

Các việc sau **tuyệt đối không làm** khi chưa được phê duyệt rõ ràng:

- Xóa scene, prefab hoặc asset bất kỳ.
- Thay đổi phiên bản Unity đang dùng.
- Thay đổi nhiều package cùng lúc mà không có kế hoạch cụ thể.
- Push code lên GitHub hoặc bất kỳ remote repository nào.
- Ghi đè asset, file `.blend` hoặc file nhị phân lớn.
- Đặt secret key (API key, token) trong code phía client.
- Chạy build mà chưa được phê duyệt kế hoạch build.

---

## 4. Trạng thái kiểm thử

Mỗi tính năng mang đúng một trạng thái — trạng thái cao nhất đã có bằng chứng:

| Trạng thái | Bằng chứng cần có |
|---|---|
| `IMPLEMENTED` | Code đã viết |
| `COMPILED` | Unity biên dịch, Console 0 lỗi, 0 cảnh báo |
| `UNIT TESTED` | Test EditMode chạy và đạt |
| `PLAYMODE TESTED` | Test PlayMode hoặc XR Simulation chạy và đạt |
| `DEVICE VERIFIED` | Chạy trên điện thoại thật; phải có ảnh, video hoặc log làm bằng chứng |
| `PRODUCTION READY` | Đạt cả hiệu năng, ổn định và nghiệm thu milestone |

**Không bao giờ ghi `DEVICE VERIFIED` nếu chưa chạy trên điện thoại thật.**

---

## 5. Kiến trúc — quy tắc bắt buộc

### 5.1 Danh sách module và phụ thuộc được phép

| Module (assembly) | Được phép tham chiếu |
|---|---|
| `ARLaserTag.Core` | (không có) |
| `ARLaserTag.Utilities` | Core |
| `ARLaserTag.AR` | Core, Utilities, AR Foundation |
| `ARLaserTag.Combat` | Core, Utilities |
| `ARLaserTag.Weapons` | Core, Utilities, Combat (không được tham chiếu AR hay Gameplay) |
| `ARLaserTag.Gameplay` | Core, Utilities, Combat (không được tham chiếu AR hay AR Foundation) |
| `ARLaserTag.Player` | Core, Utilities |
| `ARLaserTag.Online` | Core, Utilities (module duy nhất được gọi máy chủ qua internet) |
| `ARLaserTag.Multiplayer` | Core, Utilities, Combat, Weapons, Gameplay, Player, Netcode for GameObjects (module duy nhất được dùng thư viện mạng; không được tham chiếu AR hay UI) |
| `ARLaserTag.UI` | Core, Utilities, Combat, Weapons, Gameplay, Player, Multiplayer, TMP, uGUI (không được tham chiếu AR) |
| `ARLaserTag.Bootstrap` | Core, Utilities, AR, Combat, Weapons, Gameplay, Player, Online, Multiplayer, UI, Input System, TMP, uGUI |
| `ARLaserTag.Editor` | (editor only) |
| `ARLaserTag.Tests.EditMode` | Mọi module trên, trừ Editor |
| `ARLaserTag.Tests.PlayMode` | Mọi module trên, trừ Editor |

Phụ thuộc vòng sẽ gây lỗi biên dịch — đây là điều tốt, không phải lỗi cần workaround.

### 5.2 Hệ tọa độ sân đấu

Mọi tọa độ gameplay phải nằm trong **hệ tọa độ sân đấu** (`ArenaCoordinateSystem`), không dùng trực tiếp tọa độ AR của từng máy. Quy tắc này giúp thêm multiplayer mà không cần viết lại gameplay.

### 5.3 Dữ liệu thiết lập

Thông số gameplay (thời gian, khoảng cách, ngưỡng) phải nằm trong `ScriptableObject`. Không viết cứng số magic trong script logic.

### 5.4 Không có GameManager

Không tạo singleton `GameManager`. Điểm khởi tạo duy nhất là `AppBootstrap`. Các dịch vụ được truyền qua interface, không lấy qua `FindObjectOfType` hoặc biến static.

### 5.5 Giao diện người dùng

- Toàn bộ text hiển thị cho người dùng phải bằng **tiếng Việt có dấu**.
- Mọi nút bấm phải có chức năng hoặc không hiển thị.
- Touch target tối thiểu 48 dp.
- Safe area phải được tôn trọng.

---

## 6. Quy tắc ngôn ngữ

- **Code identifier (tên class, biến, hàm, file):** tiếng Anh.
- **Comment, chuỗi UI, tên menu, tài liệu:** tiếng Việt có dấu.
- **Prefix log:** `[ARLT]` cho mọi log quan trọng.
- **Comment** chỉ viết khi lý do không tự hiện qua tên.

---

## 7. Quy tắc asset

- Chỉ dùng CC0, OFL hoặc giấy phép cho phép dùng thương mại rõ ràng.
- Mỗi asset phải có mục trong `Documentation/ASSET_INVENTORY.md` trước khi tích hợp.
- Không đưa asset của Unity Asset Store hoặc giấy phép hạn chế lên repository công khai.
- Kiểm tra giấy phép trong file tải về, không chỉ dựa vào nhãn trên trang web.

---

## 8. Phiên bản quan trọng

| Thành phần | Phiên bản |
|---|---|
| Unity | 6000.3.31f1 (LTS) |
| Render Pipeline | URP 17.3 |
| AR Foundation | 6.3.5 |
| Google ARCore XR Plugin | 6.3.5 |
| XR Management | 4.6.1 |
| XR Core Utils | 2.6.0 |
| Netcode for GameObjects | 2.14.0 |
| Input System | Only (activeInputHandler = 1) |
| Scripting Backend | IL2CPP |
| Kiến trúc | ARM64 |
| Android API tối thiểu | 29 |
| Android API mục tiêu | 36 |
| Application ID (tạm) | com.arlasertag.prototype |

---

## 9. Lệnh thường dùng

### Chạy test trong Unity (batch mode)
```
# <Unity> = C:\Program Files\Unity\Hub\Editor\6000.3.31f1\Editor\Unity.exe
# Đóng project trong Unity Editor trước. Không thêm -quit khi chạy test; PlayMode không dùng -nographics.
# Chạy tại thư mục gốc project; tạo thư mục kết quả một lần (Git đã bỏ qua thư mục này)
md test-results

# EditMode tests
"<Unity>" -batchmode -projectPath "C:\Workspace\ARLaserTag" -runTests -testPlatform editmode -testResults test-results\editmode.xml -logFile logs\editmode.log

# PlayMode tests
"<Unity>" -batchmode -projectPath "C:\Workspace\ARLaserTag" -runTests -testPlatform playmode -testResults test-results\playmode.xml -logFile logs\playmode.log
```

### Cấu hình project (menu Unity)
```
AR Laser Tag → Cấu hình project          # ProjectConfigurator.ConfigureAll()
AR Laser Tag → Tạo scene thử AR          # SmokeTestSceneBuilder.Build(); batch mode từ chối ghi đè scene đang có
AR Laser Tag → Tạo thư viện marker       # ArenaMarkerLibraryBuilder.BuildFromMenu()
AR Laser Tag → Tạo phòng thử marker      # MarkerRoomBuilder.Build(); dùng cho test PlayMode, không vào APK
AR Laser Tag → Dựng lại asset sân         # ArenaArtBuilder.Rebuild(); mesh, vật liệu, prefab mục tiêu
AR Laser Tag → Dựng lại asset súng        # WeaponArtBuilder.Rebuild(); prefab súng, hiệu ứng
AR Laser Tag → Dựng lại mục tiêu và boss  # TargetArtBuilder.Rebuild(); prefab và thông số từng loại mục tiêu, boss
AR Laser Tag → Dựng lại tất cả           # RebuildAll.Run(); đúng thứ tự phụ thuộc, batch mode cần thêm -forceRebuildScene
AR Laser Tag → Build APK thử             # AndroidBuilder.BuildDevelopmentApk()
AR Laser Tag → Build APK phát hành       # AndroidBuilder.BuildReleaseApk(); khóa ký: mục 18 của BUILD_GUIDE.md
AR Laser Tag → Build AAB cho Google Play # AndroidBuilder.BuildReleaseBundle()
(chỉ dòng lệnh) APK cho máy cũ             # AndroidBuilder.BuildOldPhoneApk(); Android 9, có mã 32-bit
```

### Tạo và kiểm tra marker
```
python Tools\generate_markers.py           # tạo lại ảnh marker và file PDF để in
python Tools\generate_markers.py --check   # chỉ kiểm tra file đang có, không ghi gì
```
Đổi ảnh marker thì phải in lại giấy và chạy lại menu **Tạo thư viện marker**.

### Dựng lại mô hình và âm thanh
```
"C:\Program Files\Blender Foundation\Blender 5.1\blender.exe" --background --factory-startup --python Tools\blender\build_models.py
python Tools\prepare_sfx.py <thư mục Audio của bộ Sci-Fi Sounds>
```
Sau đó chạy menu **Dựng lại tất cả**. Mô hình không có texture: màu, độ sáng và bóng nằm trong đỉnh.

### Build APK từ dòng lệnh
```
"<Unity>" -batchmode -nographics -quit -buildTarget Android -projectPath "C:\Workspace\ARLaserTag" -executeMethod ARLaserTag.Editor.AndroidBuilder.BuildDevelopmentApk -androidSdkRoot "<SDK>" -androidNdkRoot "<NDK>" -androidJdkRoot "<JDK>" -logFile logs\build.log
```
Ba đường dẫn SDK/NDK/JDK nằm ở mục 2.2 của `Documentation/BUILD_GUIDE.md`.

### Cài APK lên điện thoại
Cần thêm `adb` vào PATH trước, xem mục 2.3 của `Documentation/BUILD_GUIDE.md`.
```
adb install -r Builds\Android\ARLaserTag-dev.apk
```

### Đọc log từ điện thoại (lọc theo prefix)
```
adb logcat -s Unity | findstr /C:"[ARLT]"
```

### Kiểm tra trang nhớ 16 KB
```
python -I Tools\check-16kb.py Builds\Android\ARLaserTag-dev.apk
```

---

## 10. Ghi chú kiến trúc bổ sung

- `ARSession` component phải để **Disabled** trong scene; `ARSessionManager` tự bật khi vào giai đoạn Starting.
- Ghi log với prefix `[ARLT]` tại mỗi thay đổi Phase và thay đổi TrackingStatus — đây là bằng chứng thiết bị.
- Không log mỗi frame, không cấp phát bộ nhớ mỗi frame.
- Trong trận nhiều người, chỉ `RoomServer` trên máy chủ phòng được đổi máu, điểm và kết quả. Máy khách gửi ý định bắn, không gửi kết quả.
- Đừng tạo `Assets/DefaultNetworkPrefabs.asset`; game không dùng NetworkObject.
- Nếu camera bị đen trên Vulkan, thử OpenGLES3 trước khi điều tra sâu hơn.
- Trên máy ảo Android phải mở ứng dụng với `-force-gles30` (mục 7.1 của `Documentation/BUILD_GUIDE.md`); máy ảo không kiểm tra được AR.
- `NetworkManifest` khai báo quyền `INTERNET` và `CHANGE_WIFI_MULTICAST_STATE` cho chơi qua Wi-Fi. Khi nâng targetSdk lên 37 phải xin thêm `ACCESS_LOCAL_NETWORK` lúc chạy ([nguồn](https://developer.android.com/privacy-and-security/local-network-permission)). Đổi dữ liệu gửi qua mạng thì sửa cả `privacy.txt`, `PRIVACY_POLICY.md` và mục 3 của `STORE_LISTING.md`.
- Nếu ARCore lỗi với `GameActivity`, thử chuyển sang `Activity` trong Player Settings.
