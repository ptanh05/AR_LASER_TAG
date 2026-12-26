# M11 — Đấu Theo Đội và Sinh Tồn Đồng Đội

Nhánh: `m11-team-modes`. Làm lần lượt từng chế độ, xong và thử xong chế độ trước mới làm chế độ sau.

## Mục tiêu

- **Đấu Theo Đội:** hai đội xanh và cam, điểm tính chung cả đội, xác định đúng đội thắng, kết quả được lưu và hiện đúng.
- **Sinh Tồn Đồng Đội:** một đến bốn người cùng chống các đợt robot mạnh dần, đếm đúng số người còn đứng, cả đội gục thì thua ngay.

## Phương án

| Vấn đề | Cách làm |
|---|---|
| Vào chế độ | Chọn trên màn hình Tạo phòng. Chế độ hiện ở danh sách phòng và phòng chờ |
| Chia đội | Người mới vào đội ít người hơn; ai cũng tự bấm Đổi đội được khi còn ở phòng chờ. Mỗi đội cần ít nhất một người mới bắt đầu được |
| Đồng đội | Không gây sát thương cho nhau, đạn bay xuyên qua đồng đội |
| Đội thắng | Chủ phòng tính một lần lúc hết trận rồi gửi đi, để mọi máy hiện giống nhau. Đội không còn ai thì đội kia thắng; bằng điểm thì hòa |
| Robot | Chạy ở máy chủ phòng trong lớp riêng (`SurvivalDirector`), máy khác chỉ vẽ lại. Thông số nằm trong `SurvivalSettings` |
| An toàn | Robot bay chậm, chỉ ở phần sân trống, đạn của robot bay chậm và bắn hạ được, nên không ai phải chạy né. Không thưởng cho việc di chuyển nhanh |
| Phần thưởng | Huy chương theo số đợt vượt qua, kỷ lục lưu trên máy và chỉ để xem. Phần thưởng có giá trị phải chờ máy chủ xác thực ở M10 |

## File

- Tạo: `SurvivalSettings`, `SurvivalDirector`, `SurvivalView`, prefab robot, và các test cho từng chế độ.
- Sửa: `RoomState`, `RoomServer`, `RoomProtocol`, `RoomClient`, `RoomBeacon`, `MultiplayerSettings`, `VersusMatch`, `RemotePlayer`, `RoomFlow`, các màn hình phòng và hồ sơ, `PlayerData` (chỉ thêm trường mới), trình dựng giao diện, chữ tiếng Việt.

## Package và asset

Không cài thêm gói, không tải thêm asset. Robot dùng lại model mục tiêu tự làm ở các mốc trước.

## Rủi ro

| Rủi ro | Xử lý |
|---|---|
| Người chơi khó phân biệt đội nếu không phân biệt được màu | Luôn có tên đội bằng chữ kèm màu |
| Máy khác bản cũ đọc sai gói tin | Tăng số hiệu giao thức; bản cũ bị báo khác phiên bản |
| Nhiều robot làm nặng máy và mạng | Giới hạn số robot cùng lúc; đạn chỉ gửi một lần lúc bắn ra |
| Độ khó chưa hợp lý | Thông số nằm trong asset; phải chơi thử trên điện thoại thật |

## Kiểm thử

1. EditMode: luật từng chế độ, chia đội, đếm người, thắng thua, gói tin.
2. PlayMode: chơi trọn trận bằng nút bấm thật, kiểm tra bố cục mọi màn hình liên quan.
3. Nhiều tiến trình: ba bản game riêng phải ra cùng một kết quả.
4. Dựng APK và kiểm tra thư viện 16 KB.
5. Hai điện thoại thật: chưa làm được, chờ thiết bị.
