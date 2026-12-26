# Kiến trúc — AR Laser Tag

Dành cho người mới vào project. Quy tắc bắt buộc nằm ở mục 5 của `CLAUDE.md`; tài liệu này giải thích cách các phần ghép lại.

## Các module

Mỗi thư mục trong `Assets/_Project/Scripts/` là một assembly riêng, nên tham chiếu sai chiều sẽ lỗi biên dịch.

| Module | Việc của nó | Lớp nên đọc trước |
|---|---|---|
| Core | Kiểu dữ liệu và interface dùng chung, không phụ thuộc gì | `ArenaFrame`, `IArenaCoordinateSystem` |
| Utilities | Đo FPS, ghi file an toàn | `FrameRateCounter`, `SafeFile` |
| AR | Phiên ARCore, theo dõi, marker, hệ tọa độ sân | `ARSessionManager`, `CalibrationFlow` |
| Combat | Máu và sát thương | `Health`, `BlastDamage` |
| Weapons | Sáu súng, đạn, hiệu ứng bắn | `PlayerWeapons`, `WeaponState` |
| Gameplay | Sân, mục tiêu, boss, luật một ván | `PracticeMatch`, `BossBrain`, `ArenaSetupFlow` |
| Player | Hồ sơ, cài đặt, điểm cao, cấp độ, nhiệm vụ và file lưu | `PlayerDataService`, `PlayerProgress`, `SaveStore` |
| Multiplayer | Phòng chơi, gói tin, xác nhận phát bắn | `NetSession`, `RoomServer`, `RoomClient`, `SurvivalDirector` |
| Online | Gửi và tải bảng xếp hạng qua HTTPS | `LeaderboardClient`, `OnlineStore` |
| UI | Màn hình menu, HUD, nhạc | `ScreenNavigator`, `TextCatalog` |
| Bootstrap | Ghép mọi thứ, chuyển màn hình | `AppBootstrap`, `MenuFlow`, `MatchController`, `RoomFlow`, `VersusMatch` |
| Editor | Dựng scene, prefab, build | `RebuildAll`, `AndroidBuilder` |

Hai ranh giới quan trọng nhất:

- **Gameplay, Weapons và UI không biết tới AR.** Chúng chỉ thấy interface trong Core. Nhờ vậy luật chơi chạy được trong test mà không cần camera.
- **Không có GameManager.** `AppBootstrap` tạo các dịch vụ rồi truyền cho nơi cần qua hàm `Setup`. Không có singleton và không dùng `Find*`.

`ArchitectureTests` kiểm tra các ranh giới này ở mỗi lần chạy test.

## Từ lúc mở ứng dụng tới lúc bắn

```
AppBootstrap.Awake      tạo hồ sơ, menu; chưa động tới camera
  MenuFlow              khởi động → trang chủ → chọn chế độ, súng → cảnh báo an toàn
  AppBootstrap          người chơi đồng ý → nối các phần AR
    ARSessionManager    kiểm tra máy → xin quyền camera → chạy phiên AR
    chơi một mình
      AutoArenaPlacer   đặt sân quanh người chơi, xác nhận luôn
    vào phòng, hoặc tự bấm Chỉnh sân
      CalibrationFlow   quét marker → lọc mẫu → neo gốc sân (chơi một mình đặt trên sàn được)
      ArenaSetupFlow    chọn cỡ sân → xác nhận
    MatchController     đếm ngược → chơi → kết quả → lưu
```

Phiên AR nghỉ sau 60 giây ở menu liên tục (camera tắt, màn hình được phép tối) nếu không trong phòng. Khi người chơi chọn chế độ hoặc vào phòng, AR thức ngay — không cần xin quyền lại, tracking khởi động lại như khi ứng dụng trở về từ nền, sân tự đặt lại. Thời gian có thể chỉnh trong `ArTrackingSettings._menuIdleRestSeconds`.

## Hệ tọa độ sân

Mỗi điện thoại có gốc tọa độ AR riêng, đặt ngẫu nhiên ở nơi ứng dụng khởi động. Vì vậy gameplay không dùng tọa độ AR mà dùng tọa độ sân: gốc là marker A, hoặc chỗ người chơi đang đứng khi chơi một mình; đơn vị mét. `ArenaCoordinateSystem` đổi qua lại giữa hai hệ. Khi ARCore chỉnh lại vị trí, chỉ có gốc sân dịch chuyển, mục tiêu vẫn đứng yên so với sàn.

Đây cũng là nền cho chơi nhiều người: các máy quét cùng một marker thì có chung hệ tọa độ sân.

## Trận nhiều người

```
Máy khách                                    Máy chủ phòng
RoomFlow → NetSession → RoomClient  ──────→  RoomServer   (giữ RoomState thật)
VersusMatch  ←  RoomClient (bản sao RoomState, đã làm mượt)  ←──────
```

Chủ phòng cũng chơi qua một `RoomClient` như mọi người, nên không có luật riêng cho chủ phòng. `RoomServer` và `RoomClient` không biết tới Netcode: chúng nhận và gửi qua interface, nên test được mà không cần mạng. Chỉ `NetSession` gọi thư viện mạng.

## Sinh Tồn một mình

```
SoloSurvival (ILocalMatch)
  SoloSession (IMatchSession)
    RoomServer ─── nội bộ ─── RoomClient
```

`SoloSession` cài interface `IMatchSession` và nối thẳng `RoomServer` với `RoomClient` trong cùng một tiến trình: không mở socket, không gọi Netcode. Đồng hồ của ván chỉ chạy khi có người gọi `Tick(deltaTime)`, nên ngừng gọi là cả ván đứng yên.

`SoloSurvival` cài interface `ILocalMatch` (giống `MatchController` của ván tính giờ) và lo phần bắt đầu, tạm dừng, chơi tiếp, bỏ ván và tổng kết. Nó tạo `SoloSession` với `SurvivalSettings` riêng (`_soloSurvival` của `AppBootstrap`) rồi giao cho `VersusMatch.Begin(IMatchSession)`, nên hình ảnh và HUD đi cùng đường với trận trong phòng.

`TutorialMatch` cũng là một `ILocalMatch`: nó mượn `SoloSurvival` với luật riêng (`SurvivalTutorial.asset`) và nghe sự kiện của `RoomClient` để chuyển bước. `TutorialSteps` giữ thứ tự các bước, không biết gì về Unity UI nên test được trong EditMode. `AppBootstrap` chọn giữa hướng dẫn và ván thật lúc bắt đầu ván.

## Scene và prefab được sinh bằng code

`ARSmokeTest.unity` và phần lớn prefab do các lớp `*Builder` trong Editor tạo ra. Sửa giao diện hay scene thì sửa builder rồi chạy **Dựng lại tất cả**; chỉnh tay trong scene sẽ mất ở lần dựng sau. Thông số cân bằng nằm trong `ScriptableObjects/` và không bị ghi đè.
