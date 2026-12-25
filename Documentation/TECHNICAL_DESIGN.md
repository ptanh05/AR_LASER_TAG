# Thiết kế kỹ thuật — AR Laser Tag

Giải thích các quyết định khó thấy khi chỉ đọc code. Cách chia module nằm ở `ARCHITECTURE.md`.

## Đặt gốc sân bằng marker

1. ARCore báo vị trí marker A liên tục, nhưng từng lần đọc bị rung. `ArenaCalibration` gom 30 mẫu, mỗi 0,1 giây một mẫu.
2. Mẫu chỉ được nhận khi máy cách marker 0,25 đến 1,5 m và nghiêng không quá 45°.
3. Cần ít nhất 15 mẫu tốt, dao động không quá 2 cm và 1,5°. Không đạt thì báo lý do và cho quét lại.
4. Gốc sân gắn vào một anchor, nên đi theo khi ARCore chỉnh lại bản đồ.

Các ngưỡng nằm trong `CalibrationSettings`. Đây là số tính trước, phải chỉnh lại sau khi đo trên điện thoại thật.

Mất theo dõi quá 0,3 giây thì game dừng bắn và dừng đồng hồ. Có lại đủ 0,5 giây thì chơi tiếp, và game đề nghị kiểm tra lại gốc sân.

## Bắn

- **Tia tức thời:** raycast từ giữa màn hình, tức là từ camera AR. Hiệu ứng vẽ từ nòng súng, nhưng việc trúng hay không chỉ tính theo tia này.
- **Đạn bay:** kiểm tra cả đoạn đường đạn đi trong khung hình, nên đạn nhanh không xuyên qua mục tiêu mỏng. Vụ nổ giảm dần sát thương từ tâm ra rìa, ở rìa còn 30%.

`WeaponState` là C# thuần: tốc độ bắn, băng đạn và nạp đạn test được mà không cần scene.

## Luật chơi

`PracticeMatch` (thời gian, điểm, chuỗi) và `BossBrain` (lộ thân, khiên, nhịp bắn) cũng là C# thuần và nhận thời gian qua `Tick(deltaTime)`. `MatchController` nối chúng với súng và mục tiêu, và là nơi duy nhất đổi `Time.timeScale`.

## Lưu dữ liệu

Một file JSON trong thư mục riêng của ứng dụng. `SaveStore` ghi ra file tạm rồi mới thay file cũ, nên tắt máy giữa chừng không làm mất dữ liệu. File đọc không được thì đổi tên thành `.corrupt` và game báo cho người chơi.

Điểm cao chỉ lưu trên máy và người chơi sửa được. Chấp nhận được khi chơi một mình. Bảng xếp hạng chung (M10) phải do máy chủ tính, không nhận điểm do ứng dụng gửi lên.

## Hiệu năng

- Đạn là dữ liệu trong một danh sách, không phải GameObject. Tia, đạn và hiệu ứng vẽ bằng vài ParticleSystem tạo sẵn, nên bắn không tạo hay hủy đối tượng nào.
- Mô hình không có texture: màu và bóng nằm trong đỉnh, nên các súng dùng chung vật liệu.
- Menu chạy 60 khung hình/giây. Khi AR chạy, tốc độ đi theo camera.

Đo trong Editor ngày 26/12/2026 bằng `PerformanceTests`. **Đây không phải hiệu năng điện thoại:**

| Cảnh | Draw call | SetPass | Tam giác |
|---|---|---|---|
| Sân, đang chờ | 39 | 16 | 22.654 |
| Đang bắn mục tiêu | 38 | 18 | 14.974 |
| Có boss | 32 | 14 | 18.102 |

Script cấp phát 0 byte mỗi khung hình ở mức trung vị; khung hình cao nhất 672 byte. Test sẽ hỏng nếu các số này vượt ngưỡng.

## Build Android

- IL2CPP, ARM64, Android 10 trở lên, Vulkan rồi tới OpenGL ES 3.
- R8 chưa bật, vì nó có thể xóa nhầm lớp Java của ARCore và chưa có điện thoại để kiểm tra.
- `ReleaseManifest` bỏ quyền `INTERNET` khỏi bản phát hành. Unity tự thêm quyền này dù game không dùng mạng. Làm M8 thì phải bỏ lớp này và viết lại chính sách quyền riêng tư.
- Khóa ký đọc từ biến môi trường. Player Settings được trả lại như cũ sau khi build.

## Chơi mạng (chưa làm)

Nền đã có là tọa độ sân chung: mỗi máy quét cùng marker rồi gửi vị trí theo tọa độ sân. Chưa chọn xong thư viện mạng. Hai điểm phải giải quyết: ai xác nhận phát bắn trúng, và làm gì khi gốc sân của hai máy lệch nhau.
