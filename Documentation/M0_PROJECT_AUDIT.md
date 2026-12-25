# M0: Báo cáo kiểm tra dự án AR Laser Tag

- **Ngày kiểm tra:** 25/12/2026
- **Phạm vi:** chỉ đọc. Không cài package, không tải asset, không tạo hoặc sửa scene, không viết gameplay code, không chạy build. File duy nhất được tạo trong M0 là báo cáo này.
- **Trạng thái:** chờ phê duyệt trước khi sang M1.

## Tóm tắt

Project là template URP trống, biên dịch sạch (Console 0 lỗi, 0 cảnh báo). Máy tính có đủ công cụ để làm game AR Android. Chưa có phần AR nào được cài, và **chưa có gì được chứng minh trên điện thoại**.

Bốn việc cần biết trước khi duyệt:

1. **Unity 6.4 đã hết hỗ trợ.** Bản vá cuối là 6000.4.12f1 ngày 17/06/2026. Photon Fusion 2 cũng không liệt kê 6.4 là phiên bản được hỗ trợ. Project còn trống nên đổi phiên bản lúc này gần như không mất gì; để đến sau M7 sẽ tốn kém hơn nhiều. Đề xuất: chuyển sang **Unity 6.3 LTS**. Xem mục 3.1.
2. **Bản AR mà Editor 6000.4 ghim sẵn (6.4.2) có lỗi build Android đã biết.** Nếu ở lại 6.4 thì phải dùng 6.4.3.
3. **Chưa có điện thoại Android nào được kết nối.** Không có máy thật thì không nghiệm thu được M1.
4. **Google Play yêu cầu 12 người thử liên tục 14 ngày** với tài khoản cá nhân mới. Cần tìm người từ sớm.

### Cách đọc báo cáo

- **Đo trên máy:** tôi đã trực tiếp chạy lệnh hoặc đọc file.
- **Theo tài liệu:** có đường dẫn nguồn kèm theo, chưa thử trong project này.
- **Đề xuất:** phán đoán kỹ thuật của tôi, cần bạn duyệt hoặc cần đo lại.
- **Chưa rõ:** không tìm được bằng chứng.

---

## 1. Hiện trạng project

Toàn bộ mục này là kết quả đo trên máy.

### 1.1 Nội dung

| Hạng mục | Kết quả |
|---|---|
| Unity | 6000.4.7f1 |
| Loại project | Template "URP Blank" của Unity, chưa có nội dung riêng |
| Scene | 1: `Assets/Scenes/SampleScene.unity` (Main Camera, Directional Light, Global Volume) |
| Script | 2 script có sẵn của template: `Readme.cs`, `ReadmeEditor.cs` |
| Prefab, test, build profile | Không có |
| Dung lượng `Assets` | 14 file (không tính `.meta`), khoảng 224 KB |
| Console | 0 lỗi, 0 cảnh báo |
| Git | Chưa phải repository, chưa có `.gitignore` |
| `CLAUDE.md`, `Documentation/` | Chưa có trước báo cáo này |
| Input | Input System, có sẵn map Player và UI; có scheme Touch và XR |

### 1.2 Cấu hình Android hiện tại

| Thiết lập | Hiện tại | Nhận xét |
|---|---|---|
| Nền tảng đang chọn | Windows 64-bit | Phải chuyển sang Android ở M1 |
| Tên công ty | DefaultCompany | Phải đổi |
| Application ID | `com.UnityTechnologies.com.unity.template.urpblank` | Phải đổi trước khi phát hành |
| API tối thiểu | 25 | **Phải nâng lên 29 (Android 10).** Plugin ARCore 6.3.5 chặn build nếu dùng AR Required với Vulkan đứng đầu mà API tối thiểu dưới 29 |
| API mục tiêu | Tự động | Nên đặt rõ là 36 |
| Kiến trúc, backend | ARM64, IL2CPP | Đúng |
| Đồ họa | Vulkan, sau đó OpenGLES3 | Đúng, giữ nguyên |
| Application entry | GameActivity | Chưa có tài liệu nói về việc chạy cùng ARCore, phải thử |
| Xoay màn hình | Cả 4 hướng | Nên khóa một hướng |
| Optimized Frame Pacing | Tắt | Đề xuất bật rồi đo |
| Keystore | Chưa có | Cần trước M13 |

### 1.3 Cấu hình URP cho Android (`Mobile_RPAsset`)

| Thiết lập | Hiện tại | Đề xuất |
|---|---|---|
| HDR | Bật | Tắt, trừ khi cần cho bloom và đo thấy đủ nhanh |
| MSAA | Tắt | Thử 2x |
| Render scale | 0,8 | Giữ làm mức đầu, sau đó đo |
| Bóng đổ | 1024, khoảng cách 50 m, 1 cascade | Giảm xuống khoảng 10 m, hoặc dùng bóng giả |
| Depth/Opaque texture | Tắt | Giữ tắt |
| SRP Batcher | Bật | Giữ bật |
| Renderer Feature | **Không có** | Cần thêm tính năng vẽ hình camera AR (mục 3.3) |

### 1.4 Thay đổi đã xảy ra trước M0

Trước khi có yêu cầu M0, tôi đã sửa `Packages/manifest.json` theo đề nghị của bạn để hết lỗi biên dịch `CS0117: 'BuildTarget' does not contain a definition for 'ReservedCFE'`:

- `com.unity.inputsystem`: 1.12.0 → 1.19.0
- `com.unity.timeline`: 1.8.6 → 1.8.12

`com.unity.ai.navigation` cũng đã là 2.0.17 dù tôi không sửa; có thể bạn đã cập nhật qua Package Manager trong cùng lúc đó.

---

## 2. Kiểm tra môi trường

Đo trên máy.

| Công cụ | Kết quả | Trạng thái |
|---|---|---|
| Windows 11, Ryzen 9 8945HX, RTX 5060 Laptop, 32 GB RAM | Đủ mạnh cho Unity và Blender | Sẵn sàng |
| Ổ C: | Còn khoảng 174 GB | Sẵn sàng |
| Unity 6000.4.7f1 | Có module Android, WebGL, Windows | Sẵn sàng |
| Kết nối điều khiển Unity (Unity Pipeline 1.2.0) | Editor báo `ready` | Hoạt động |
| Android SDK đi kèm Unity | Platform 34, 35, 36; build-tools 36.0.0 | Có đủ |
| NDK, JDK, Gradle | r27c, OpenJDK 17.0.9, Gradle 9.1.0 (AGP 9.0.0) | Có đủ |
| adb | 36.0.0, chạy được | Hoạt động |
| **Điện thoại Android** | **Không có thiết bị nào** | **Thiếu** |
| Git, Git LFS, GitHub CLI | 2.53.0, 3.7.1, 2.92.0 | Sẵn sàng |
| Blender | 5.1.2, chạy được ở chế độ nền | Sẵn sàng |
| Kết nối điều khiển Blender (MCP) | Đã kết nối, đang mở scene mặc định chưa lưu | Hoạt động |
| Thư viện asset trong Blender MCP | Poly Haven, Sketchfab, Poly Pizza đều đang tắt | Chưa cần |

