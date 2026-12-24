# Nhà chính và điều kiện chiến thắng

Theo đặc tả thiết kế v3, mục 3, 7 và 9. Gameplay hiện hành không còn phân hệ thành tựu.

Các số liệu bên dưới dùng giá trị mặc định trong [GameConfig.asset](../../Assets/Settings/GameConfig.asset). Nhà chính đọc mục tiêu và thời hạn từ cùng bộ thông số mà game dùng để xét thắng thua.

## Trạng thái ván mới

- Bắt đầu **ngày 1 lúc 07:00**, tốc độ **×1**.
- Ví có **100 $**; kho, bốn chuồng và ao đều trống.
- Các ô đất đều chưa xới.
- Có một đơn hàng đầu tiên, theo luật chợ và đơn hàng.

## Nhà chính

- Hiển thị tổng quan cây trồng, đàn vật nuôi, số dư ví, mục tiêu tiền và số ngày còn lại.
- Cho chọn tốc độ **×1, ×2, ×5**; xem thời gian.
- Chuyển yêu cầu [lưu ván](save-load.md) cho phân hệ Lưu trữ. Người chơi chỉ tải ván từ menu bắt đầu. Bộ phận xét thắng thua cung cấp trạng thái ván khi lưu và đánh giá lại kết quả sau khi tải.
- Hướng dẫn sử dụng và thông tin nhà phát triển thuộc phần cài đặt.
- Đồng hồ vẫn chạy khi mở nhà chính hoặc cài đặt; tạm ngừng cập nhật trong lúc lưu.

## Thắng và thua

- Thắng ngay khi số dư hiện tại trong ví đạt ít nhất **100.000 $** trong thời hạn **365 ngày game**.
- Nếu chưa thắng thì thất bại lúc **00:00 ngày 366**, trước các nghiệp vụ của ngày mới.
- Kết quả ván gồm đang chơi (`Playing`), thắng (`Won`) và thua (`Lost`).
- Khi ván kết thúc: dừng đồng hồ, hủy lượt minigame đang chơi và chặn thao tác gameplay tiếp theo.
- Chặn lưu sau khi ván kết thúc. Chỉ tải bản lưu có trạng thái `Playing`. Sau khi khôi phục đồng hồ và ví, game xét lại điều kiện thắng theo mục tiêu hiện hành.
- Sau khi tải, đánh giá lại trạng thái ván theo số dư, thời gian và kết quả đã khôi phục.
- Mục tiêu tiền là thông số có thể đánh giá lại khi cân bằng game.
