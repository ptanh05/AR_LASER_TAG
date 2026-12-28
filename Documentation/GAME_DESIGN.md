# Thiết kế game — AR Laser Tag

Mô tả game đang có. Bảng số được chép từ `Assets/_Project/ScriptableObjects/` ngày 26/12/2026; khi hai bên khác nhau thì file asset đúng.

## Ý tưởng

Căn phòng của bạn là sân đấu. Điện thoại là khẩu súng. Muốn ngắm thì phải xoay người, muốn né thì phải bước.

Ba nguyên tắc:

1. **An toàn trước.** Không có cơ chế nào thưởng cho việc chạy. Cầu năng lượng của boss bay 1,1 m/s, chậm hơn người đi bộ, và có thể bắn vỡ thay vì né.
2. **Đọc được trong một giây.** Mục tiêu sáng màu, viền rõ trên nền phòng bất kỳ.
3. **Ván ngắn.** Giơ điện thoại lâu sẽ mỏi tay, nên ván dài nhất là 3 phút.

## Một ván

Chọn thời gian và hai khẩu súng → đọc cảnh báo an toàn → đếm ngược 3 giây → bắn → boss xuất hiện → kết quả.

| Chế độ | Thời gian | Boss tới khi còn | Lưu điểm |
|---|---|---|---|
| Luyện tập 1 phút | 60 giây | 25 giây | Có |
| Luyện tập 2 phút | 120 giây | 45 giây | Có |
| Luyện tập 3 phút | 180 giây | 60 giây | Có |
| Tập tự do | Không giới hạn | Không có boss | Không |

Chơi một mình thì không phải đặt sân: mỗi ván game tự lấy chỗ người chơi đang đứng, sân trải ra trước mặt. Sân này không có đường viền và không cảnh báo ra khỏi sân.

Muốn tự chọn sân thì tạm dừng và bấm Chỉnh sân. Sân mặc định 4 × 5 m, nhỏ nhất 2 × 2 m, lớn nhất 5 × 6 m. Với sân tự chọn, cảnh báo hiện khi người chơi còn cách biên 0,5 m.

## Đấu Tự Do

Hai đến bốn người trong cùng căn phòng, chung Wi-Fi, ai cũng là đối thủ của nhau. Một người tạo phòng, đặt sân và bấm bắt đầu; những người còn lại quét cùng marker A.

| Luật | Giá trị |
|---|---|
| Thời gian | 3, 5 hoặc 10 phút |
| Giới hạn hạ gục | Không giới hạn, 10 hoặc 20 |
| Máu | 100 |
| Hồi sinh | Sau 5 giây, được bảo vệ 2 giây |
| Đếm ngược | 5 giây |

Người có nhiều lần hạ nhất thắng; bằng nhau thì người bị hạ ít hơn xếp trên. Người bị hạ được nhắc đứng yên, không phải chạy về chỗ nào. Không có boss hay mục tiêu trong trận. Hồ sơ chỉ đếm số trận và số lần thắng trên máy, không tính vào kỷ lục cá nhân.

Đồ đạc thật trong phòng không chắn đạn, vì game không biết chúng ở đâu.

## Đấu Theo Đội

Dùng chung luật và bảng số với Đấu Tự Do, khác ở các điểm sau:

- Hai đội: Đội Xanh và Đội Cam. Người vào phòng được xếp vào đội ít người hơn và tự đổi đội được ở Phòng chờ. Mỗi đội cần ít nhất một người.
- Điểm đội là tổng số lần hạ của cả đội, kể cả người đã rời trận. Đội đạt giới hạn trước, hoặc nhiều điểm hơn khi hết giờ, thì thắng; bằng nhau thì hòa.
- Bắn trúng đồng đội không gây sát thương và tia đạn đi xuyên qua.
- Một đội không còn ai trong trận thì đội kia thắng ngay.

Màu đội luôn đi kèm tên đội, để người khó phân biệt màu vẫn chơi được.

## Sinh Tồn Đồng Đội

Một đến bốn người cùng chống lại từng đợt robot. Không đếm giờ; chủ phòng chọn 5, 8 hoặc 12 đợt.