**Lưu ý về đường dẫn:** thư mục project có dấu cách ("New folder"). Một số công cụ Android có thể gặp lỗi với đường dẫn này. Đề xuất đặt project ở đường dẫn ngắn, không dấu cách, ví dụ `C:\Workspace\ARLaserTag`.

---

## 3. Tương thích package

### 3.1 Quyết định quan trọng nhất: phiên bản Unity

| | **A. Unity 6.3 LTS** (6000.3.31f1) | B. Ở lại 6.4 (6000.4.7f1) | C. Unity 6.7 LTS (6000.7.1f1) |
|---|---|---|---|
| Tình trạng | LTS, hỗ trợ đến 12/2027 | **Hết hỗ trợ từ 06/2026** | LTS, ra mắt 09/12/2026 |
| AR Foundation và ARCore phù hợp | 6.3.5 | 6.4.3 (tránh 6.4.2) | 6.7.1 |
| Photon Fusion 2 | **Có trong danh sách hỗ trợ** | Không có | Không có |
| Công sức chuyển | Cài Editor, tạo project mới từ template | Không | Cài Editor, nâng cấp project |
| Rủi ro chính | Phải tải thêm Editor | Lỗi Editor không còn được vá | Mới hai tuần tuổi |

**Đề xuất: phương án A.** Đây là phiên bản duy nhất trong ba bản vừa còn hỗ trợ, vừa được Photon Fusion 2 liệt kê. Project chưa có nội dung riêng nên không phải chuyển gì: tạo project mới bằng 6.3 LTS và giữ nguyên thư mục hiện tại để dự phòng.

