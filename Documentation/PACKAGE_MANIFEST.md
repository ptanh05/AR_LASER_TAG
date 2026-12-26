# Danh sách package — AR Laser Tag

Nguồn gốc: sao chép từ mục 3.2 của `M0_PROJECT_AUDIT.md` và bổ sung theo CONTRACT.md cho M1.

Cột "Phiên bản thực tế" lấy từ `Packages/packages-lock.json` ngày 25/12/2026.

---

## Quy tắc cột trạng thái

| Trạng thái | Nghĩa |
|---|---|
| `có sẵn` | Đã có trong project từ trước (template hoặc tự cài) |
| `đã cài` | Đã cài và có trong `Packages/packages-lock.json` |
| `chưa cài` | Chưa cài, sẽ cài ở milestone sau |

---

## Package M1 (AR và hạ tầng)

| Package | Phiên bản kế hoạch | Phiên bản thực tế | Mốc | Mục đích | Giấy phép | Trạng thái |
|---|---|---|---|---|---|---|
| `com.unity.xr.arfoundation` | 6.3.5 | 6.3.5 | M1 | Lớp AR chung, trừu tượng hoá ARCore | Unity Companion | đã cài |
| `com.unity.xr.arcore` | 6.3.5 | 6.3.5 | M1 | Plugin ARCore cho Android | Unity Companion | đã cài |
| `com.unity.xr.management` | 4.6.1 | 4.6.1 | M1 | Quản lý XR subsystem; tự cài theo AR Foundation | Unity Companion | đã cài |
| `com.unity.xr.core-utils` | 2.5.3 | 2.6.0 | M1 | Tiện ích chung cho XR; tự cài theo ARCore | Unity Companion | đã cài |
| `com.unity.mobile.android-logcat` | 1.5.0 | 1.5.0 | M1 | Đọc logcat từ điện thoại ngay trong Editor | Unity Companion | đã cài |

---

## Package có sẵn trong template URP

| Package | Phiên bản thực tế | Mục đích | Giấy phép |
|---|---|---|---|
| `com.unity.render-pipelines.universal` | 17.3.0 (đi kèm Editor) | Universal Render Pipeline | Unity Companion |
| `com.unity.inputsystem` | 1.20.2 | Input System mới | Unity Companion |
| `com.unity.ugui` | 2.0.0 (đi kèm Editor) | Giao diện, đã gồm TextMeshPro | Unity Companion |
| `com.unity.test-framework` | 1.6.0 (đi kèm Editor) | Test EditMode và PlayMode | Unity Companion |
| `com.unity.timeline` | 1.8.13 | Timeline (chưa dùng) | Unity Companion |
| `com.unity.ai.navigation` | 2.0.17 | NavMesh (chưa dùng) | Unity Companion |
| `com.unity.visualscripting` | 1.9.13 | Visual Scripting (không dùng) | Unity Companion |
| `com.unity.collab-proxy` | 2.15.0 | Unity Version Control (không dùng) | Unity Companion |
| `com.unity.multiplayer.center` | 1.0.1 (đi kèm Editor) | Gợi ý công cụ multiplayer (chưa dùng) | Unity Companion |
| `com.unity.ide.rider` / `com.unity.ide.visualstudio` | 3.1.0 / 2.0.26 | Kết nối trình soạn code | Unity Companion |

---

## Package M6 trở đi (chưa cài)

| Package | Phiên bản kế hoạch (Unity 6.3) | Mốc | Mục đích | Giấy phép | Trạng thái |
|---|---|---|---|---|---|
| `com.unity.localization` | 1.5.14 | M6 | Tiếng Việt và đa ngôn ngữ | Unity Companion | chưa cài |

---

## Package M8 (chơi nhiều người)

| Package | Phiên bản thực tế | Mục đích | Giấy phép | Trạng thái |
|---|---|---|---|---|
| `com.unity.netcode.gameobjects` | 2.14.0 | Kết nối và gửi gói tin giữa các máy cùng Wi-Fi | Unity Companion | đã cài |
| `com.unity.transport` | 2.7.5 | Lớp UDP; tự cài theo Netcode | Unity Companion | đã cài |
| `com.unity.nuget.mono-cecil` | 1.11.4 | Sinh code lúc biên dịch; không vào APK | MIT | đã cài |

---

## Package M10 trở đi — Unity Gaming Services (chưa cài)

| Package | Phiên bản kế hoạch (Unity 6.3) | Mốc | Mục đích | Giấy phép | Trạng thái |
|---|---|---|---|---|---|
| `com.unity.services.core` | 1.19.1 | M10 | Nền tảng UGS, tự cài theo Authentication | Unity Companion | chưa cài |
| `com.unity.services.authentication` | 3.9.1 | M10 | Đăng nhập Unity Gaming Services | Unity Companion | chưa cài |
| `com.unity.services.cloudsave` | 3.4.2 | M10 | Lưu tiến trình người chơi | Unity Companion | chưa cài |
| `com.unity.services.leaderboards` | 2.4.1 | M10 | Bảng xếp hạng | Unity Companion | chưa cài |
| `com.unity.services.cloudcode` | 2.10.4 _(pre-release)_ | M10 | Xác thực kết quả trận trên server | Unity Companion | chưa cài |
| `com.unity.services.analytics` | 6.3.0 | M10 | Thống kê hành vi người dùng | Unity Companion | chưa cài |

> **Lưu ý Cloud Code:** Trên Unity 6.3, chỉ có dòng 2.10 và tài liệu xếp 2.10.4 vào nhóm pre-release. Dòng 3.x yêu cầu Unity 6.7. Sẽ xem xét lại trước M10.

---

## Package M12 trở đi (chưa cài)

| Package | Phiên bản kế hoạch | Mốc | Mục đích | Giấy phép | Trạng thái |
|---|---|---|---|---|---|
| `com.unity.adaptiveperformance` | _(đi kèm Editor)_ | M12 | Tự giảm đồ họa khi máy nóng | Unity Companion | chưa cài |
| `com.unity.adaptiveperformance.google.android` | _(đi kèm Editor)_ | M12 | Plugin Android cho Adaptive Performance | Unity Companion | chưa cài |
| `com.unity.memoryprofiler` | 1.2.2 | M12 | Kiểm tra rò rỉ bộ nhớ | Unity Companion | chưa cài |

---

## Package không cài

| Package | Lý do |
|---|---|
| `com.unity.services.cloud-diagnostics` | Đã ngừng phát triển từ Unity 6.2; thay bằng Unity Dashboard |
| Photon Fusion 2 | Cần tài khoản và internet; mọi người chơi luôn ở cùng một phòng nên dùng Netcode for GameObjects qua Wi-Fi (duyệt 26/12/2026) |
| `com.unity.xr.interaction.toolkit` | Chủ yếu cho kính VR và tay cầm; chưa thấy cần cho game AR điện thoại |

---

## Package có thể gỡ sau khi được phê duyệt

| Package | Lý do |
|---|---|
| `com.unity.visualscripting` | Không dùng Visual Scripting trong project |
| `com.unity.collab-proxy` | Nếu dùng Git thay vì Unity Version Control |

---

Asset (font, ảnh, âm thanh, model) ghi ở `ASSET_INVENTORY.md`, không ghi ở đây.

---

*Không điền phiên bản phỏng đoán; chỉ lấy từ `packages-lock.json`.*
