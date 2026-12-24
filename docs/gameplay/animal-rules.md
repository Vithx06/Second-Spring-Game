# Luật chăn nuôi — Vinh

Theo đặc tả thiết kế v3, mục 4. Xem thêm bảng giá và thời gian chung.

## Loài và sinh trưởng

| Loài | Ngày nuôi đủ để trưởng thành | Tuổi tối đa | Sản phẩm định kỳ khi trưởng thành | Thu một con trưởng thành |
|---|---:|---:|---|---|
| Gà | 5 | 18 ngày | 1 trứng/con/ngày đủ ăn | 2 thịt gà |
| Vịt | 6 | 22 ngày | 1 trứng/con/2 ngày đủ ăn | 2 thịt vịt |
| Lợn | 7 | 20 ngày | — | 3 thịt lợn |
| Bò | 9 | 35 ngày | 2 sữa/con/2 ngày đủ ăn | 3 thịt bò |
| Cá | 6 | 15 ngày | — | 2 đơn vị thịt cá |

- Có đúng hai giai đoạn: con non và trưởng thành. Có năm loại vật nuôi, mỗi loại một giống; cá được gộp thành một loại.
- Người chơi mua con non về nuôi; không có sinh sản, bệnh tật hoặc chết đói.
- Con non mới mua có tuổi khởi điểm là **0 ngày**. Tuổi tăng **+1** sau mỗi lần kết toán qua ngày (`00:00`), kể cả ngày không cho ăn; tiến độ trưởng thành chỉ tăng khi chuồng hoặc ao được cho ăn hợp lệ. Số ngày trong bảng là số ngày nuôi đủ ăn cần tích lũy.
- Ngay sau khi tăng tuổi, vật nuôi có `Tuổi >= Tuổi tối đa` sẽ **chết già** dù còn non hay đã trưởng thành. Con đó rời chuồng hoặc ao, không cho thịt và không tạo thêm trứng hay sữa trong lần cập nhật này. Sản phẩm đã tích vẫn thu được kể cả khi chuồng trống.
- Mỗi cá thể có ID riêng, loại, tuổi, giai đoạn, tiến độ trưởng thành và tiến độ sản xuất tương ứng.
- Không quản lý giới tính, sức khỏe, tâm trạng hoặc thanh đói riêng.

## Chuồng và ao

- Gà, vịt, lợn, bò mỗi loại có chuồng riêng. Cá nuôi trong ao. Mỗi công trình dùng `AnimalType` để xác định loài, nên đổi tiêu đề hiển thị vẫn giữ đúng đàn.
- Mỗi chuồng hoặc ao chứa tối đa **20 con**, tính cả con non và trưởng thành.
- Dịch vụ mua con giống tính tổng tiền theo đơn giá và số lượng do chợ gửi. Chỉ khi đủ tiền và đủ chỗ cho cả lượt mua, con non mới được đưa trực tiếp vào đúng chuồng hoặc ao, không qua kho.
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

- Sau khi kiểm tra tuổi thọ, chỉ những con còn sống và được ăn đủ mới tăng tiến độ. Con non ở đầu ngày chỉ tăng trưởng. Con đã trưởng thành từ đầu ngày mới tích ngày sản xuất.
- Nếu được cho ăn mỗi ngày từ lúc mua, gà cho trứng đầu tiên vào cuối ngày nuôi thứ 6, vịt vào cuối ngày thứ 8 và bò cho 2 sữa đầu tiên vào cuối ngày thứ 11.
- Bỏ ăn tạm dừng tiến độ trưởng thành và sản xuất; giữ tiến độ đã tích để tiếp tục khi được ăn lại.
- Ví dụ bò đã trưởng thành ăn ngày 1, nghỉ ngày 2, ăn ngày 3: cuối ngày 3 đủ hai ngày ăn để tạo 2 sữa.
- Trứng và sữa tích tại chuồng không giới hạn, vẫn còn ngay cả khi đàn đã được thu hết.

Ví dụ, một con gà trưởng thành 17 ngày tuổi được ăn đủ, trong chuồng còn 3 trứng. Lúc 00:00, gà đủ 18 ngày tuổi và chết già. Chuồng vẫn còn 3 trứng, không có quả thứ tư và kho không nhận thịt gà.

## Thu sản phẩm

- Người chơi chủ động thu trứng hoặc sữa vào kho dùng chung.
- Nếu kho chỉ nhận được một phần, thu phần đó và giữ phần còn lại tại chuồng.
- Với mọi loài, kể cả cá, chỉ con trưởng thành còn sống mới được thu hoạch lấy thịt. Người chơi chọn một con theo mã hoặc tất cả các con đủ điều kiện trong chuồng hoặc ao đang xem.
- Nếu mã không thuộc chuồng hoặc ao đó, con đã chọn không đủ điều kiện hoặc không có con nào để thu, đàn và kho giữ nguyên.
- Phải nhập đủ toàn bộ sản lượng của lượt thu vào kho mới loại các con tương ứng khỏi đàn. Kho thiếu chỗ thì cả đàn và kho giữ nguyên.
- Ví dụ thu 1 bò cho 3 thịt bò. Nếu kho chỉ còn 2 chỗ, người chơi giữ nguyên bò và kho không nhận thêm thịt.
- Mỗi cá trưởng thành cho 2 đơn vị thịt cá, bán với giá 60 $/đơn vị. Khi thu tất cả, hệ thống chỉ lấy cá trưởng thành còn sống và giữ cá non trong ao. Minigame hiện hành là cắt cỏ và đập chuột.
- Không bán động vật sống; bán sản phẩm sau khi đã đưa vào kho.