| Luật | Giá trị |
|---|---|
| Số robot | Đợt 1 có 3 con, mỗi đợt sau thêm 1,5 con (làm tròn lên). Mỗi người thêm vào làm số robot tăng một nửa. Tối đa 6 con cùng lúc |
| Nhịp bắn của robot | Mỗi đợt nhanh hơn 5%, nhanh nhất gấp đôi lúc đầu |
| Cầu năng lượng | Bay 1,1 m/giây, chạm vào mất 20 máu, tối đa 4 quả cùng lúc, bắn một phát là vỡ |
| Nghỉ giữa hai đợt | 5 giây. Người đã gục trở lại khi đồng đội vượt qua đợt |
| Thua | Cả đội cùng gục |

| Robot | Máu | Bắn mỗi | Xuất hiện |
|---|---|---|---|
| Trinh Sát | 40 | 5 giây | Từ đợt 1 |
| Hộ Vệ | 90 | 4 giây | Từ đợt 2 |
| Chỉ Huy | 400 | 2,5 giây | Mỗi 4 đợt một con, và luôn có ở đợt cuối |

Huy chương vàng khi vượt qua mọi đợt, bạc khi vượt qua ít nhất một nửa, đồng khi vượt qua ít nhất một đợt. Hồ sơ lưu đợt cao nhất và số huy chương vàng, chỉ để xem trên máy.

Robot chỉ bay trong phần sân trống, chậm và cao ngang tầm mắt. Bắn vỡ cầu năng lượng là đủ để không mất máu, nên không ai phải chạy né. Đồng đội không bắn trúng nhau.

## Sinh Tồn một mình

Có trong Luyện tập. Bấm là chơi ngay: không tạo phòng, không đặt sân, không marker. Robot tới từng đợt, mỗi đợt khó hơn; hết máu thì thua. Mục tiêu là sống sót càng nhiều đợt càng tốt.

Chế độ này lấp chỗ trống giữa Luyện tập tính giờ (mục tiêu thụ động) và Sinh Tồn Đồng Đội (cần phòng và Wi-Fi): người chơi một mình vẫn có thể thử độ khó tăng dần, không cần chuẩn bị gì thêm. Robot, đạn và luật là của Sinh Tồn Đồng Đội, không thêm mô hình hay âm thanh nào.

| Luật | Giá trị |
|---|---|
| Số robot đợt đầu | 2 |
| Thêm mỗi đợt | 0,6 con, làm tròn lên: 2, 3, 4, 4, 5, 5, 6, … |
| Tối đa cùng lúc | 4 con |
| Nhịp bắn | Mỗi đợt, thời gian giữa hai phát ngắn đi 4% so với đợt đầu; không ngắn hơn 40% (từ đợt 16) |
| Hồi máu | Hồi 20% máu tối đa sau mỗi đợt qua |
| Nghỉ giữa đợt | 7 giây |
| Chỉ Huy | Mỗi 4 đợt có một con, ra sau cùng; đợt đó số robot thường còn một nửa |
| Cầu năng lượng | Trúng mất 15 máu; bắn vỡ thì hồi 10 máu. Trúng hai quả liên tiếp mà chưa bắn vỡ quả nào thì hiện một dòng nhắc, mỗi ván một lần |
| Chỗ robot bay | Trong sân, tức là phía trước chỗ người chơi đứng lúc vào ván; đi vào giữa sân thì có thể có robot ở sau lưng |
| Tạm dừng | Được; chơi tiếp đếm ngược 3 giây |
| Kỷ lục | Số đợt đã vượt qua; lưu trên máy, không lên bảng xếp hạng chung |

Số trên nằm trong `Assets/_Project/ScriptableObjects/SurvivalSolo.asset`.

### Vì sao chọn các số này

Hai ván thật đầu tiên (27/12/2026, J5 Pro) đều gục ở đợt 4: Chỉ Huy ra trước rồi cả đợt robot ra theo. Mô phỏng bằng chính luật chơi của game, với người chơi máy được chỉnh cho giống hai ván đó, cho thấy đợt 4 là một bức tường: 88–100% số ván dừng ở đó, kể cả người chơi giỏi. Quay sang bắn cầu còn làm người chơi chậm gục sớm hơn là mặc kệ cầu, trái với ý của chế độ này.

