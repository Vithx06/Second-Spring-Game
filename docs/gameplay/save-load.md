# Lưu và tải

Theo đặc tả thiết kế v3, mục 9.

## Thao tác

- Có **một ô lưu**, dùng định dạng **JSON**.
- Lưu thủ công tại nhà chính; xác nhận khi ghi đè bản lưu.
- Tải từ menu hoặc nhà chính.
- Chặn lưu giữa minigame và sau khi ván kết thúc.
- Tạm ngừng cập nhật trong lúc thu thập dữ liệu và lưu.
- Không tính thời gian ngoài game vào tiến trình ván.

## Phân chia trách nhiệm

Mỗi phân hệ cung cấp trạng thái của mình khi lưu và nhận lại phần tương ứng khi tải. Lưu trữ tập hợp các phần này vào một bản lưu chung. [Mục 9 của đặc tả lớp](../design/class-specification-v3.md#phân-hệ-định-nghĩa-trạng-thái) liệt kê kiểu dữ liệu của từng phân hệ.

Nhà chính chuyển yêu cầu lưu hoặc tải cho Lưu trữ. Lưu trữ kiểm tra trạng thái ván trước khi lưu và yêu cầu bộ phận xét thắng thua đánh giá lại kết quả sau khi tải.

## Dữ liệu cần giữ

- **Đất và cây:** trạng thái ô, thời gian xới, tàn dư, loại và giai đoạn cây, số lần tưới, phạt hạn, phân bón, bộ đếm tăng trưởng, thời gian đã chín và sản lượng nguyên đã chốt của lứa hiện tại.
- `CropSaveData.HarvestCount` lưu số lần đã hái thành công của từng cây tái sinh. Cây còn sống có từ 0 đến 2 lượt đã hái. Sau lần thứ 3, ô còn bã thân. Bản lưu phiên bản 1 trước khi có trường này vẫn tải được và bắt đầu đếm từ 0.
- **Đàn:** loại chuồng, ngày đã cho ăn (`FedDay`), sản phẩm chưa thu kể cả khi chuồng trống, ID, tuổi và tiến độ trưởng thành của từng con còn sống. Con cho sản phẩm định kỳ lưu thêm tiến độ sản xuất. Tuổi thọ lấy từ cấu hình loài nên không cần lưu cờ chết già.
- **Kho, ví và đồng hồ:** số lượng từng loại vật phẩm, số dư, ngày, giờ, phần thời gian lẻ và tốc độ.
- **Minigame:** lời mời hiện tại và phần thưởng chưa nhận.
- **Đơn hàng và kết quả ván:** ngày, mặt hàng, tiền thưởng, trạng thái hoàn thành đơn và trạng thái ván.

## Ghi và khôi phục an toàn

- Ghi tệp tạm trước khi thay bản lưu chính.
- Khi tải, kiểm tra dữ liệu trước khi phục hồi; nếu lỗi giữa chừng thì hoàn nguyên.
- Khôi phục trạng thái im lặng, tránh phát lại giao dịch, kết toán ngày hoặc tặng lại thưởng.
- Khôi phục tốc độ và đồng bộ ID để vật nuôi mua sau có ID mới.
- Đánh giá lại kết quả ván sau khôi phục.

## Trường hợp cần giữ đúng

- Cây đã chốt sản lượng 5 khi kho chỉ còn 4 chỗ: sau tải vẫn cần đủ 5 chỗ mới thu được. Không làm tròn lại.
- Tải lúc 10:00: chuồng gà chưa ăn được cho ăn ngay; chuồng đã ăn trong ngày bị từ chối và không trừ thức ăn.
- Bò đã tích một ngày sản xuất trước khi lưu phải giữ ngày đó để tiếp tục chu kỳ nếu còn trong tuổi thọ.
- Gà 17 ngày tuổi vẫn ở tuổi 17 sau khi tải. Đến 00:00 tiếp theo, gà đủ 18 ngày và rời đàn. Lưu rồi tải lại chuồng trống vẫn giữ số trứng chưa thu và không khôi phục con đã chết.
- Đơn đã giao vẫn hoàn thành sau tải, không nhận tiền lần hai.
- Phần thưởng minigame đã nhận không xuất hiện lại; phần chưa nhận vẫn được giữ.