Điểm yếu của phương án A là package Cloud Code (cần ở M10): Unity 6.3 chỉ dùng được dòng 2.10, và tài liệu Unity 6.3 xếp bản 2.10.4 vào nhóm pre-release ([nguồn](https://docs.unity.com/en-us/engine/6000.3/manual/packages-list/packages-all/pack-preview/com-unity-services-cloudcode)). Dòng 3.x yêu cầu Unity 6.7. Điều này không chặn M1 đến M9; tôi sẽ xem lại lựa chọn trước M10.

Nếu bạn muốn giữ đúng 6000.4.7f1 như yêu cầu ban đầu thì M1 đến M7 vẫn làm được với AR 6.4.3. Rủi ro dồn vào M8, khi phải thử Fusion trên một phiên bản không được liệt kê.

Tôi không đổi phiên bản Unity nếu bạn chưa duyệt.

Nguồn: [Unity 6 support](https://unity.com/releases/unity-6/support), [API danh sách phát hành của Unity](https://services.api.unity.com/unity/editor/release/v1/releases?version=6000.4), [Fusion SDK](https://doc.photonengine.com/fusion/v2/getting-started/sdk-download), [ARCore cho 6000.3](https://docs.unity.com/en-us/engine/6000.3/manual/packages-list/packages-all/pack-safe/com-unity-xr-arcore), [ARCore cho 6000.7](https://docs.unity.com/en-us/engine/6000.7/manual/packages-list/packages-all/pack-safe/com-unity-xr-arcore). Ngày hết hỗ trợ của 6.4 suy ra từ chính sách "bản Update được hỗ trợ đến khi bản kế tiếp phát hành"; Unity không công bố ngày riêng cho 6.4.

### 3.2 Package đề xuất theo milestone

Cột A lấy từ tài liệu package của Unity 6.3 và registry. Cột B là bản mà Editor 6000.4 ghim, đọc trực tiếp trên máy, riêng AR nâng lên 6.4.3. Chưa bản nào được cài thử, trừ các package đã có trong project. Trước khi cài, tôi sẽ đọc lại danh sách từ Editor được chọn.

| Package | A: Unity 6.3 | B: Unity 6.4 | Mốc | Mục đích |
|---|---|---|---|---|
| `com.unity.xr.arfoundation` | 6.3.5 | 6.4.3 | M1 | Lớp AR chung |
| `com.unity.xr.arcore` | 6.3.5 | 6.4.3 | M1 | Chạy AR trên Android |
| `com.unity.xr.management` | 4.6.1 | 4.5.2 | M1 | Tự cài theo AR Foundation |
| `com.unity.mobile.android-logcat` | 1.5.0 | 1.4.7 | M1 | Đọc log từ điện thoại |
| `com.unity.localization` | 1.5.14 | 1.5.8 | M6 | Tiếng Việt và ngôn ngữ khác |
| Photon Fusion 2 | 2.1.4 | 2.1.4, không được liệt kê | M8 | Multiplayer (tải từ Photon, không có trên registry Unity) |
| `com.unity.services.core` | 1.19.1 | 1.16.0 | M10 | Nền tảng UGS, tự cài theo Authentication |
| `com.unity.services.authentication` | 3.9.1 | 3.6.1 | M10 | Đăng nhập |
| `com.unity.services.cloudsave` | 3.4.2 | 3.4.0 | M10 | Lưu tiến trình |
| `com.unity.services.leaderboards` | 2.4.1 | 2.3.4 | M10 | Bảng xếp hạng |
| `com.unity.services.cloudcode` | 2.10.4 (pre-release) | 2.10.2 | M10 | Xác thực kết quả trên server |
| `com.unity.services.analytics` | 6.3.0 | 6.3.0 | M10 | Thống kê |
| `com.unity.adaptiveperformance` và `.google.android` | Đi kèm Editor | 6.0.0 | M12 | Tự giảm đồ họa khi máy nóng |
| `com.unity.memoryprofiler` | 1.2.2 | 1.1.12 | M12 | Kiểm tra bộ nhớ |

Với phương án A, Input System và Timeline đang có bản 1.20.2 và 1.8.13. Với phương án C, AR dùng 6.7.1 và Cloud Code dùng 3.2.0.

**Không nên cài**

- `com.unity.services.cloud-diagnostics`: đã ngừng phát triển. Từ Unity 6.2, chức năng này nằm trong Unity Dashboard ([nguồn](https://docs.unity.com/ugs/en-us/manual/cloud-diagnostics/manual)).
- Netcode for GameObjects: trùng vai trò với Fusion.
- XR Interaction Toolkit: chủ yếu phục vụ kính và tay cầm, chưa thấy cần.

**Có thể gỡ sau, khi được duyệt:** `com.unity.visualscripting` (không dùng) và `com.unity.collab-proxy` (nếu dùng Git).

### 3.3 Điểm kỹ thuật AR cần tuân theo

- ARCore 6.4.2 build Android thất bại với Gradle 9.1.0 và AGP 9.0.0. Lỗi này đã được sửa ở cả 6.4.3 và 6.3.5 ([changelog 6.4](https://docs.unity3d.com/Packages/com.unity.xr.arcore@6.4/changelog/CHANGELOG.html), [changelog 6.3](https://docs.unity3d.com/Packages/com.unity.xr.arcore@6.3/changelog/CHANGELOG.html)).
- Phải thêm `ARBackgroundRendererFeature` vào `Mobile_Renderer` ([nguồn](https://docs.unity3d.com/Packages/com.unity.xr.arfoundation@6.3/manual/project-setup/universal-render-pipeline.html)). Project để Vulkan đứng đầu nên cần thêm cả `ARCommandBufferSupportRendererFeature` ([nguồn](https://docs.unity3d.com/Packages/com.unity.xr.arcore@6.4/manual/project-configuration-arcore.html)).
- Khi thử bằng XR Simulation trong Editor, phải đặt Depth Priming Mode của renderer là Disabled.
- Trang hướng dẫn của Google vẫn ghi ARCore chưa hỗ trợ Vulkan ([nguồn](https://developers.google.com/ar/develop/unity-arf)), trong khi plugin của Unity hỗ trợ từ 6.1. Trang của Google nói về quy trình dùng ARCore Extensions, nên có thể không áp dụng cho plugin của Unity. Tôi vẫn giữ OpenGLES3 làm dự phòng và thử cả hai trên máy thật.
- Các tính năng ARCore mà game cần đều có: theo dõi vị trí, mặt phẳng, raycast, anchor, nhận diện ảnh, ước lượng ánh sáng, che khuất. ARCore còn hỗ trợ khuôn mặt, point cloud và environment probe, nhưng game không dùng. **Không** hỗ trợ theo dõi cơ thể người, meshing và theo dõi vật thể ([nguồn](https://docs.unity3d.com/Packages/com.unity.xr.arcore@6.4/manual/index.html)).

Hệ quả cho game: ứng dụng không thể nhìn camera để biết người chơi khác đứng ở đâu. Vị trí đối thủ phải lấy từ vị trí điện thoại của họ gửi qua mạng, và vùng trúng đạn là một khối bao quanh điện thoại đó.

---

## 4. Dependency còn thiếu

| Thiếu | Cần cho | Ai làm | Có chặn không |
|---|---|---|---|
| Điện thoại Android hỗ trợ ARCore, bật USB debugging | M1 trở đi | Bạn | **Chặn nghiệm thu M1** |
| Điện thoại thứ hai | M8, M9 và đo sai số căn chỉnh chung | Bạn | Chặn M9 |
| AR Foundation, ARCore XR Plugin | M1 | Tôi, sau khi duyệt | Chặn M1 |
| Unity 6000.3.31f1 kèm module Android | M1, nếu chọn phương án A | Tôi hoặc bạn, qua Unity Hub | Chặn M1 nếu chọn A |
| Application ID, tên công ty | M1 | Bạn quyết định | Không, có thể dùng tên tạm |
| Git repository, `.gitignore`, Git LFS | M1 | Tôi, sau khi duyệt | Không, nhưng rất nên có |
| Máy in để in marker A4 | M2 | Bạn | Chặn việc căn chỉnh |
| Công cụ `arcoreimg` của Google | M2, chấm điểm marker | Tôi, sau khi duyệt | Không |
| Tài khoản Photon | M8 | Bạn | Chặn M8 |
| Liên kết Unity Dashboard (UGS đang tắt) | M10 | Bạn | Chặn M10 |
| Tài khoản Google Play Console (25 USD, trả một lần) | M13 | Bạn | Chặn M14 |
| Trang chính sách quyền riêng tư công khai | M13 | Tôi soạn, bạn đăng | Chặn M14 |

Các máy có trong danh sách hỗ trợ của Google và phù hợp để thử: Galaxy A15 5G, Galaxy A35 5G, moto g 5G, Redmi Note 14, Nothing Phone (3a), OnePlus Nord CE4 ([danh sách đầy đủ](https://developers.google.com/ar/devices)). Hãy kiểm tra đúng model của bạn trong danh sách này.

---

## 5. Kiến trúc đề xuất

### 5.1 Nguyên tắc

1. **Luật chơi tách khỏi AR, mạng và giao diện.** Sát thương, đạn, điểm, thời gian là C# thuần, kiểm thử được mà không cần điện thoại.
2. **Mọi tọa độ gameplay nằm trong hệ tọa độ sân đấu**, không dùng trực tiếp tọa độ AR của từng máy. Nhờ vậy thêm multiplayer không phải viết lại gameplay.
3. **Thông số nằm trong ScriptableObject**, không viết cứng trong script.
4. **Một điểm khởi tạo duy nhất** tạo các dịch vụ và truyền vào nơi cần dùng qua interface. Tôi đề xuất tự viết phần này thay vì cài thư viện DI, để bớt một dependency.

### 5.2 Các module và chiều phụ thuộc

Mỗi module là một assembly riêng (`.asmdef`). Module chỉ được tham chiếu những module trong cột bên phải, nên phụ thuộc vòng sẽ báo lỗi biên dịch.

| Module | Trách nhiệm | Được tham chiếu |
|---|---|---|
| `Core` | Interface, sự kiện, trạng thái ứng dụng, kiểu dữ liệu chung | Không |
| `Utilities` | Object pool, bộ đếm giờ, toán học | `Core` |
| `Combat` | Máu, sát thương, kết quả trúng đạn | `Core`, `Utilities` |
| `Weapons` | Bắn, đạn, nạp đạn, đổi súng | `Core`, `Utilities`, `Combat` |
| `Player` | Trạng thái người chơi, input | `Core`, `Combat`, `Weapons` |
| `Gameplay` | Mục tiêu, đợt xuất hiện, luật từng chế độ, tính điểm | `Core`, `Utilities`, `Combat`, `Weapons`, `Player` |
| `AR` | Phiên AR, mặt phẳng, raycast, căn chỉnh sân | `Core`, `Utilities` |
| `Audio` | Âm thanh | `Core`, `Utilities` |
| `UI` | 16 màn hình, chỉ hiển thị và gửi lệnh | `Core` |
| `Backend` | Đăng nhập, lưu trữ, xếp hạng | `Core` |
| `Analytics` | Gửi sự kiện thống kê | `Core` |
| `Multiplayer` | Phòng, đồng bộ, xác thực trúng đạn | `Core`, `Combat`, `Weapons`, `Player`, `Gameplay` |
| `Bootstrap` | Điểm khởi tạo, ghép các module | Tất cả |

`Bootstrap` là thư mục duy nhất tôi thêm so với cấu trúc bạn đưa ra. Lý do: nơi ghép các module phải tham chiếu tất cả, nếu đặt trong `Core` sẽ tạo phụ thuộc vòng.

### 5.3 Cấu trúc thư mục

```text
AR_LASER_TAG/
├── Assets/_Project/
│   ├── Art/  Audio/  Materials/  Models/  VFX/  Animations/
│   ├── Prefabs/  Scenes/  Settings/
│   ├── ScriptableObjects/   (Weapons, Targets, GameModes, Calibration)
│   ├── Scripts/
│   │   ├── Core/  Utilities/  AR/  Gameplay/  Player/  Weapons/  Combat/
│   │   ├── UI/  Audio/  Backend/  Analytics/  Multiplayer/
│   │   └── Bootstrap/
│   └── Tests/               (EditMode, PlayMode)
├── ArtSource/Blender/       (file .blend gốc, nằm ngoài Assets)
├── Documentation/
└── CLAUDE.md
```

### 5.4 Module AR

| Lớp | Nhiệm vụ |
|---|---|
| `ARSessionManager` | Kiểm tra máy có ARCore không, xin quyền camera, bật và dừng phiên |
| `ARCameraController` | Cung cấp vị trí và hướng ngắm |
| `ARPlaneDetection` | Bật, tắt và lọc mặt phẳng |
| `ARRaycastService` | Tìm điểm chạm trên bề mặt thật |
| `ARPlacementManager` | Đặt sân, mục tiêu và anchor |
| `ArenaCalibration` | Đọc marker, tính gốc sân, ước lượng sai số |
| `ArenaCoordinateSystem` | Đổi qua lại giữa tọa độ AR và tọa độ sân |
| `ARTrackingMonitor` | Báo mất theo dõi, yêu cầu tạm dừng hoặc căn chỉnh lại |
| `ARBoundaryManager` | Cảnh báo khi người chơi ra gần biên |

### 5.5 Căn chỉnh hệ tọa độ chung

Hai điện thoại **không** tự có chung tọa độ. Phương án đề xuất là một marker in giấy đặt cố định, làm gốc sân:

1. Mỗi máy quét cùng một marker và lấy nhiều mẫu vị trí trong lúc giữ yên.
2. Loại mẫu lệch, lấy trung bình.
3. Chỉ lấy vị trí và góc xoay ngang từ marker. Phương thẳng đứng lấy từ cảm biến trọng lực của máy, để marker nghiêng nhẹ không làm nghiêng cả sân.
4. Quét marker thứ hai ở khoảng cách đã đo bằng thước, so với kết quả tính được để ra sai số thật.
5. Sai số vượt ngưỡng thì không cho vào trận và yêu cầu căn chỉnh lại.

Góc xoay là nguồn sai số nguy hiểm nhất vì nó tăng theo khoảng cách. Lệch 1° gây sai khoảng 8,7 cm ở cự ly 5 m và 17,5 cm ở 10 m. Ngưỡng ban đầu tôi đề xuất là 10 cm ở cự ly 5 m; con số này sẽ chỉnh theo kết quả đo ở M2.

Yêu cầu của marker theo tài liệu: ảnh tối thiểu 300×300 px, điểm `arcoreimg` từ 75, phẳng, chiếm ít nhất 25% khung hình khi nhận diện ([nguồn](https://developers.google.com/ar/develop/java/augmented-images)).

Cloud Anchors của Google là phương án sau, vì cần Internet, thêm package riêng, và Google không công bố con số độ chính xác nào ([nguồn](https://developers.google.com/ar/develop/unity-arf/cloud-anchors/developer-guide)).

### 5.6 Vũ khí

Số liệu khởi điểm để cân bằng, sẽ chỉnh sau khi chơi thử. Mục tiêu tiêu chuẩn có 100 máu.

| Súng | Cách bắn | Sát thương | Phát/giây | Tầm (m) | Băng đạn | Nạp (giây) | DPS khi bắn | DPS tính cả nạp |
|---|---|---:|---:|---:|---:|---:|---:|---:|
| Súng Lục Laser | Raycast | 18 | 4 | 15 | 12 | 1,2 | 72 | 51 |
| Súng Trường Laser | Raycast | 11 | 9 | 20 | 30 | 2,0 | 99 | 62 |
| Súng Plasma | Đạn bay, nổ 0,5 m | 30 | 2,5 | 15 | 10 | 2,0 | 75 | 50 |
| Đại Bác Năng Lượng | Đạn bay, nổ 1,5 m | 90 | 0,6 | 15 | 4 | 3,0 | 54 | 37 |
| Súng Bắn Tỉa Laser | Raycast | 75 | 0,8 | 40 | 5 | 2,5 | 60 | 43 |
| Song Súng Laser | Raycast | 9 | 12 | 10 | 40 | 2,4 | 108 | 63 |

*DPS tính cả nạp = tổng sát thương một băng ÷ (thời gian bắn hết băng + thời gian nạp).*

| Súng | Điểm mạnh | Điểm yếu |
|---|---|---|
| Súng Lục Laser | Nạp nhanh, dễ dùng | Không nổi trội ở cự ly nào |
| Súng Trường Laser | Ổn định, tầm khá | Nạp chậm hơn súng lục |
| Súng Plasma | Sát thương lan nhẹ | Phải ngắm đón đầu |
| Đại Bác Năng Lượng | Diệt nhóm, mạnh với boss | Chậm, băng nhỏ, DPS thấp nhất |
| Súng Bắn Tỉa Laser | Tầm xa nhất, hai phát hạ mục tiêu chuẩn | Bắn trượt bị phạt nặng |
| Song Súng Laser | DPS cao nhất ở cự ly gần | Tầm ngắn nhất, nhanh hết đạn |

Tia bắn xuất phát từ tâm camera để trúng đúng chỗ người chơi ngắm; tia sáng hiển thị xuất phát từ nòng súng.

Nâng cấp nên mở lối chơi mới (nạp nhanh hơn, tầm xa hơn, đổi màu) và giới hạn mức tăng sát thương khoảng 10%, để người chơi mới vẫn đấu được với người chơi lâu.

### 5.7 Multiplayer (thiết kế ở M8, chưa làm trước đó)

| Chế độ Fusion 2 | Ai quyết định kết quả | Lag compensation | Phù hợp |
|---|---|---|---|
| Shared Authority | Từng máy tự quyết định vật thể của mình | Không có | Không hợp game bắn súng đối kháng |
| **Client Host** | Máy của người tạo phòng | Có | **Đề xuất cho bản đầu** |
| Dedicated Server | Server riêng do bạn thuê | Có | Nâng cấp sau, chống gian lận tốt nhất |

Client Host không cần thuê server, nhưng Photon nêu rõ người làm host có thể gian lận ([nguồn](https://doc.photonengine.com/fusion/current/manual/network-topologies)). `HitValidationService` chạy ở bên có quyền quyết định, nên trong Client Host nó chặn được người chơi thường gian lận nhưng **không chặn được chính host**. Chỉ Dedicated Server giải quyết triệt để. Dịch vụ này được viết không phụ thuộc host hay server, để khi chuyển sang Dedicated Server không phải viết lại luật chơi.

Chi phí Photon: gói Dev 20 người chơi đồng thời, chỉ để phát triển; gói Free 100 người (tôi hiểu là tổng của mọi phòng cộng lại, trang giá không ghi rõ), được phát hành thương mại, một ứng dụng mỗi tài khoản; gói Basic 200 người giá 8 USD/tháng ([nguồn](https://ai.photonengine.com/pricing.md)).

### 5.8 Backend và chống gian lận

- Client chỉ gửi dữ kiện trận đấu. Cloud Code trên server kiểm tra rồi mới ghi điểm, kinh nghiệm và phần thưởng.
- Client không có quyền ghi trực tiếp vào các dữ liệu đó.
- Kiểm tra cơ bản: điểm có vượt mức tối đa theo thời lượng trận không, số phát bắn có vượt tốc độ bắn của súng không, trận này đã được tính chưa.
- Không để secret key trong ứng dụng.
- Đối chiếu kết quả giữa các máy trong trận chỉ phát hiện lệch đồng bộ. Nó **không** chứng minh host không gian lận, vì mọi máy đều nhận kết quả từ host.
- Vì vậy, khi còn dùng Client Host, tôi đề xuất trận do người chơi làm host chỉ cho phần thưởng nhỏ có giới hạn mỗi ngày. Bảng xếp hạng quan trọng chờ đến khi có Dedicated Server.

Hạn mức miễn phí của UGS ([nguồn](https://unity.com/products/gaming-services/pricing)): Cloud Code 1 triệu lượt gọi/tháng; Cloud Save 5 GiB, 1 triệu lượt đọc và 1 triệu lượt ghi; Analytics 50.000 người dùng/tháng; Authentication miễn phí.

---

## 6. Kế hoạch tìm kiếm asset

Chưa tải file nào. Giấy phép dưới đây đọc trên trang nguồn ngày 25/12/2026 và phải kiểm tra lại lúc tải.

### 6.1 Nguồn đề xuất

| Loại | Nguồn | Giấy phép | Dùng cho |
|---|---|---|---|
| Súng | [Quaternius Sci-Fi Gun Pack](https://poly.pizza/bundle/Scifi-Gun-Pack-rBroUbKkqM) (7 mẫu) | CC0 | Súng tạm ở M4, tham khảo hình dáng |
| Súng | [Quaternius Modular Gun Pack](https://poly.pizza/bundle/Sci-Fi-Modular-Gun-Pack-TbRddR9Fsu) (13 mẫu) | CC0 | Như trên |
| Súng, bia, đạn | [Kenney Blaster Kit](https://kenney.nl/assets/blaster-kit) (40 mẫu) | CC0 | Súng tạm, bia tập |
| Bia người | [Practice Dummy](https://poly.pizza/m/1pYOHhwjXP) | CC0 | Mục tiêu cố định |
| Drone | [Robot Enemy Flying](https://poly.pizza/m/lF3jeRJwiH) | CC0 | Mục tiêu bay |
| Vật trang trí | [Kenney Space Station Kit](https://kenney.nl/assets/space-station-kit) (90 mẫu) | CC0 | Sân đấu |
| Âm thanh súng | [Gói laser của Qvantor](https://freesound.org/people/Qvantor/packs/46776/) (30 file) | CC0 | Bắn, nạp, tích năng lượng |
| Âm thanh UI | [Kenney Digital Audio](https://kenney.nl/assets/digital-audio) (60 file) | CC0 | Nút bấm, tăng điểm |
| Âm thanh đại bác | [Doomsday Laser Cannon](https://opengameart.org/content/doomsday-laser-cannon-sound-effect) | CC0 | Đại Bác Năng Lượng |
| Hạt VFX | [Kenney Particle Pack](https://kenney.nl/assets/particle-pack) (80 ảnh) | CC0 | Tia lửa, khói, va chạm |
| Font nội dung | [Be Vietnam Pro](https://fonts.google.com/specimen/Be+Vietnam+Pro) | OFL 1.1 | Toàn bộ chữ thường |
| Font tiêu đề | [Chakra Petch](https://fonts.google.com/specimen/Chakra+Petch) hoặc [Exo 2](https://fonts.google.com/specimen/Exo+2) | OFL 1.1 | Tiêu đề, tên súng |

**Tránh dùng cho chữ tiếng Việt:** Orbitron, Oxanium và Rajdhani. Đây là các font sci-fi phổ biến nhưng thiếu nhiều chữ có dấu.

### 6.2 Phải tự làm

- Sáu mẫu súng chính thức và icon của chúng (mục 7).
- Shader tia laser, shader hologram và viền phát sáng cho URP.
- Marker căn chỉnh.
- Boss. Chưa có mẫu nào được kiểm tra giấy phép đầy đủ.
- Bộ giao diện 16 màn hình.
- Nhạc nền. Chưa tìm nguồn.

### 6.3 Quy tắc giấy phép

1. Chỉ dùng CC0, OFL hoặc giấy phép cho phép dùng thương mại rõ ràng.
2. Lưu file giấy phép đi kèm trong gói tải về, không chỉ dựa vào nhãn trên trang web. Với Quaternius điều này rất quan trọng: từ 28/08/2026 các gói mới dùng [giấy phép riêng](https://quaternius.com/license.html) cấm phát tán lại file gốc.
3. Ghi mỗi asset vào `Documentation/ASSET_INVENTORY.md`: tên, tác giả, URL, giấy phép, ngày tải, vị trí trong project.
4. Chỉ đánh dấu "có" khi file đã nằm trong project.
5. Không đưa asset của Unity Asset Store, Sketchfab Standard, CGTrader, Sonniss hoặc các gói Quaternius theo giấy phép riêng (từ 28/08/2026) lên repository công khai.
6. Không dùng mẫu giống thiết kế của thương hiệu có sẵn.

Số tam giác và kích thước texture của các mẫu trên không được ghi ở trang nguồn. Tôi sẽ đo trong Blender sau khi tải.

---

## 7. Kế hoạch tích hợp Blender

Đã kiểm tra: Blender 5.1.2 chạy được, có chức năng xuất FBX và glTF, điều khiển được qua kết nối MCP. Chưa xuất thử file nào.

### 7.1 Quy trình cho mỗi khẩu súng

1. Dựng khối thô, chụp ảnh nhiều góc, **bạn duyệt hình dáng**.
2. Dựng chi tiết, tách riêng các phần chuyển động.
3. Trải UV, làm texture và vùng phát sáng.
4. Đặt các điểm gắn: đầu nòng, tay cầm, băng đạn.
5. Lưu file `.blend` mới vào `ArtSource/Blender/`.
6. Áp dụng toàn bộ transform (Apply All Transforms), rồi xuất FBX vào `Assets/_Project/Models/Weapons/` với Forward = -Z, Up = Y, Apply Scale = FBX All. Các giá trị này chưa được thử trên Blender 5.1; tôi sẽ xuất một khối mẫu để xác nhận trước khi làm súng đầu tiên.
7. Kiểm tra trong Unity: tỉ lệ 1, góc xoay 0, súng hướng về trục Z dương, điểm gắn đúng chỗ.
8. Render icon 512×512 nền trong suốt.

Mỗi lần xuất đều tạo file mới hoặc hỏi trước khi ghi đè. Scene đang mở trong Blender của bạn sẽ không bị đụng đến nếu chưa hỏi.

### 7.2 Quy chuẩn

| Hạng mục | Giá trị đề xuất |
|---|---|
| Số tam giác | 3.000 đến 6.000 cho súng cầm tay; tối đa 1.500 cho bản nhìn từ xa |
| Texture | Dùng chung một bộ 1024×1024 cho nhiều súng nếu được |
| Material | 1, tối đa 2 mỗi súng |
| Tên file | `SM_Weapon_LaserPistol.fbx` |
| Tên điểm gắn | `Socket_Muzzle`, `Socket_Grip`, `Socket_Magazine` |

### 7.3 Nhận diện từng khẩu

| Súng | Hình dáng | Màu chính | Phần chuyển động |
|---|---|---|---|
| Súng Lục Laser | Gọn, nòng ngắn | Cyan | Khóa nòng, pin năng lượng |
| Súng Trường Laser | Dài vừa, rãnh sáng dọc thân | Xanh điện | Băng đạn, khóa nòng |
| Súng Plasma | Buồng plasma trong suốt | Tím neon | Lõi xoay |
| Đại Bác Năng Lượng | To, vòng cuộn quanh nòng | Cam năng lượng | Vòng cuộn mở khi tích lực |
| Súng Bắn Tỉa Laser | Mảnh, rất dài, có ống ngắm | Cyan nhạt | Ray nòng trượt |
| Song Súng Laser | Hai khẩu đối xứng | Xanh điện và tím | Hai khóa nòng luân phiên |

---

## 8. Khả năng build Android

### 8.1 Kết luận

**Chưa chứng minh được.** Công cụ có đủ và Unity báo hỗ trợ nền tảng Android, nhưng chưa có bản build nào được chạy vì M0 không cho phép. Khả năng build chỉ được xác nhận khi có APK chạy trên điện thoại ở M1.

### 8.2 Yêu cầu của Google Play

| Yêu cầu | Hiện tại | Việc cần làm |
|---|---|---|
| API mục tiêu 36 cho ứng dụng mới ([nguồn](https://support.google.com/googleplay/android-developer/answer/11926878)) | Tự động | Đặt rõ là 36 ở M1; SDK 36 đã có |
| Hỗ trợ trang nhớ 16 KB ([nguồn](https://developer.android.com/guide/practices/page-sizes)) | Chưa kiểm tra | Áp dụng cho ứng dụng nhắm API 35 trở lên. **Từ 01/02/2027, bản cập nhật không đạt sẽ không phát hành được.** Kiểm tra ngay ở bản build M1 (xem dưới bảng) |
| Định dạng AAB và Play App Signing ([nguồn](https://support.google.com/googleplay/android-developer/answer/9842756)) | Chưa có | M13 |
| Module gốc không quá 500 MB ([nguồn](https://developer.android.com/guide/app-bundle/faq)) | Project rất nhỏ | Theo dõi dung lượng từ M5 |
| Tài khoản cá nhân mới: 12 người thử liên tục 14 ngày ([nguồn](https://support.google.com/googleplay/android-developer/answer/14151465)) | Chưa có | Tìm người từ M9 |
| Biểu mẫu Data safety và chính sách quyền riêng tư ([nguồn](https://support.google.com/googleplay/android-developer/answer/10787469)) | Chưa có | M13; phải khai cả dữ liệu Unity và Photon thu thập |
| Phân loại độ tuổi IARC | Chưa có | M13 |
| Cảnh báo an toàn khi mở AR nếu trẻ em dùng được ([nguồn](https://support.google.com/googleplay/android-developer/answer/9898834)) | Chưa có | Làm ngay từ M1 |
| Thông báo dùng Google Play Services for AR ([nguồn](https://developers.google.com/ar/develop/privacy-requirements)) | Chưa có | M6, đặt ở trang chủ hoặc cài đặt |

**Về trang nhớ 16 KB:** Google xác nhận Unity 6 đã hỗ trợ ([nguồn](https://developer.android.com/games/engines/unity/unity-on-android)), nên không cần tự đổi NDK. Rủi ro nằm ở thư viện `.so` của bên thứ ba, ví dụ ARCore hoặc Photon. Tôi sẽ kiểm tra bằng `zipalign -c -P 16 -v 4` và `llvm-objdump` (mỗi đoạn LOAD phải từ `2**14`). Thư viện nào không đạt thì phải cập nhật hoặc thay thế.

Cấu hình đề xuất là **AR Required**: cửa hàng chỉ hiển thị game cho máy hỗ trợ ARCore. Điều này hợp lý vì không có AR thì game không chơi được.

### 8.3 Kế hoạch tối ưu

Mục tiêu 60 FPS (16,7 ms mỗi khung hình) cho máy khá và 30 FPS (33,3 ms) cho máy yếu. Tốc độ camera của ARCore giới hạn tốc độ khung hình: máy chỉ có camera AR 30 FPS thì game cũng chỉ đạt 30 ([nguồn](https://developers.google.com/ar/develop/unity-arf/camera-configs)).

Các ngân sách dưới đây là điểm bắt đầu do tôi đề xuất, phải đo lại trên máy thật.

| Hạng mục | Ngân sách ban đầu | Cách làm |
|---|---|---|
| Draw call | Dưới 150 | SRP Batcher, dùng chung material, instancing |
| Tam giác trên màn hình | Dưới 150.000 | LOD, giới hạn số mục tiêu cùng lúc |
| Hạt đang sống | Dưới 300 | Object pool, giảm theo cấp máy |
| Overdraw | Hạn chế lớp trong suốt chồng nhau | Tia laser dùng một lớp, hạt nhỏ |
| Bóng đổ | 0 đến 1 đèn | Bóng tròn giả dưới mục tiêu |
| Texture | ASTC, tối đa 1024 | Atlas cho icon và UI |
| Cấp phát bộ nhớ khi chiến đấu | 0 B mỗi khung hình | Pool cho đạn, tia, số sát thương |
| Nhiệt và pin | Không tụt FPS sau 15 phút chơi | Tắt dò mặt phẳng sau khi căn chỉnh; Adaptive Performance ở M12 |

---

## 9. Đánh giá rủi ro

| # | Rủi ro | Mức | Cách giảm |
|---|---|---|---|
| 1 | Dùng Unity 6.4 đã hết hỗ trợ cho sản phẩm thương mại | Cao | Chuyển sang 6.3 LTS trước M1 |
| 2 | Không có điện thoại để thử | Cao | Chuẩn bị máy hỗ trợ ARCore trước M1 |
| 3 | Sai lệch tọa độ giữa hai máy làm bắn không trúng | Cao | Marker, đo sai số ở M2, chặn vào trận khi vượt ngưỡng |
| 4 | Người chơi va chạm hoặc vấp ngã | Cao | Cảnh báo an toàn, biên sân, luật chơi không thưởng cho việc chạy |
| 5 | Phạm vi quá lớn cho một người | Cao | Làm tuần tự; M7 đã là một sản phẩm chơi được |
| 6 | Fusion 2 không chạy trên phiên bản Unity đã chọn | Trung bình với 6.3, cao với 6.4 | Làm bản thử nhỏ ở đầu M8 |
| 7 | Mất theo dõi AR khi thiếu sáng hoặc xoay nhanh | Trung bình | `ARTrackingMonitor` tạm dừng trận và hướng dẫn quét lại |
| 8 | GameActivity không tương thích ARCore | Trung bình | Thử ở M1; nếu lỗi thì chuyển sang Activity |
| 9 | Vulkan lỗi hình camera trên một số máy | Trung bình | Giữ OpenGLES3, thử cả hai |
| 10 | Máy nóng làm tụt FPS | Trung bình | Phân cấp đồ họa, đo phiên 15 phút |
| 11 | Host gian lận trong Client Host | Cao | Cloud Code kiểm tra tính hợp lý, giới hạn phần thưởng; xếp hạng quan trọng chờ Dedicated Server (mục 5.8) |
| 12 | Thư viện bên thứ ba không hỗ trợ trang nhớ 16 KB, bắt buộc từ 01/02/2027 | Trung bình | Kiểm tra từ bản build M1; cập nhật hoặc thay thư viện không đạt |
| 13 | Asset sai giấy phép | Trung bình | Quy tắc ở mục 6.3 |
| 14 | Mất dữ liệu vì chưa có Git | Trung bình | Khởi tạo Git ở đầu M1 |
| 15 | Tên "AR Laser Tag" trùng với ứng dụng khác | Chưa rõ | Kiểm tra tên trước M13 |
| 16 | Package Cloud Code cho Unity 6.3 chỉ có bản pre-release | Thấp | Xem lại trước M10 (mục 3.1) |

### Những điều chưa biết

- Project có build được Android hay không.
- GameActivity chạy cùng ARCore có ổn định không.
- Sai số căn chỉnh thực tế bằng marker, và khoảng cách nhận diện tối đa của marker A4.
- Tính năng shared anchor của AR Foundation có chạy trên ARCore không: tài liệu có liệt kê ARCore nhưng không có hướng dẫn riêng.
- Fusion 2.1.4 có chạy trên Unity 6.4 không.
- FPS thật trên bất kỳ điện thoại nào.

---

## 10. Lộ trình triển khai

Mỗi milestone kết thúc bằng một báo cáo và chờ bạn duyệt.

| Mốc | Mục tiêu | Tiêu chí nghiệm thu |
|---|---|---|
| **M0** | Kiểm tra chỉ đọc | Báo cáo này được duyệt |
| **M1** | AR Foundation và build Android | APK cài được, thấy hình camera, theo dõi vị trí hoạt động trên máy thật |
| **M2** | Theo dõi, mặt phẳng, căn chỉnh marker | Có bảng sai số đo bằng thước; mất theo dõi được phát hiện và phục hồi |
| **M3** | Đặt sân và mục tiêu | Mục tiêu đứng yên khi người chơi đi quanh; đo được độ trôi |
| **M4** | Bắn và trúng đạn | Hai kiểu bắn hoạt động, có nạp đạn, đổi súng; unit test cho sát thương và đạn |
| **M5** | 6 súng, animation, VFX, âm thanh | Đủ 6 súng trong project và trên máy thật, đúng ngân sách đồ họa; có mẫu bia, drone và boss, giấy phép đã ghi lại |
| **M6** | 16 màn hình giao diện, nhạc nền | Mọi nút có chức năng hoặc chưa hiển thị; tiếng Việt không lỗi font; nhạc nền có giấy phép rõ ràng và chỉnh được âm lượng |
| **M7** | Hoàn thiện Luyện Tập Bắn Súng | Chơi trọn vẹn từ mở ứng dụng đến kết quả; có boss, điểm, lưu cục bộ |
| **M8** | Kiến trúc multiplayer | Hai máy vào chung phòng, thấy vị trí nhau trong hệ tọa độ sân |
| **M9** | Đấu Tự Do | Trận nhiều người hoàn chỉnh; trúng đạn được xác thực; kết nối lại được |
| **M10** | Backend | Đăng nhập, lưu, xếp hạng; client bị sửa không ghi được điểm giả |
| **M11** | Đấu Theo Đội, rồi Sinh Tồn Đồng Đội | Đấu Theo Đội: chơi hết một trận, xác định đúng đội thắng, lưu được kết quả. Sinh Tồn Đồng Đội: chơi hết một trận, đếm đúng người còn sống, điều kiện thua kích hoạt đúng. Nghiệm thu riêng từng chế độ |
| **M12** | Tối ưu và kiểm thử | Đạt FPS mục tiêu trên máy thật, có số liệu profiling, phiên 15 phút ổn định |
| **M13** | Bản phát hành thử | AAB ký hợp lệ, đạt 16 KB, đủ hồ sơ; bắt đầu closed test |
| **M14** | Google Play | Đủ 12 người trong 14 ngày, được duyệt phát hành |

### Trạng thái kiểm thử

Mỗi tính năng mang đúng một trạng thái cao nhất đã có bằng chứng:

| Trạng thái | Bằng chứng cần có |
|---|---|
| IMPLEMENTED | Code đã viết |
| COMPILED | Unity biên dịch, Console không lỗi |
| UNIT TESTED | Test EditMode chạy và đạt |
| PLAYMODE TESTED | Test PlayMode hoặc XR Simulation chạy và đạt |
| DEVICE VERIFIED | Chạy trên điện thoại thật, có ảnh, video hoặc log |
| PRODUCTION READY | Đạt cả hiệu năng, ổn định và nghiệm thu |

XR Simulation cho phép thử AR ngay trong Editor, nhưng Unity nêu rõ nó không thay thế thiết bị thật ([nguồn](https://docs.unity3d.com/Packages/com.unity.xr.arfoundation@6.4/manual/xr-simulation/simulation-overview.html)).

**Hiện tại chưa có tính năng game nào đạt trạng thái nào.**

---

## 11. Hành động tiếp theo

### 11.1 Quyết định cần từ bạn

| # | Quyết định | Đề xuất |
|---|---|---|
| 1 | Phiên bản Unity | Chuyển sang 6000.3.31f1 LTS (phương án A) |
| 2 | Vị trí project | Đường dẫn ngắn không dấu cách, ví dụ `C:\Workspace\ARLaserTag` |
| 3 | Application ID | Dạng `com.<tên của bạn>.arlasertag`. Không đổi được sau khi đã phát hành |
| 4 | Git | Tạo repository trên máy, chưa đẩy lên GitHub |
| 5 | Điện thoại | Cho biết model bạn đang có |

### 11.2 Đề xuất M1 để phê duyệt

**Mục tiêu:** một APK chạy trên điện thoại thật, hiển thị hình camera và theo dõi được vị trí.

**Phương án kỹ thuật**

Các bước dưới đây giả định bạn chọn phương án A. Nếu chọn B: bỏ bước 1, dùng project hiện tại và thay AR 6.3.5 bằng 6.4.3.

1. Cài Unity 6000.3.31f1 kèm module Android, tạo project URP mới. Giữ nguyên project hiện tại.
2. Tạo Git repository, `.gitignore` cho Unity và Git LFS.
3. Cài AR Foundation và ARCore 6.3.5.
4. Chuyển sang Android, đặt API tối thiểu 29 và API mục tiêu 36, AR Required, khóa hướng màn hình.
5. Thêm renderer feature cho AR.
6. Tạo scene thử tối giản có cảnh báo an toàn và dòng trạng thái theo dõi.
7. Build APK, cài qua USB, đọc log.
8. Kiểm tra căn chỉnh 16 KB của các thư viện trong APK.

**File sẽ tạo**

- `Assets/_Project/` và các file `.asmdef` cho `Core`, `Utilities`, `AR`, `Bootstrap`
- `Assets/_Project/Scenes/ARSmokeTest.unity`
- `Assets/_Project/Scripts/AR/ARSessionManager.cs` và `ARTrackingMonitor.cs`
- `Assets/_Project/Tests/EditMode/` với test đầu tiên
- `CLAUDE.md`, `.gitignore`, `.gitattributes`
- `Documentation/`: `ROADMAP.md`, `PACKAGE_MANIFEST.md`, `BUILD_GUIDE.md`, `CHANGELOG.md`
- `Assets/XR/` (Unity tự tạo khi bật ARCore)

**File sẽ chỉnh sửa:** `Packages/manifest.json`, `ProjectSettings/*`, `Mobile_RPAsset`, `Mobile_Renderer`.

**Package cần cài:** `com.unity.xr.arfoundation` 6.3.5, `com.unity.xr.arcore` 6.3.5, `com.unity.mobile.android-logcat`. Nguồn: registry chính thức của Unity.

**Asset cần tải:** không có.

**Rủi ro:** GameActivity không hợp ARCore (dự phòng: Activity); Vulkan lỗi hình camera (dự phòng: OpenGLES3); lỗi Gradle; máy không hỗ trợ ARCore.

**Kế hoạch kiểm thử**

| Bước | Trạng thái đạt được |
|---|---|
| Unity biên dịch, Console 0 lỗi | COMPILED |
| Test cho logic trạng thái phiên AR | UNIT TESTED |
| Chạy scene với XR Simulation | PLAYMODE TESTED |
| Cài APK, thấy camera, di chuyển và quan sát theo dõi, lưu log | DEVICE VERIFIED |

**Kết quả mong đợi:** ứng dụng mở trên điện thoại, hiện cảnh báo an toàn, xin quyền camera, hiển thị hình camera và trạng thái theo dõi bằng tiếng Việt. Chưa có súng, mục tiêu hay menu.

**M0 dừng tại đây. Chờ phê duyệt.**