Sau khi sửa, 500 ván mỗi kiểu (chưa phải số đo người thật):

| Kiểu người chơi | Trung vị | Nửa số ván nằm trong khoảng | Thời gian trung vị |
|---|---|---|---|
| Người mới | 3 đợt | 2–5 | 1 phút 25 giây |
| Giống hai ván đã ghi hình | 6 đợt | 5–8 | 2 phút 10 giây – 2 phút 25 giây |
| Trung bình | 7 đợt | 5–9 | 2 phút 30 giây |
| Nhanh và chính xác | 14 đợt | 11–17 | 5 phút |

Khó dần đều: người chơi trung bình gục ở đợt 5 với tỉ lệ 7%, đợt 6 là 12%, đợt 7 là 32%, đợt 8 là 53%. Thử với cả sáu súng và với người chơi kém hoặc giỏi hơn 30%, không đợt nào chặn đứng mọi người như trước.

## Lần mở game đầu tiên

Vừa cài xong, mở game là thấy màn hình chào: đặt tên, chọn một trong tám ảnh đại diện, bấm **Bắt đầu**. Không có tài khoản, mật khẩu hay email, và không cần mạng. Để trống tên cũng chơi được, game gọi là "Người chơi". Tên và ảnh đổi lại được trong Hồ sơ.

Bấm Bắt đầu thì qua cảnh báo an toàn, vào màn hướng dẫn, rồi về trang chủ. Màn hình chào không hiện lại, trừ khi người chơi xóa dữ liệu trong Cài đặt rồi mở lại game. Người cập nhật từ bản cũ mà đã chơi hoặc đã đặt tên thì không bị hỏi.

## Hướng dẫn cho người chơi lần đầu

Màn hướng dẫn hiện ngay sau màn hình chào. Ai thoát ra khi chưa học xong thì lần đầu bấm chơi một mình, dù chọn chế độ nào, sẽ vào hướng dẫn trước rồi mới tới ván đã chọn. Không có trang chữ nào để đọc: học bằng cách bắn một con robot thật, mỗi lúc một câu ngắn ở trên cùng màn hình.

| Bước | Qua bước khi |
|---|---|
| 1. Xoay người tìm robot | Robot ở trong màn hình đủ 1,5 giây |
| 2. Ngắm và giữ nút BẮN | Trúng 3 phát, hoặc hạ được robot |
| 3. Bắn vỡ cầu năng lượng | Bắn vỡ một quả |
| 4. Nạp năng lượng | Bấm nạp, hoặc súng đã tự nạp trong lúc học |

Mỗi bước tự qua sau 25 giây nên không ai bị kẹt. Nút **Bỏ qua** luôn hiện. Màn này mỗi lần chỉ có một con Trinh Sát, trúng cầu không mất máu, và không ghi điểm hay thống kê. Về trang chủ giữa chừng thì lần sau hướng dẫn hiện lại; muốn xem lại thì vào Cài đặt.

Người cập nhật từ bản cũ và đã chơi ít nhất một ván thì không bị hỏi lại. Trận trong phòng không có hướng dẫn, vì người khác đang chờ.

Số trên nằm trong `TutorialSettings.asset` và `SurvivalTutorial.asset`.

## Khi bị trúng đạn

- Cả màn hình ngả đỏ, đậm nhất ở rìa, rồi tan trong 0,9 giây. Mất nhiều máu thì đỏ hơn.
- Một vạch cong quanh tâm ngắm chỉ về phía người bắn, hiện 1,6 giây. Tối đa ba vạch cùng lúc.
- Sắp hết máu thì viền đỏ nhấp nháy mỗi giây một nhịp cho tới khi hồi máu hoặc gục.

Áp dụng cho boss, Đấu Tự Do, Đấu Theo Đội và Sinh Tồn. Mục tiêu luyện tập không bắn trả, nên không làm đỏ màn hình.

## Điểm (khi chơi một mình)

- Mỗi điểm sát thương được 1 điểm, cộng thêm điểm hạ theo loại mục tiêu.
- Hạ mục tiêu tiếp theo trong 4 giây thì tăng hệ số nhân, tối đa ×3.
- Bị cầu năng lượng chạm: mất 25 điểm và mất chuỗi. Người chơi không có máu và không bị loại.

