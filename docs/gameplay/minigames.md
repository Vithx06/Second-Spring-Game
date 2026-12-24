# Minigame

Theo đặc tả thiết kế v3, mục 8. Hai minigame hiện hành là **cắt cỏ** và **đập chuột**.

## Lời mời và thời gian

- Mời cắt cỏ lúc **06:00**, mời đập chuột lúc **18:00** theo giờ game. Theo cấu hình mặc định, ván bắt đầu lúc 07:00 ngày 1 nên lượt đập chuột đầu tiên diễn ra vào tối ngày 1 và lượt cắt cỏ đầu tiên vào sáng ngày 2. Nếu chọn giờ bắt đầu là 06:00 hoặc 18:00, lời mời tương ứng xuất hiện ngay khi bắt đầu ván.
- Mỗi lời mời tồn tại **1 giờ game**; người chơi có thể nhận hoặc từ chối. Hết hạn thì lời mời biến mất.
- Không chạy hai lượt đồng thời. Trong lượt chơi không phát lời mời mới.
- Mỗi lượt có tối đa **30 giây thực** và bắt đầu với **3 mạng**.
- Đủ mục tiêu thì thắng ngay. Hết mạng hoặc hết giờ khi chưa đạt mục tiêu thì thua.
- Đồng hồ nông trại vẫn chạy trong lượt chơi. Tốc độ ×1, ×2, ×5 không thay đổi 30 giây thực của minigame.
- Khi ván nông trại kết thúc, hủy lượt minigame đang chơi.

## Cắt cỏ

- Bàn chơi **10 × 10**, gồm **90 ô cỏ và 10 ô đá**.
- Rê chuột để cắt cỏ, tính cả các ô trên đường rê để không bỏ qua khi di chuyển nhanh.
- Chạm đá mất **1 mạng mỗi lần tiếp xúc**.
- Cắt ít nhất **72 ô cỏ** thì thắng ngay.
- Thắng nhận **3 đơn vị cùng một loại thức ăn ngẫu nhiên**: thức ăn gia cầm, gia súc hoặc cá.

## Đập chuột

- Bàn chơi có **9 ô (3 × 3)**; người chơi bấm mục tiêu để đập.
- Mục tiêu xuất hiện **mỗi giây**, tồn tại **0,5 giây**.
- Bỏ lỡ chuột mất **1 mạng**. Bấm ô trống không mất mạng.
- Đập trúng **20 con** thì thắng ngay.
- Thắng nhận **3 đơn vị cùng một loại phân ngẫu nhiên**: phân tăng năng suất hoặc phân chín nhanh. Giữ tỷ lệ 50/50 của luật cũ.

## Nhận thưởng

- Thua không mất tiền hoặc vật phẩm và không nhận thưởng.
- Phần thưởng chưa nhận được giữ và cộng dồn theo loại.
- Được nhận một phần theo chỗ còn lại trong kho; phần dư tiếp tục chờ nhận.
- Ví dụ kho có 49 thức ăn cá, đang chờ 3: nhận được 1, kho thành 50 và còn chờ 2.
- Lời mời hiện tại và phần thưởng chưa nhận được giữ qua lưu/tải. Không tặng lại thưởng đã nhận khi tải ván.
- Khi tải, game tính riêng số lượt cắt cỏ và đập chuột có thể đã diễn ra đến giờ lưu. Lời mời vẫn đang hiển thị chưa thể sinh thưởng.
- Mỗi lượt thắng cho 3 đơn vị cùng loại. Với từng loại vật phẩm chờ nhận, chia số lượng cho 3 và làm tròn lên để tính số lượt thắng tối thiểu. Cộng số lượt theo từng trò rồi đối chiếu với lịch mời.
- Ví dụ lúc 06:00 ngày 2, nếu lời mời cắt cỏ vẫn còn thì chỉ có thể có tối đa 3 đơn vị của một loại phân từ tối ngày 1. Chưa thể có thức ăn chờ nhận.

Xem thêm kho, thời gian và lưu và tải.
