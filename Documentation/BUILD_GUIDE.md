# Hướng dẫn build — AR Laser Tag

Hướng dẫn này mô tả các bước từ khi mở project đến khi cài APK lên điện thoại và đọc log.

---

## 1. Mở project

1. Mở **Unity Hub**.
2. Chọn **Open → Add project from disk**.
3. Trỏ đến `C:\Workspace\ARLaserTag`.
4. Chọn editor **6000.3.31f1** (xem mục 2 để cài nếu chưa có).
5. Chờ Unity import asset và biên dịch script lần đầu (có thể mất vài phút).
6. Kiểm tra Console: không được có lỗi.

---

## 2. Cài Unity 6000.3.31f1 và module Android

### 2.1 Cài Editor

1. Mở **Unity Hub → Installs → Install Editor**.
2. Tìm phiên bản **6000.3.31f1 (LTS)**.
   - Nếu không thấy: chọn **Archive** → tải từ trang Unity Archive.
3. Trong bước chọn module, bắt buộc tích:
   - **Android Build Support**
   - **Android SDK & NDK Tools** (xem mục 2.2 nếu muốn dùng lại SDK của 6000.4)
   - **OpenJDK**
4. Nhấn **Install** và chờ hoàn thành.

### 2.2 Dùng lại SDK, NDK và JDK của Unity 6000.4.7f1

Trên máy đang phát triển, Unity 6000.3.31f1 chỉ cài phần Android Build Support, **không** cài SDK, NDK và OpenJDK riêng. Ba bộ công cụ này lấy từ bản Unity 6000.4.7f1 đã có sẵn:

| Công cụ | Đường dẫn (bên trong `C:\Program Files\Unity\Hub\Editor\6000.4.7f1\Editor\Data\PlaybackEngines\AndroidPlayer\`) | Phiên bản |
|---|---|---|
| Android SDK | `SDK` | Platform 34, 35, 36; build-tools 36.0.0 |
| Android NDK | `NDK` | 27.2.12479018 |
| JDK | `OpenJDK` | 17.0.9, có lỗi bảo mật, xem ghi chú dưới |

- **Build từ dòng lệnh:** truyền ba đường dẫn này bằng tham số (xem mục 6.2). Không cần sửa Preferences.
- **Build từ menu Unity:** vào **Edit → Preferences → External Tools**, bỏ tích mục "Installed with Unity" của JDK, SDK, NDK rồi điền ba đường dẫn trên.

> Unity lưu các đường dẫn này theo tài khoản Windows, dùng chung cho mọi bản Unity 6. Nếu gỡ bản 6000.4.7f1 thì phải cài SDK, NDK, OpenJDK cho bản 6000.3 qua Unity Hub.

**Lỗi bảo mật Java4Shell (CVE-2026-114938).** JDK 17.0.9 bị lỗi trên CPU có AVX-512 VBMI, và máy đang phát triển có loại CPU này. Game đã build không bị ảnh hưởng; Unity đánh giá rủi ro cho máy build là thấp ([nguồn](https://unity.com/unity-java4shell-vulnerability)). Bản đã vá là 17.0.21.1.

- **Cách sửa hẳn:** trong Unity Hub, mở **Add modules** của bản 6000.3.31f1 và cài **OpenJDK** (tải khoảng 115 MB, chiếm khoảng 240 MB), rồi đổi `-androidJdkRoot` ở mục 6.2 sang thư mục `OpenJDK` của bản 6000.3.31f1.
- **Trong lúc chưa cài:** chạy `set JAVA_TOOL_OPTIONS=-XX:-UseBASE64Intrinsics` trong cửa sổ lệnh trước khi build ([nguồn](https://adoptium.net/news/2026/11/temurin-november-2026-cspu-java4shell)). Cách này **chỉ chặn được một phần**: đo ngày 27/12/2026, tiến trình Gradle chính và Gradle Daemon nhận cài đặt, còn trình quản lý SDK và một tiến trình Gradle khác do Unity mở thì không. Không build project hay thư viện từ nguồn lạ cho tới khi cài bản đã vá.

### 2.3 Thêm `adb` vào PATH (một lần)

`adb` là công cụ nói chuyện với điện thoại, nằm sẵn trong bộ SDK ở trên. Các lệnh `adb` trong tài liệu này chỉ chạy được sau khi Windows biết chỗ của nó:

1. Mở menu Start, gõ **environment variables**, chọn **Edit environment variables for your account**.
2. Chọn dòng **Path** → **Edit** → **New**, dán đường dẫn:
   ```
   C:\Program Files\Unity\Hub\Editor\6000.4.7f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools
   ```
3. Nhấn **OK**, đóng cửa sổ lệnh đang mở rồi mở lại. Gõ `adb version` để kiểm tra.

> Máy đã cài Android Studio thì có thể dùng `%LOCALAPPDATA%\Android\Sdk\platform-tools`. Chỉ thêm một trong hai, vì hai bản `adb` khác phiên bản chạy cùng lúc sẽ ngắt kết nối của nhau.

---

## 3. Kết nối điện thoại thật

### 3.1 Bằng cáp USB

> Thực hiện một lần trên mỗi điện thoại mới.

1. Vào **Cài đặt → Thông tin điện thoại**.
2. Nhấn vào **Số phiên bản** (Build number) **7 lần liên tiếp** cho đến khi thấy thông báo "Bạn là developer".
3. Quay lại **Cài đặt → Tùy chọn nhà phát triển** (Developer options).
4. Bật **USB debugging**.
5. Kết nối điện thoại với máy tính qua cáp USB; chấp nhận hộp thoại "Cho phép USB debugging" trên điện thoại.
6. Kiểm tra kết nối: `adb devices` phải hiện serial number của điện thoại.

### 3.2 Bằng Wi-Fi, không cần cáp (Android 11 trở lên)

1. Điện thoại và máy tính dùng chung một mạng Wi-Fi.
2. Trên điện thoại: **Tùy chọn nhà phát triển → Gỡ lỗi qua Wi-Fi** (Wireless debugging), bật lên rồi chạm vào dòng chữ để mở màn hình ghép nối.
3. Ghép nối theo một trong hai cách:
   - **Có Android Studio:** **Device Manager → Pair Devices Using Wi-Fi**, quét mã QR hoặc nhập mã 6 số.
   - **Chỉ có `adb`:** trên điện thoại chọn **Ghép nối thiết bị bằng mã ghép nối**, rồi gõ hai lệnh dưới đây. Địa chỉ và cổng lấy từ màn hình điện thoại; cổng ghép nối và cổng kết nối là hai số khác nhau.
     ```
     adb pair <địa chỉ IP>:<cổng ghép nối>
     adb connect <địa chỉ IP>:<cổng kết nối>
     ```
4. Chỉ cần ghép nối một lần; sau đó `adb devices` thấy điện thoại như khi cắm cáp.

Nguồn: [Run apps on a hardware device](https://developer.android.com/studio/run/device).

### 3.3 Không kết nối được bằng cả hai cách

Gửi file APK sang điện thoại rồi mở để cài. AR vẫn chạy bình thường nhưng không đọc được log trên máy tính.

> Kiểm tra model điện thoại trong [danh sách thiết bị hỗ trợ ARCore](https://developers.google.com/ar/devices) trước khi tiến hành build.

---

## 4. Cấu hình project (bắt buộc, chỉ làm một lần)

Chạy menu **AR Laser Tag → Cấu hình project** trong Unity Editor.

Thao tác này gọi `ProjectConfigurator.ConfigureAll()` và tự động thực hiện:
- Đặt tên công ty, tên ứng dụng, phiên bản và Application ID.
- Đặt Android API tối thiểu = 29, API mục tiêu = 36.
- Đặt Scripting Backend = IL2CPP, Architecture = ARM64, Application Entry Point = GameActivity.
- Đặt Graphics API theo thứ tự: Vulkan, OpenGLES3.
- Khóa màn hình nằm ngang (Landscape Left).
- Chỉ dùng Input System mới.
- XR Management: ARCore cho Android (AR Required, Depth Optional); XR Simulation cho chạy thử trong Editor.
- Thêm `ARBackgroundRendererFeature` vào `Mobile_Renderer` và `PC_Renderer`.
- Thêm `ARCommandBufferSupportRendererFeature` vào `Mobile_Renderer` (cần cho Vulkan).
- Đặt Depth Priming Mode của renderer là Disabled (cần cho XR Simulation).
- Đặt bộ đệm âm thanh 256 mẫu để tiếng súng ít trễ.

Mỗi mục đều được đọc lại sau khi đặt; nếu không khớp, hàm báo lỗi và dừng.

Hàm này **idempotent**: chạy nhiều lần không gây hại. Nếu ném exception, kiểm tra Console để biết nguyên nhân.

**Chạy từ dòng lệnh (batch mode):**
```
"C:\Program Files\Unity\Hub\Editor\6000.3.31f1\Editor\Unity.exe" ^
  -batchmode -nographics -buildTarget Android ^
  -projectPath "C:\Workspace\ARLaserTag" ^
  -executeMethod ARLaserTag.Editor.ProjectConfigurator.ConfigureAll ^
  -logFile logs\configure.log ^
  -quit
```

---

## 5. Tạo scene thử AR

Chạy menu **AR Laser Tag → Tạo scene thử AR** trong Unity Editor.

Thao tác này gọi `SmokeTestSceneBuilder.Build()` và tự động tạo:
- `Assets/_Project/Scenes/ARSmokeTest.unity` (scene thử tối giản).
- `Assets/_Project/ScriptableObjects/ArTrackingSettings.asset` (cài đặt tracking).
- `Assets/_Project/Art/Fonts/ARLaserTag_Vi.asset` (font có đủ chữ tiếng Việt, tạo từ LiberationSans).
- `Assets/_Project/ScriptableObjects/CalibrationSettings.asset` (ngưỡng căn chỉnh sân), nếu chưa có.
- `Assets/_Project/Art/Markers/ArenaMarkerLibrary.asset` (thư viện hai marker).
- Đặt scene này là scene duy nhất được bật trong Build Settings.

Nếu scene đã tồn tại, menu hỏi xác nhận trước khi ghi đè. Ở batch mode, hàm báo lỗi và dừng, trừ khi thêm tham số `-forceRebuildScene`.

**Scene ARSmokeTest gồm:**
- Cảnh báo an toàn AR (xuất hiện đầu tiên, người dùng phải chấp nhận).
- Yêu cầu quyền camera.
- Hình camera AR thật (sau khi được cấp quyền).
- Dòng trạng thái theo dõi AR bằng tiếng Việt.
- Dòng chẩn đoán: vị trí camera (m, 2 chữ số thập phân), FPS, graphics API.
- Nút "Thử lại" (chỉ khi thất bại và có thể thử lại).
- Nút "Mở Cài đặt" (chỉ khi quyền camera bị chặn vĩnh viễn).
- Bảng căn chỉnh sân ở cạnh dưới (chỉ khi AR đang chạy): hướng dẫn, số đo, nút căn chỉnh, nút kiểm tra bằng marker B và ô chọn khoảng cách thước.

Các menu tạo asset riêng lẻ của M2:
- **AR Laser Tag → Tạo thư viện marker**: tạo lại thư viện sau khi đổi ảnh marker.
- **AR Laser Tag → Tạo phòng thử marker**: tạo lại phòng giả lập cho test PlayMode.

Ảnh marker và file PDF để in được tạo bằng `python Tools\generate_markers.py`; thêm `--check` để chỉ kiểm tra file đang có.

---

## 6. Build APK phát triển

### 6.1 Build từ menu Unity

Chạy menu **AR Laser Tag → Build APK thử**.

Thao tác này gọi `AndroidBuilder.BuildDevelopmentApk()`. APK được lưu tại:
```
Builds\Android\ARLaserTag-dev.apk
```

Nếu build thất bại, hàm ném exception và Unity hiện lỗi trong Console.

### 6.2 Build từ dòng lệnh

```
"C:\Program Files\Unity\Hub\Editor\6000.3.31f1\Editor\Unity.exe" ^
  -batchmode -nographics -buildTarget Android ^
  -projectPath "C:\Workspace\ARLaserTag" ^
  -executeMethod ARLaserTag.Editor.AndroidBuilder.BuildDevelopmentApk ^
  -androidSdkRoot "C:\Program Files\Unity\Hub\Editor\6000.4.7f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK" ^
  -androidNdkRoot "C:\Program Files\Unity\Hub\Editor\6000.4.7f1\Editor\Data\PlaybackEngines\AndroidPlayer\NDK" ^
  -androidJdkRoot "C:\Program Files\Unity\Hub\Editor\6000.4.7f1\Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK" ^
  -logFile logs\build.log ^
  -quit
```

Đóng project trong Unity Editor trước khi chạy: mỗi project chỉ mở được trong một Unity tại một thời điểm.

Dùng `-buildOutput <đường dẫn file .apk>` để lưu APK ở chỗ khác.

### 6.3 Bản cho điện thoại cũ

Bản phát hành chỉ chạy trên Android 10 trở lên, chip 64-bit. Để thử trên máy cũ hơn mà vẫn hỗ trợ ARCore (Android 9, chip 32-bit), build bằng `-executeMethod ARLaserTag.Editor.AndroidBuilder.BuildOldPhoneApk`. Kết quả là `Builds\Android\ARLaserTag-may-cu.apk`, dùng OpenGL ES 3 và có cả mã 32-bit lẫn 64-bit nên nặng hơn (khoảng 80 MB). Cài đặt project được trả lại như cũ sau khi build. Không đưa bản này lên Google Play.

### 6.4 Yêu cầu build

- Phải chạy `ConfigureAll()` ít nhất một lần trước khi build.
- Lần đầu cần internet để Gradle tải thư viện Android.
- Lần build đầu trên máy này mất khoảng 4 phút (231 giây, đo ngày 25/12/2026). Các lần sau nhanh hơn nhờ cache trong `Library/`.

---

## 7. Cài APK lên điện thoại

```
adb install -r Builds\Android\ARLaserTag-dev.apk
```

- `-r`: ghi đè bản cũ nếu đã cài.
- Nếu có nhiều thiết bị: thêm `-s <serial>` để chỉ định đúng máy (`adb devices` để xem serial).

**Khởi chạy từ dòng lệnh (tùy chọn):**
```
adb shell am start -n com.arlasertag.prototype/com.unity3d.player.UnityPlayerGameActivity
```

Thay `UnityPlayerGameActivity` bằng `UnityPlayerActivity` nếu chuyển sang `Activity` (xem mục 11).

### 7.1 Chạy trên máy ảo Android Studio

Máy ảo chỉ dùng để xem giao diện và các nhánh báo lỗi. **Không kiểm tra được AR trên máy ảo**, vì ARCore cho máy ảo chỉ hỗ trợ app x86 ([nguồn](https://developers.google.com/ar/develop/java/emulator)), còn APK của dự án là ARM64.

Trên máy ảo phải mở ứng dụng bằng lệnh dưới đây để dùng OpenGL ES 3:

```
adb -s emulator-5554 install -r Builds\Android\ARLaserTag-dev.apk
adb -s emulator-5554 shell "am start -n com.arlasertag.prototype/com.unity3d.player.UnityPlayerGameActivity -e unity '-force-gles30'"
```

Nếu chạm vào biểu tượng ứng dụng như bình thường, bản Development sẽ dùng Vulkan và **bị sập sau vài giây**. Lỗi `SIGSEGV` nằm trong trình điều khiển Vulkan của máy ảo (`vulkan.ranchu.so`, hàm `vkSetDebugUtilsObjectName`), không nằm trong code của dự án. Vulkan trên điện thoại thật chưa được kiểm tra.

Ngay sau khi máy ảo khởi động xong, Android có thể tự tắt ứng dụng vì thiếu RAM (máy ảo Pixel 9 chỉ có 2 GB). Log ghi `LOW_MEMORY`. Chờ khoảng một phút rồi mở lại bằng lệnh trên.

| Kiểm tra trên máy ảo Pixel 9, Android 17 (API 37), 25/12/2026 | Kết quả |
|---|---|
| Cài APK | Đạt |
| Chạy trên hệ điều hành dùng trang nhớ 16 KB | Đạt (máy ảo này dùng trang nhớ 16 KB) |
| Mở bằng Vulkan | Sập do trình điều khiển máy ảo |
| Mở bằng OpenGL ES 3 | Đạt |
| Cảnh báo an toàn, tiếng Việt đủ dấu, màn hình ngang | Đạt |
| Thiếu dịch vụ ARCore → mở CH Play để cài | Đạt |
| Bỏ qua việc cài → báo lỗi tiếng Việt và hiện nút "Thử lại" | Đạt |
| Nút "Thử lại" chạy lại từ đầu | Đạt |
| Ra màn hình chính rồi quay lại, tắt rồi mở màn hình | Đạt |
| Hộp thoại xin quyền camera | Chưa kiểm tra được (chỉ hiện sau khi có dịch vụ ARCore) |
| Hình camera AR, theo dõi chuyển động | Không kiểm tra được trên máy ảo |

Bảng trên là của APK M1. Với APK của M2, đã thử lại các bước cài đặt, mở bằng OpenGL ES 3, cảnh báo an toàn và đi tới bước cài dịch vụ ARCore; tất cả đạt. Quét marker và căn chỉnh sân không thử được trên máy ảo.

---

## 8. Đọc log từ điện thoại

Mọi sự kiện quan trọng của ứng dụng được ghi với prefix `[ARLT]`.

**Lọc log theo prefix:**
```
adb logcat -s Unity | findstr /C:"[ARLT]"
```

**Xem tất cả log Unity:**
```
adb logcat -s Unity
```

**Lưu log ra file:**
```
adb logcat -s Unity | findstr /C:"[ARLT]" > logs\device.log
```

**Các dòng log cần thấy khi mọi thứ hoạt động đúng:**
```
[ARLT] Pha thay đổi: CheckingSupport (lý do: None)
[ARLT] Pha thay đổi: InstallingServices (lý do: None)      (chỉ khi cần cài dịch vụ ARCore)
[ARLT] Pha thay đổi: RequestingCameraPermission (lý do: None)
[ARLT] Pha thay đổi: Starting (lý do: None)
[ARLT] Pha thay đổi: Running (lý do: None)
[ARLT] Tracking thay đổi: Lost/Initializing
[ARLT] Tracking thay đổi: Good/None
```

**Khi căn chỉnh sân và kiểm tra bằng marker B:**
```
[ARLT] Căn chỉnh: pha → SearchingMarker (lý do: None)
[ARLT] Căn chỉnh: pha → Sampling (lý do: None)
[ARLT] Căn chỉnh: pha → Calibrated (lý do: None)
[ARLT] Kiểm tra marker B: sai số vị trí = …
[ARLT] Đã ghi kết quả kiểm tra marker vào …
```

---

## 9. Danh sách kiểm tra M1 trên thiết bị thật

Ghi kết quả vào bảng sau sau khi chạy thử trên điện thoại:

| # | Kiểm tra | Kết quả | Ngày | Ghi chú |
|---|---|---|---|---|
| 1 | APK cài được, không lỗi khi cài | | | |
| 2 | Ứng dụng mở không crash | | | |
| 3 | Cảnh báo an toàn hiển thị bằng tiếng Việt có dấu | | | |
| 4 | Nhấn chấp nhận cảnh báo → ứng dụng xin quyền camera | | | |
| 5 | Từ chối quyền → hiện thông báo cần quyền camera và nút "Thử lại"; từ chối hẳn → hiện nút "Mở Cài đặt" | | | |
| 6 | Cấp quyền → thấy hình camera thật (không đen) | | | |
| 7 | Trạng thái tracking hiển thị bằng tiếng Việt | | | |
| 8 | Tracking chuyển từ "Đang làm quen với không gian…" sang "Theo dõi chuyển động tốt" | | | |
| 9 | Dòng chẩn đoán hiển thị vị trí, FPS, graphics API | | | |
| 10 | FPS > 20 (không bị giật nặng) | | | |
| 11 | Log `[ARLT]` xuất hiện đúng lúc, không log mỗi frame | | | |
| 12 | Nút "Thử lại" hoạt động khi có lỗi | | | |
| 13 | Nút "Mở Cài đặt" mở đúng trang cài đặt của ứng dụng; cấp quyền rồi quay lại thì AR tự chạy tiếp | | | |
| 14 | Để yên 3 phút khi AR đang chạy: màn hình không tự tắt | | | |

---

## 10. Kiểm tra trang nhớ 16 KB

Từ 01/02/2027, bản cập nhật trên Google Play không hỗ trợ trang nhớ 16 KB sẽ không phát hành được. Kiểm tra ngay từ bản build M1.

```
python -I Tools\check-16kb.py Builds\Android\ARLaserTag-dev.apk
```

Script sẽ liệt kê từng file `.so` trong APK và cho biết có đạt căn chỉnh 16 KB hay không.

**Đối chiếu bằng công cụ của Google (nếu cần):**
```
"C:\Program Files\Unity\Hub\Editor\6000.4.7f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\build-tools\36.0.0\zipalign.exe" -c -P 16 -v 4 Builds\Android\ARLaserTag-dev.apk
```

Dòng cuối phải là `Verification successful`. Lệnh này chỉ kiểm tra vị trí file trong APK; phần bên trong từng file `.so` do script Python ở trên kiểm tra.

> Unity 6 đã hỗ trợ 16 KB. Rủi ro nằm ở thư viện `.so` của bên thứ ba (ARCore, Unity Transport). Nếu có thư viện không đạt, cần cập nhật lên phiên bản mới hoặc thay thế.

---

## 11. Xử lý sự cố thường gặp

### Camera hiển thị màu đen

- **Nguyên nhân phổ biến:** lỗi Vulkan trên một số máy.
- **Cách thử:** vào **Player Settings → Graphics APIs**, chuyển OpenGLES3 lên trên Vulkan.
- Nếu ổn với OpenGLES3: ghi nhận vào báo cáo M1 để xử lý dần.

### Thiết bị không hỗ trợ

- Ứng dụng hiện thông báo "Điện thoại này không hỗ trợ AR nên không vào trận được".
- Kiểm tra model máy trong [danh sách hỗ trợ ARCore](https://developers.google.com/ar/devices).
- Máy không có trong danh sách thì không chạy được AR; phải dùng máy khác.
- Máy thiếu con quay hồi chuyển được báo ngay, không mời cài dịch vụ AR. Log ghi dòng `[ARLT] Kiểm tra AR: …`.

### Google Play Services for AR chưa cài

- Ứng dụng sẽ hỏi người dùng cài ARCore từ Google Play.
- Dòng "Đang cài đặt dịch vụ ARCore…" hiển thị trong lúc chờ.
- Sau khi cài xong, trạng thái chuyển sang xin quyền camera tự động.

### Lỗi Gradle khi build

- Xem log tại `logs\build.log`, tìm dòng `BUILD FAILED`.
- Lỗi `Could not find SDK` → kiểm tra lại đường dẫn SDK trong Preferences.
- Lỗi `Minimum target SDK` → đảm bảo API tối thiểu đặt là 29.
- Lỗi về AGP version → thường do package ARCore không phù hợp; kiểm tra lại phiên bản.

### Báo "có mảnh thừa hoặc thiếu" khi build, hoặc game đứng ở màn hình tối khi mở

- **Nguyên nhân:** bộ đệm build còn sót file của lần build trước. Hay gặp khi chép cả thư mục `Library` sang chỗ khác.
- **Cách sửa:** đóng Unity, xóa thư mục `Library/Bee` rồi build lại. Unity tự tạo lại thư mục này.

### GameActivity không tương thích ARCore

- **Triệu chứng:** crash ngay khi mở, hoặc camera không hoạt động.
- **Cách thử:** vào **Player Settings → Android → Application Entry Point**, chuyển từ `GameActivity` sang `Activity`.
- Build lại và thử trên máy.

### Quyền camera bị chặn hẳn

- Trên các bản Android mới, nếu người dùng từ chối 2 lần, hệ thống không cho hỏi lại.
- Ứng dụng phải hiện nút "Mở Cài đặt" để người dùng vào Settings cấp thủ công.
- Hành vi này đã được xử lý trong `ARSessionManager` và `SessionStatusPanel`.

---

## 12. In và đo marker (M2, phần B)

Cần có: điện thoại Android 10 trở lên hỗ trợ ARCore, máy in A4, giấy mờ (không bóng), thước dây từ 5 m, băng dính, khoảng sàn trống dài khoảng 6 m và đủ sáng. Làm được một mình.

Kiểm tra M1 ở mục 9 trước. Nếu camera hoặc theo dõi chuyển động chưa chạy đúng thì số đo ở đây không có ý nghĩa.

### 12.1 In

1. Mở `Documentation\Print\arena-markers-a4.pdf`, in cả hai trang trên giấy A4 dọc.
2. Chọn tỉ lệ **100%** (Actual size). Không chọn "Fit to page" hoặc "Vừa trang".
3. Đo vạch ở góc dưới bên trái mỗi trang: phải dài đúng **100 mm**. Lệch hơn 1 mm thì in lại, vì máy tính khoảng cách dựa trên kích thước này.
4. Không cắt sát hình và không ép plastic bóng.

Chưa có máy in thì mở `Documentation\Print\marker-a-man-hinh.html` bằng trình duyệt trên laptop, chỉnh theo hướng dẫn trên trang cho hình đúng cỡ thật. Cách này đủ để chơi thử, không dùng để đo sai số.

### 12.2 Dán marker

Hai trang có bố cục giống nhau, nên chỉ cần đặt chúng cùng kiểu dọc theo một cây thước là đúng cả khoảng cách lẫn hướng:

1. Kéo thước dây thẳng trên sàn, dán băng dính hai đầu.
2. Đặt marker **A** phẳng trên sàn, mép phải của tờ giấy chạm dọc theo thước, mũi tên "PHÍA TRƯỚC" chỉ về phía 5 m. Gióng vạch nhỏ ở giữa cạnh phải của hình vào số **0,00 m**.
3. Đặt marker **B** giống hệt: cùng phía của thước, mũi tên cùng chiều với A, vạch nhỏ ở giữa cạnh phải gióng vào số **5,00 m**.
4. Dán bốn góc. Giấy phải phẳng, không vênh.
5. Cất thước hoặc để thước ngoài hình marker.

Đặt lệch 1 cm thì kết quả cũng lệch 1 cm, nên bước này quyết định bảng số đo có dùng được không.

### 12.3 Đo một lượt

1. Mở ứng dụng, chấp nhận cảnh báo, cấp quyền camera, chờ dòng "Theo dõi chuyển động tốt". Hướng camera xuống sàn và đi chậm vài bước để máy nhận ra sàn.
2. Bấm **Quét marker A**. Đứng cạnh marker A, cầm máy phía trên marker khoảng 0,4 m, chúc camera xuống. Giữ yên đến khi đủ 30/30.
3. Đi bộ bình thường tới marker B, camera vẫn nhìn về phía trước hoặc xuống sàn.
4. Kiểm tra dòng khoảng cách là **5,00 m**, bấm **Kiểm tra bằng marker B**, rồi quét B giống như quét A.
5. Đọc dòng "Sai số thật". Giới hạn đặt trước là 10 cm.
6. Quay lại A, bấm **Quét lại marker A** rồi lặp lại cho đủ 5 lượt.

"Độ dao động mẫu" chỉ cho biết các mẫu khi quét A có đều nhau không. Chỉ "Sai số thật" mới cho biết sân lệch bao nhiêu.

### 12.4 Các bài đo

| # | Bài đo | Cách làm | Số lượt |
|---|---|---|---|
| 1 | Sai số ở 5 m, hướng thứ nhất | Như mục 12.3 | 5 |
| 2 | Sai số ở 5 m, hướng vuông góc | Xoay thước 90° trong phòng rồi dán lại **cả A và B** theo mục 12.2. Không chỉ xoay một tờ: vạch gióng nằm ở cạnh phải, nên hai tờ phải cùng chiều thì khoảng cách mới đúng | 5 |
| 3 | Sau khi mất theo dõi | Căn chỉnh và đo B một lần. Che kín camera khoảng 5 giây, bỏ ra, nhìn quanh phòng đến khi hết báo mất theo dõi, rồi đo lại B | 5 |
| 4 | Khoảng cách nhận marker | Bấm **Quét lại marker A** khi máy cách A 1,5 m, tiến lại từ từ, ghi khoảng cách lúc máy bắt đầu đếm mẫu | 3 |
| 5 | Góc nhận marker | Như bài 4 ở khoảng cách 0,4 m, nghiêng máy khoảng 0°, 30°, 45° so với phương thẳng đứng | Mỗi góc 1 |

Ghi kết quả bài 1 đến 3:

| Bài | Lượt | Sai số thật (cm) | Xa/gần hơn thước (cm) | Lệch phải/trái (cm) | Hướng lệch (°) | Ghi chú |
|---|---|---|---|---|---|---|
| | | | | | | |

### 12.5 Lấy file số đo

Bản build phát triển ghi mỗi lần đo B thành một dòng trong file CSV trên điện thoại. Bản phát hành không ghi file này.

```
adb pull /sdcard/Android/data/com.arlasertag.prototype/files/arlt-marker-checks.csv
```

Đường dẫn trên **chưa được thử trên điện thoại thật**. Nếu không thấy file, tìm dòng `[ARLT] Nhật ký kiểm tra marker:` trong log để biết đường dẫn đúng. Nếu không nối được máy tính thì chép số trên màn hình vào bảng ở mục 12.4.

---

## 13. Đo sân và độ trôi (M3, phần B)

Làm sau khi xong mục 12. Giữ nguyên marker A đã dán. Không cần marker B.

### 13.1 Đặt sân

Chơi một mình thì game tự đặt sân, không phải làm mục này. Muốn đo thì vào **Tập tự do**, bấm nút tạm dừng rồi **Chỉnh sân** và **Đặt lại sân** để mở bảng căn chỉnh.

1. Quét marker A như bước 1 và 2 của mục 12.3, rồi bấm **Đặt sân**.
2. Nhìn đường viền màu cyan trên sàn thật, chỉnh chiều rộng và chiều dài cho vừa phòng, không để viền chạm tường hay đồ vật.
3. Bấm **Xác nhận sân**. Phải thấy đủ 5 mục tiêu, mỗi mục tiêu có một vòng tròn trên sàn.

### 13.2 Các bài đo

| # | Bài đo | Cách làm | Số lượt |
|---|---|---|---|
| 1 | Mục tiêu đứng yên khi đi quanh | Dán băng dính tại tâm vòng tròn của 3 mục tiêu. Đi một vòng quanh sân, quay lại từng vòng và đo bằng thước từ băng dính tới tâm vòng | 3 |
| 2 | Độ trôi theo thời gian | Căn chỉnh lại, đi lại bình thường, bấm **Đo độ trôi** và quét marker A ở phút 1, 5 và 10. Không bấm **Quét lại marker A** giữa chừng, vì sẽ đặt lại gốc sân | 3 |
| 3 | Cảnh báo biên | Đi chậm ra từng cạnh. Cảnh báo phải hiện khi còn cách biên khoảng 0,5 m, và mạnh hơn khi ra ngoài | 1 lượt mỗi cạnh |

Mục tiêu của bài 2 là lệch không quá 10 cm sau 10 phút.

| Bài | Lượt | Phút | Độ lệch (cm) | Hướng lệch (°) | Ghi chú |
|---|---|---|---|---|---|
| | | | | | |

### 13.3 Lấy file số đo

Mỗi lần đo độ trôi thành một dòng, kèm quãng đường đã đi. Chỉ bản phát triển mới có nút và file này.

```
adb pull /sdcard/Android/data/com.arlasertag.prototype/files/arlt-drift.csv
```

Đường dẫn trên cũng **chưa được thử trên điện thoại thật**; cách tìm đường dẫn đúng giống mục 12.5.

---

## 14. Thử bắn (M4, phần B)

Chuẩn bị sân như mục 13.1, bấm **Xác nhận sân** rồi **Bắt đầu tập bắn**. Dọn sạch đồ vật trong sân trước khi chơi.

| Bài thử | Cách làm | Cần ghi lại |
|---|---|---|
| Ngắm | Đứng cách bia 1, 2 và 4 m, ngắm mép bia rồi bắn từng phát bằng Súng Bắn Tỉa | Điểm nổ có trùng tâm ngắm không, lệch bao nhiêu |
| Sáu súng | Bắn mỗi súng hết một băng đạn | Súng nào quá mạnh, quá yếu hoặc khó dùng |
| Vừa đi vừa bắn | Giữ nút bắn bằng Song Súng và đi ngang | FPS trên thanh trạng thái, tia có bị trễ so với tay không |
| Đạn bay | Bắn Đại Bác từ 3 m, vừa bắn vừa đi ngang | Đạn có bay thẳng tới bia không |
| Mất theo dõi | Che camera 3 giây khi đang giữ nút bắn | Có khóa bắn và báo lý do không, có tự bắn khi phục hồi không |
| Nút bấm | Cầm máy hai tay, bắn và đổi súng 1 phút | Nút có vừa tầm ngón cái không, có bấm nhầm không |

---

## 15. Thử súng, hiệu ứng và âm thanh (M5, phần B)

Chuẩn bị như mục 14, bật âm lượng điện thoại khoảng một nửa. Với mỗi khẩu trong sáu khẩu, giữ nút **BẮN** khoảng 5 giây rồi ghi lại:

| Mục | Đạt khi |
|---|---|
| FPS khi giữ bắn | Từ 30 trở lên (đọc ở thanh trạng thái) |
| Tiếng súng | Nghe cùng lúc với chớp sáng, không rè, không bị ngắt giữa chừng |
| Cỡ và vị trí súng | Không che tâm ngắm, không vướng nút bấm |
| Tia và đạn | Xuất phát từ đầu nòng |
| Hiệu ứng | Thấy rõ khi ngắm vào tường trắng và khi ngắm vào góc tối |
| Nạp đạn, đổi súng | Chuyển động không giật cục |

Nghe cả bằng loa ngoài và tai nghe. Tiếng nào không hợp thì ghi tên súng và cảm nhận (quá to, chói, yếu…).

Chỉnh vị trí cầm, độ giật, âm lượng từng súng: các file `*_Presentation.asset` trong `Assets/_Project/ScriptableObjects/Weapons/`. Chỉnh phần dùng chung: `WeaponSettings.asset` và `WeaponSounds.asset`.

---

## 16. Thử giao diện, nhạc và rung (M6, phần B)

Mở ứng dụng, chơi trọn một ván Luyện tập 1 phút, rồi ghi lại:

| Mục | Đạt khi |
|---|---|
| Dễ chạm | Cầm máy hai tay, ngón cái bấm được mọi nút khi chơi mà không phải đổi tay |
| Dễ đọc | Đọc được thời gian, điểm và số đạn ở nơi sáng |
| Che khuất | Tai thỏ hoặc góc bo không che nút và chữ nào |
| Nhạc | Không át tiếng súng; đoạn lặp không bị ngắt; kéo âm lượng về 0 thì im hẳn |
| Rung | Cảm nhận được khi hạ mục tiêu và khi hết giờ; tắt trong Cài đặt thì không rung |
| Nút Back và thao tác vuốt Back | Lùi đúng một màn hình, kể cả lần đầu sau khi mở ứng dụng |
| Lưu dữ liệu | Tắt hẳn ứng dụng rồi mở lại, tên và điểm cao vẫn còn |

Chỉnh thời gian ván, điểm và nhân điểm: `Assets/_Project/ScriptableObjects/MatchSettings.asset`.

---

## 17. Thử mục tiêu và boss (M7, phần B)

Chuẩn bị như mục 14, dọn sạch đồ vật và chừa ít nhất 1 m trống quanh sân. Chơi ba ván Luyện tập 1 phút, rồi ghi lại:

| Mục | Cần ghi lại |
|---|---|
| An toàn | Khi cầu năng lượng bay tới, người chơi đứng yên bắn hay giật lùi, có bước ra khỏi sân không |
| Độ khó của boss | Hạ được boss mấy lần trong ba ván, lúc hạ còn bao nhiêu giây |
| Năm loại mục tiêu | Loại nào quá dễ, quá khó hoặc khó nhìn |
| Hình chiếu và khiên | Nhìn rõ khi nền là tường sáng và khi nền tối không |
| Mũi tên | Có chỉ đúng hướng boss và cầu năng lượng ngoài khung hình không |
| Chớp đỏ | Có gây khó chịu mắt không |
| FPS khi có boss | Từ 30 trở lên (đọc ở thanh trạng thái) |
| Điểm cao | Tắt hẳn ứng dụng rồi mở lại, điểm cao vẫn đúng |

Chỉnh boss: `ScriptableObjects/Targets/BossSettings.asset`. Chỉnh từng loại mục tiêu: các file khác trong cùng thư mục. Chỉnh vị trí và chuyển động: `PracticeTargetLayout.asset`. Chỉnh lúc boss tới: `MatchSettings.asset`. Tất cả nằm trong `Assets/_Project/`.

---

## 18. Build bản phát hành

### 18.1 Tạo khóa ký (một lần duy nhất)

```
"C:\Program Files\Unity\Hub\Editor\6000.4.7f1\Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK\bin\keytool.exe" -genkeypair -v -keystore "D:\KhoaKy\arlasertag.keystore" -alias arlasertag -keyalg RSA -keysize 2048 -validity 10000
```

Tạo thư mục chứa khóa trước, và đặt nó ngoài project. `keytool` sẽ hỏi mật khẩu. Sao lưu file khóa và mật khẩu ở hai nơi. Không đưa file khóa lên Git.

### 18.2 Đặt số phiên bản

Mỗi lần tải lên Google Play, tăng `k_BundleCode` thêm 1 trong `Assets/_Project/Scripts/Editor/ProjectConfigurator.cs`, đổi `k_Version` nếu cần, rồi chạy menu **AR Laser Tag → Cấu hình project**.

Trước lần tải lên đầu tiên phải chốt `k_ApplicationId` ở cùng file. Sau đó không đổi được nữa.

### 18.3 Build

Mở một cửa sổ PowerShell và đặt bốn biến. Chúng mất khi đóng cửa sổ:

```powershell
$env:ARLT_KEYSTORE      = "D:\KhoaKy\arlasertag.keystore"
$env:ARLT_KEYSTORE_PASS = Read-Host "Mật khẩu file khóa"
$env:ARLT_KEY_ALIAS     = "arlasertag"
$env:ARLT_KEY_PASS      = $env:ARLT_KEYSTORE_PASS
```

Trong cùng cửa sổ đó, chạy lệnh ở mục 6.2 với tên hàm khác:

| Hàm (`-executeMethod`) | File tạo ra trong `Builds\Android\` | Dùng để |
|---|---|---|
| `ARLaserTag.Editor.AndroidBuilder.BuildReleaseBundle` | `ARLaserTag-release.aab` | Tải lên Google Play |
| `ARLaserTag.Editor.AndroidBuilder.BuildReleaseApk` | `ARLaserTag-release.apk` | Cài thử lên máy |

Lệnh ở mục 6.2 viết cho Command Prompt; trong PowerShell, thêm `&` trước đường dẫn Unity và thay `^` cuối dòng bằng dấu huyền.

Trong Unity có hai menu tương ứng, **Build APK phát hành** và **Build AAB cho Google Play**. Unity chỉ thấy các biến nếu được mở từ chính cửa sổ đó.

Không đặt biến nào thì file được ký bằng khóa debug: cài thử được, nhưng Google Play từ chối. Đặt thiếu biến thì build dừng và báo tên biến còn thiếu.

### 18.4 Kiểm tra trước khi tải lên

`<BT>` là `C:\Program Files\Unity\Hub\Editor\6000.4.7f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\build-tools\36.0.0`.

| Kiểm tra | Lệnh | Đạt khi |
|---|---|---|
| Quyền | `"<BT>\aapt2.exe" dump permissions Builds\Android\ARLaserTag-release.apk` | Chỉ có `CAMERA`, `VIBRATE`, `INTERNET`, `ACCESS_NETWORK_STATE`, `CHANGE_WIFI_MULTICAST_STATE` và một quyền nội bộ tên `DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION` |
| Trang nhớ 16 KB | Mục 10, với file `ARLaserTag-release.apk` | Cả hai lệnh đều đạt |
| Chữ ký của AAB | `jarsigner.exe -verify -verbose -certs Builds\Android\ARLaserTag-release.aab` (cùng thư mục với `keytool`) | `jar verified`, và tên trong chứng chỉ là của bạn |
| Chạy thử | Cài `ARLaserTag-release.apk`, chơi một ván | Không lỗi. Bản này không ghi file số đo |

Nội dung điền vào Play Console: `STORE_LISTING.md`.

---

## 19. Thử chơi nhiều người (M8 và M9, phần B)

Phiếu làm từng bước để in ra hoặc mở trên máy tính: [PHIEU_THU_2_MAY.md](PHIEU_THU_2_MAY.md). Cắm cả hai điện thoại vào máy tính rồi chạy `bash Tools/record_two_phones.sh` thì ảnh, log, FPS và pin của hai máy được ghi lại cùng lúc.

Cần ít nhất hai điện thoại hỗ trợ ARCore, cài cùng một bản APK, và một marker A đã in. Dọn sân như mục 14; hai người chơi luôn giữ khoảng cách ít nhất 1 m.

1. Nối hai máy vào cùng một Wi-Fi. Nếu Wi-Fi chặn các máy nối với nhau (thường gặp ở trường học, quán cà phê), bật điểm phát sóng trên một máy rồi cho máy kia nối vào.
2. Máy 1: **Đấu với bạn bè** → **TẠO PHÒNG** → chọn chế độ → **MỞ PHÒNG**. Giữ game mở suốt trận.
3. Máy 2: **Đấu với bạn bè**. Phòng tự hiện trong danh sách, chạm để vào; nếu không thấy thì gõ mã phòng.
4. Cả hai quét cùng một marker A, bấm **SẴN SÀNG**, rồi chủ phòng bấm **BẮT ĐẦU**.

| Mục | Cần ghi lại |
|---|---|
| Tìm phòng | Phòng có tự hiện không, sau bao nhiêu giây; gõ mã phòng có vào được không |
| Lệch vị trí | Đứng cách nhau 2 m rồi 4 m: hình đối thủ trên màn hình lệch người thật bao nhiêu cm |
| Bắn trúng | Ngắm giữa ngực, bắn 20 phát ở mỗi khoảng cách, đếm số phát trúng |
| Độ trễ | Số ms hiện trong trận trên máy 2 (máy chủ phòng không hiện), qua Wi-Fi nhà và qua điểm phát sóng |
| Rớt mạng | Tắt Wi-Fi máy 2 khoảng 10 giây giữa trận rồi bật lại: có tự vào lại và giữ nguyên điểm không |
| Kết quả | Bảng kết quả hai máy có giống nhau không |
| Đấu Theo Đội | Tạo phòng chế độ Đấu Theo Đội: có nhận ra ngay ai là đồng đội không; bắn đồng đội có mất máu không (đúng là không); đội thắng có đúng không |
| Sinh Tồn Đồng Đội | Hai máy có thấy robot ở cùng một chỗ trong phòng không; cầu năng lượng có kịp bắn vỡ mà không phải chạy không; đợt nào bắt đầu thấy quá khó hoặc quá dễ |
| Trận 10 phút | FPS, nhiệt độ và phần trăm pin trước và sau |
| An toàn | Có lúc nào hai người suýt va vào nhau không |

Nếu hình đối thủ lệch nhiều, cho cả hai máy quét lại marker rồi đo lại trước khi chỉnh `BodyRadiusMeters` trong `Assets/_Project/ScriptableObjects/MultiplayerSettings.asset`.

---

*Cập nhật lần cuối: M11 (26/12/2026). Bổ sung sau mỗi milestone khi có thông tin mới.*
