# M8 và M9 — Chơi nhiều người qua Wi-Fi

Nhánh: `m8-multiplayer`. Developer duyệt ngày 26/12/2026: cài Netcode for GameObjects và chơi qua Wi-Fi thay cho Photon.

## Mục tiêu

- Hai đến bốn điện thoại trong cùng căn phòng vào chung một trận và thấy nhau đúng chỗ trong sân.
- Có đủ ba màn hình Tham gia phòng, Tạo phòng, Phòng chờ.
- Đấu Tự Do chơi được từ đầu đến cuối; chủ phòng xác nhận từng phát trúng; rớt mạng thì nối lại được mà không mất điểm.

## Phương án

| Vấn đề | Cách làm | Vì sao |
|---|---|---|
| Thư viện mạng | Netcode for GameObjects 2.14.0, chỉ dùng phần kết nối và gửi gói tin | Miễn phí, không cần tài khoản, không giới hạn số người. Photon cần tài khoản và internet, trong khi mọi người luôn ở cùng một phòng |
| Ai quyết định kết quả | Máy tạo phòng (`RoomServer`) | Không phải thuê máy chủ |
| Hệ tọa độ chung | Mỗi máy quét cùng marker A, gửi vị trí theo tọa độ sân | Không giả định hai điện thoại có chung tọa độ AR |
| Tìm phòng | Chủ phòng rao tin trong Wi-Fi mỗi giây; có thêm mã phòng 7 ký tự để gõ tay | Một số Wi-Fi chặn tin rao |
| Xác nhận phát bắn | Chủ phòng tua lại vị trí mọi người về lúc người bắn nhìn thấy, tối đa 0,35 giây | Người bắn thấy đối thủ trễ hơn thực tế |
| Rớt mạng | Tự nối lại trong 60 giây, nhận lại đúng chỗ và điểm cũ | Wi-Fi điện thoại hay chập chờn |

Chủ phòng kiểm tra tốc độ bắn, băng đạn, thời gian nạp, vị trí súng so với vị trí điện thoại, và chỉ nhận phát bắn từ người còn sống. Máy khách không tự báo trúng, điểm hay kết quả.

## File

- Tạo: `Scripts/Multiplayer/` (assembly `ARLaserTag.Multiplayer`), các màn hình phòng trong `Scripts/UI/`, `RoomFlow`, `VersusMatch`, `RemotePlayer`, `RemoteShots` trong `Scripts/Bootstrap/`, `RemotePlayerBuilder`, `MenuUiBuilder.Rooms`, `MultiplayerSettings.asset`, `RemotePlayer.prefab`, và các test `RoomTests`, `NetSessionTests`, `VersusMatchTests`, `MultiProcessTests`.
- Sửa: `AppBootstrap`, `MenuFlow`, `MatchController`, `ArenaSetupFlow`, `PlayerWeapons`, trang chủ, chọn súng, bảng đặt sân, chữ tiếng Việt, chính sách quyền riêng tư.
- Thay `ReleaseManifest` bằng `NetworkManifest`, vì game giờ cần quyền mạng.

## Package và asset

`com.unity.netcode.gameobjects` 2.14.0, kéo theo `com.unity.transport` 2.7.5 và `com.unity.nuget.mono-cecil` 1.11.4. Không tải thêm asset: hình người chơi khác ghép từ khối có sẵn.

## Rủi ro

| Rủi ro | Mức | Xử lý |
|---|---|---|
| Hai máy căn marker lệch nhau nên bắn trượt | Cao, chưa đo được | Thân người tính trúng rộng 0,3 m mỗi bên, chỉnh được trong `MultiplayerSettings`; phải đo trên hai điện thoại |
| Chủ phòng gian lận | Chấp nhận | Chơi giữa bạn bè trong một phòng; kết quả không ghi vào kỷ lục hay bảng xếp hạng |
| Chủ phòng đưa game xuống nền thì trận của mọi người đứng lại | Trung bình | Màn hình Tạo phòng nhắc giữ game mở |
| Wi-Fi công cộng chặn các máy nối với nhau | Trung bình | Báo rõ lý do; dùng điểm phát sóng của một điện thoại |
| Va vào nhau ngoài đời | Cao | Cảnh báo an toàn và cảnh báo biên sân vẫn hiện trong trận |

## Kiểm thử

1. EditMode: luật phòng, xác nhận phát bắn, mã phòng, gói tin hỏng.
2. PlayMode: chủ phòng và khách trong một tiến trình, có và không có Wi-Fi xấu giả lập; cả trận bằng nút bấm thật.
3. Nhiều tiến trình: ba bản game riêng trên một máy tính, mỗi bản có gốc sân AR khác nhau (cách chạy trong `TEST_PLAN.md`).
4. Máy ảo Android: APK vào được phòng do máy tính mở, và ngược lại. Dừng ở Phòng chờ vì máy ảo không có AR.
5. Phần B, cần hai điện thoại thật.

## Phần B: chờ hai điện thoại

- Đo sai lệch vị trí giữa hai máy ở 2 m và 4 m.
- Độ trễ thật qua Wi-Fi nhà và qua điểm phát sóng.
- Tìm phòng tự động trên Wi-Fi thật.
- Tắt Wi-Fi 10 giây giữa trận rồi bật lại.
- Trận 10 phút với bốn người: nhiệt độ, pin, FPS.

## Kết quả mong đợi

Phần chạy được trên máy tính đạt đủ các mục 1 đến 4. M8 và M9 chỉ được coi là xong khi phần B đạt.
