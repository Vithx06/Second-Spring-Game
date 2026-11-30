# Lưu và tải

Theo đặc tả thiết kế v3, mục 9.

## Thao tác

- Có **một ô lưu**, dùng định dạng **JSON**.
- Lưu thủ công tại nhà chính; xác nhận khi ghi đè bản lưu.
- Tải từ menu hoặc nhà chính.
- Chặn lưu giữa minigame và sau khi ván kết thúc.
- Tạm ngừng cập nhật trong lúc thu thập dữ liệu và lưu.
- Không tính thời gian ngoài game vào tiến trình ván.

## Dữ liệu cần giữ

- **Đất và cây:** trạng thái ô, thời gian xới, tàn dư, loại và giai đoạn cây, số lần tưới, phạt hạn, phân bón, bộ đếm tăng trưởng, thời gian đã chín và sản lượng nguyên đã chốt của lứa hiện tại.
- **Đàn:** loại chuồng, ngày đã cho ăn (`FedDay`), sản phẩm còn tại chuồng, ID, tuổi, tiến độ trưởng thành và tiến độ sản xuất của từng con.
- **Kho, ví và đồng hồ:** số lượng từng loại vật phẩm, số dư, ngày, giờ, phần thời gian lẻ và tốc độ.
- **Minigame:** lời mời hiện tại và phần thưởng chưa nhận.
- **Đơn hàng và kết quả ván:** ngày, mặt hàng, tiền thưởng, trạng thái hoàn thành đơn và trạng thái ván.

## Ghi và khôi phục an toàn

- Ghi tệp tạm trước khi thay bản lưu chính.
- Khi tải, kiểm tra dữ liệu trước khi phục hồi; nếu lỗi giữa chừng thì hoàn nguyên.
- Khôi phục trạng thái im lặng, tránh phát lại giao dịch, kết toán ngày hoặc tặng lại thưởng.
- Khôi phục tốc độ và đồng bộ ID để vật nuôi mua sau có ID mới.
- Đánh giá lại kết quả ván sau khôi phục.
- Nếu tải thất bại và không thể phục hồi ván cũ, giữ game dừng và thông báo để người chơi tải lại một bản lưu hợp lệ.

## Thông báo khi thất bại

- Phân biệt rõ chưa có bản lưu, bản lưu hỏng, không đọc/ghi được và chưa được phép lưu ở trạng thái hiện tại.
- Bản lưu hỏng không được hiển thị như chưa có bản lưu. Kiểm tra thông tin ô lưu cũng phải báo lỗi nếu dữ liệu hỏng hoặc không đọc được.
- Lệnh lưu/tải thất bại phải giữ nguyên ván đang chơi khi có thể hoàn nguyên; lỗi ghi không được làm mất bản lưu cũ.

## Trường hợp cần giữ đúng

- Cây đã chốt sản lượng 5 khi kho chỉ còn 4 chỗ: sau tải vẫn cần đủ 5 chỗ mới thu được. Không làm tròn lại.
- Tải lúc 10:00: chuồng gà chưa ăn được cho ăn ngay; chuồng đã ăn trong ngày bị từ chối và không trừ thức ăn.
- Bò đã tích một ngày sản xuất trước khi lưu phải giữ ngày đó để tiếp tục chu kỳ.
- Đơn đã giao vẫn hoàn thành sau tải, không nhận tiền lần hai.
- Phần thưởng minigame đã nhận không xuất hiện lại; phần chưa nhận vẫn được giữ.
