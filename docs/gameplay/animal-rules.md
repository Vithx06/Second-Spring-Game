# Luật chăn nuôi — Vinh

Theo đặc tả thiết kế v3, mục 4. Xem thêm bảng giá và thời gian chung.

## Loài và sinh trưởng

| Loài | Ngày nuôi đủ để trưởng thành | Tuổi tối đa | Sản phẩm định kỳ khi trưởng thành | Thu một con trưởng thành |
|---|---:|---:|---|---|
| Gà | 3 | 18 ngày | 1 trứng/con/ngày đủ ăn | 2 thịt gà |
| Vịt | 4 | 22 ngày | 1 trứng/con/2 ngày đủ ăn | 3 thịt vịt |
| Lợn | 5 | 20 ngày | — | 6 thịt lợn |
| Bò | 7 | 35 ngày | 2 sữa/con/2 ngày đủ ăn | 8 thịt bò |
| Cá | 4 | 15 ngày | — | 1 đơn vị cá |

- Có đúng hai giai đoạn: con non và trưởng thành. Có năm loại vật nuôi, mỗi loại một giống; cá được gộp thành một loại.
- Người chơi mua con non về nuôi; không có sinh sản, bệnh tật hoặc chết đói.
- Con non mới mua có tuổi khởi điểm là **0 ngày**. Tuổi tăng **+1** sau mỗi lần kết toán qua ngày (`00:00`), kể cả ngày không cho ăn; tiến độ trưởng thành chỉ tăng khi chuồng hoặc ao được cho ăn hợp lệ. Số ngày trong bảng là số ngày nuôi đủ ăn cần tích lũy.
- Khi kết toán qua ngày mà `Tuổi >= Tuổi tối đa`, cá thể **chết già** và bị loại khỏi chuồng hoặc ao, không tạo thịt hay cá. Trứng và sữa đã tích sẵn tại chuồng vẫn giữ nguyên.
- Mỗi cá thể có ID riêng, loại, tuổi, giai đoạn, tiến độ trưởng thành và tiến độ sản xuất tương ứng.
- Không quản lý giới tính, sức khỏe, tâm trạng hoặc thanh đói riêng.

## Chuồng và ao

- Gà, vịt, lợn, bò mỗi loại có chuồng riêng; cá nuôi trong ao.
- Mỗi chuồng hoặc ao chứa tối đa **20 con**, tính cả con non và trưởng thành.
- Động vật mua về được đưa trực tiếp vào đúng chuồng hoặc ao, không đưa vào kho.
- Mua phải đủ tiền và đủ chỗ cho toàn bộ số con yêu cầu; xem chợ.

## Cho ăn theo lịch cố định

| Công trình | Giờ bắt đầu | Hạn cuối |
|---|---|---|
| Chuồng gà | 07:00 | Trước 00:00 ngày sau |
| Chuồng vịt | 09:00 | Trước 00:00 ngày sau |
| Chuồng lợn | 11:00 | Trước 00:00 ngày sau |
| Chuồng bò | 14:00 | Trước 00:00 ngày sau |
| Ao cá | 17:00 | Trước 00:00 ngày sau |

- Đến giờ bắt đầu, biểu tượng cần cho ăn hiện ngay phía trên công trình. Người chơi chủ động nhấn cho ăn trong khung giờ hợp lệ.
- Cho ăn đồng loạt cả chuồng hoặc ao, tối đa một lần/ngày; chuồng trống không cần cho ăn.
- Lượng thức ăn cần dùng = **làm tròn lên (số con lúc bấm cho ăn / 5)**.
- Hệ thống tự trừ thức ăn trong kho; nếu không đủ thì không thực hiện.
- Con mua thêm sau bữa ăn được hưởng trạng thái đã ăn của chuồng trong ngày đó, không trừ thêm thức ăn.
- Ví dụ cho 5 gà ăn hết 1 thức ăn, sau đó mua thêm 5 gà trong ngày: cả 10 con được tính ngày nuôi đó.
- Ngày và giờ cho ăn phải lấy từ đồng hồ chung, kể cả ngay sau tải ván. Chuồng đã ăn trong ngày không được ăn lần hai.

| Số con lúc cho ăn | Đơn vị thức ăn/ngày |
|---|---:|
| 1–5 | 1 |
| 6–10 | 2 |
| 11–15 | 3 |
| 16–20 | 4 |

Gà và vịt dùng thức ăn gia cầm; lợn và bò dùng thức ăn gia súc; cá dùng thức ăn cho cá.

## Kết toán ngày và sản xuất

- Khi kết toán ngày, con còn non ở đầu lần cập nhật chỉ tăng trưởng; con đã trưởng thành ở đầu lần cập nhật mới tích ngày sản xuất.
- Gà đủ ba ngày nuôi thì trưởng thành cuối ngày nuôi thứ 3; quả trứng đầu xuất hiện cuối ngày nuôi thứ 4 nếu ngày đó được ăn.
- Bỏ ăn tạm dừng tiến độ trưởng thành và sản xuất; giữ tiến độ đã tích để tiếp tục khi được ăn lại.
- Ví dụ bò đã trưởng thành ăn ngày 1, nghỉ ngày 2, ăn ngày 3: cuối ngày 3 đủ hai ngày ăn để tạo 2 sữa.
- Trứng và sữa tích tại chuồng không giới hạn, vẫn còn ngay cả khi đàn đã được thu hết.

## Thu sản phẩm

- Người chơi chủ động thu trứng hoặc sữa vào kho dùng chung.
- Nếu kho chỉ nhận được một phần, thu phần đó và giữ phần còn lại tại chuồng.
- Lấy thịt hoặc thu cá chỉ áp dụng cho con trưởng thành. Với bò, người chơi chọn từng con trưởng thành hoặc thu hết bò trưởng thành. Với các loài khác, người chơi chọn số lượng; hệ thống chọn con trưởng thành theo **ID tăng dần**.
- Phải nhập đủ toàn bộ sản lượng của lượt thu vào kho mới loại các con tương ứng khỏi đàn. Kho thiếu chỗ thì cả đàn và kho giữ nguyên.
- Ví dụ thu 1 bò cho 8 thịt bò khi kho chỉ còn 7 chỗ: không mất bò và không thêm thịt.
- Cá được thu trực tiếp theo số lượng; minigame hiện hành là cắt cỏ và đập chuột.
- Không bán động vật sống; bán sản phẩm sau khi đã đưa vào kho.