## Mục tiêu

| Loại | Máu | Điểm hạ | Cách di chuyển |
|---|---|---|---|
| Bia đứng | 100 | 100 | Đứng yên |
| Bia trượt | 80 | 150 | Trượt dọc sân, chu kỳ 6 giây |
| Quả cầu | 30 | 150 | Bay lên xuống, chu kỳ 3,5 giây |
| Drone | 60 | 200 | Bay vòng, chu kỳ 9 giây |
| Hình chiếu | 50 | 200 | Ẩn 1,2 giây trong mỗi chu kỳ 4,2 giây |

Mục tiêu bị hạ xuất hiện lại sau 2 giây.

## Boss

450 máu, hạ được 500 điểm. Lặp lại: lộ thân 6 giây, bật khiên 3 giây. Boss bắn một cầu năng lượng mỗi 2,6 giây, kể cả lúc bật khiên; còn dưới nửa máu thì mỗi 1,6 giây. Tối đa 4 cầu cùng lúc. Bắn vỡ một cầu được 25 điểm.

## Vũ khí

| Súng | Kiểu bắn | Sát thương | Phát/giây | Băng đạn | Nạp đạn | Tầm |
|---|---|---|---|---|---|---|
| Súng Lục Laser | Tức thời | 18 | 4 | 12 | 1,2 giây | 15 m |
| Súng Trường Laser | Tức thời | 11 | 9 | 30 | 2 giây | 20 m |
| Song Súng Laser | Tức thời | 9 | 12 | 40 | 2,4 giây | 10 m |
| Súng Bắn Tỉa Laser | Tức thời | 75 | 0,8 | 5 | 2,5 giây | 40 m |
| Súng Plasma | Đạn bay 12 m/s, nổ 0,5 m | 30 | 2,5 | 10 | 2 giây | 15 m |
| Đại Bác Năng Lượng | Đạn bay 8 m/s, nổ 1,5 m | 90 | 0,6 | 4 | 3 giây | 15 m |

Sáu súng mở sẵn ngay từ đầu. Ván tính giờ mang hai súng, tập tự do mang cả sáu.

## Cấp độ và nhiệm vụ hôm nay

Chơi hết một ván thì được kinh nghiệm, dù chơi một mình hay trong phòng. Bỏ ván giữa chừng và màn hướng dẫn thì không.

| Nguồn | Kinh nghiệm |
|---|---|
| Thời gian chơi | 15 mỗi phút, tính tối đa 5 phút một ván |
| Hạ mục tiêu, robot hoặc người | 1 mỗi lần, tối đa 30 một ván |
| Qua một đợt Sinh Tồn | 5 mỗi đợt, tối đa 10 đợt một ván |
| Thắng trận trong phòng | 10 |
| Xong một nhiệm vụ | 50 |

Các ván cho tối đa 200 một ngày; nhiệm vụ tính riêng. Lên cấp 2 cần 100, mỗi cấp sau cần thêm 50, cao nhất là cấp 20. Làm đủ cả ván lẫn nhiệm vụ mỗi ngày thì mất khoảng 30 ngày để tới cấp 20.

Mỗi ngày có ba nhiệm vụ thuộc ba loại khác nhau, đổi lúc nửa đêm theo giờ trên máy. Mọi người đều có cùng ba nhiệm vụ trong một ngày. Những nhiệm vụ chỉ làm được khi chơi một mình thì ghi rõ điều đó.

Lên cấp chỉ đổi danh hiệu và màu khung ảnh: Tân Binh (cấp 2), Xạ Thủ (5), Thợ Săn (10), Siêu Sao (15), Huyền Thoại (20). Không có súng hay sức mạnh nào phải mở khóa, vì số liệu nằm trên máy người chơi và sửa được. Cấp độ không gửi lên mạng, người khác trong phòng không thấy.

Số trên nằm trong `ProgressionSettings.asset`.

## Chưa có trong bản này

Phần thưởng có giá trị, vì cần máy chủ xác nhận kết quả. Độ khó mới được thử bằng test tự động, chưa có người chơi thật.
