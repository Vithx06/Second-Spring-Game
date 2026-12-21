# Thời gian

Theo đặc tả thiết kế v3, mục 3, 7–9.

## Đồng hồ chung

- Bắt đầu ở **ngày 1, lúc 07:00**, tốc độ **×1**.
- Chỉ có một `GameClock` dùng chung cho tất cả phân hệ; phát thông báo thời gian qua Observer.
- Hiển thị số ngày hiện tại và đồng hồ kim quay; thời lượng dùng ngày, giờ, phút game.
- Ở tốc độ ×1: **5 phút thực = 1 ngày game; 12,5 giây thực = 1 giờ game**.
- Chọn tốc độ tại nhà chính:

| Tốc độ | Thời gian thực cho một ngày game đầy đủ |
|---|---:|
| ×1 | 300 giây |
| ×2 | 150 giây |
| ×5 | 60 giây |

- Đồng hồ vẫn chạy khi mở kho, chợ, chuồng, nhà chính, cài đặt và khi chơi minigame.
- Không có thao tác Pause, nghỉ ngơi hoặc tua ngày. Chỉnh tốc độ chỉ thay đổi tốc độ trôi của thời gian nông trại.
- Minigame dùng thời gian thực riêng; mỗi lượt tối đa 30 giây thực ở mọi tốc độ.

## Cập nhật theo mốc

- Thời gian game đã trôi dùng để cập nhật xới đất và sinh trưởng cây.
- Mốc giờ phục vụ lịch cho ăn và lời mời minigame.
- Qua ngày mới, kết toán ngày trước, kiểm tra hạn ván và đổi đơn hàng.
- Mỗi lần qua 00:00, tuổi từng con tăng một ngày dù bỏ ăn. Kiểm tra tuổi thọ trước khi tính tăng trưởng và sản lượng. Loại con chết già sau khi duyệt đàn, giữ nguyên trứng và sữa đã tích.
- Khi chạy nhanh, vẫn xử lý đủ và đúng thứ tự các mốc đã đi qua.
- Đến 00:00 ngày 366 nếu chưa thắng thì kết thúc ván trước nghiệp vụ ngày mới.

## Lưu, tải và thoát

- Lưu thủ công tại nhà chính; tạm ngừng cập nhật trong lúc thu thập trạng thái và lưu.
- Tải lại đúng ngày, giờ, phần thời gian lẻ và tốc độ đã lưu.
- Sau tải, lịch cho ăn dùng ngay thời gian đã khôi phục; không phát lại kết toán ngày đã xử lý.
- Thời gian không chạy sau khi thoát game.
- Chi tiết tại lưu và tải.

## Ánh sáng

Giữ quy tắc ánh sáng hiện có:

| Giai đoạn | Giờ game | Hiệu ứng |
|---|---|---|
| Bình minh | 05:00–07:00 | Sáng dần |
| Ban ngày | 07:00–17:00 | Ánh sáng bình thường |
| Hoàng hôn | 17:00–19:00 | Tối dần |
| Ban đêm | 19:00–05:00 | Tông màu tối |

Dùng cùng một bộ asset; chuyển ánh sáng 2D dần theo giờ.

## Giới hạn lượt chơi

- Giới hạn **365 ngày game**.
- Thắng ngay khi số dư ví đạt ít nhất **100.000 $** trong hạn.
- Nếu chưa thắng thì thất bại lúc **00:00 ngày 366**. Ván kết thúc sẽ dừng đồng hồ.
- Chi tiết tại nhà chính và điều kiện chiến thắng.
