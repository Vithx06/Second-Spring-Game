# Art

Thư mục `Assets/Art` chứa tài nguyên hình ảnh dùng cho scene chính của Second Spring, gồm ảnh nền, công trình, cây trồng, vật nuôi, vật phẩm và hiệu ứng chuyển động. Tài nguyên được chia theo mục đích sử dụng để thuận tiện tìm kiếm và bổ sung.

## Cấu trúc thư mục

- `Animals/`: vật nuôi, cá và các trạng thái chuồng.
- `Backgrounds/`: nền nông trại và các biến thể theo thời điểm trong ngày.
- `Buildings/`: nhà chính, nhà kho, chợ, xưởng, chuồng và cối xay.
- `Decoration/`: cây cảnh, mây, cổng và các chi tiết trang trí bản đồ.
- `Effects/`: sprite sheet cho các hiệu ứng chuyển động trong cảnh.
- `Items/`: giống cây, nông sản, sản phẩm vật nuôi, thức ăn và tiền.
- `Minigames/`: hình ảnh dùng cho các trò chơi nhỏ.
- `Plants/`: trạng thái ô đất và các giai đoạn phát triển của cây trồng.
- `Water/`: hình ảnh mặt nước, ao và các hiệu ứng liên quan.

`asset-index.json` ghi thông tin nguồn ảnh, kích thước và tên sprite của một số tài nguyên. Danh sách này được lập từ các đợt dựng trước và có thể chưa phản ánh đầy đủ các thay đổi mới.

## Sử dụng trong Unity

Scene chính nằm tại `Assets/Scenes/MainFarm.unity`. Ảnh được dùng dưới dạng sprite riêng hoặc sprite sheet chứa nhiều khung hình. Với sprite sheet đã được cắt, mở rộng asset trong cửa sổ Project để chọn từng sprite; xem cấu hình chi tiết trong Inspector và Sprite Editor.

Mỗi tài nguyên có file `.meta` lưu GUID và cấu hình import. Khi đổi tên hoặc di chuyển, thực hiện trong cửa sổ Project của Unity; nếu thao tác ngoài Unity, cần chuyển cả tài nguyên và file `.meta` tương ứng để giữ tham chiếu trong scene.

## Bổ sung tài nguyên

Đặt ảnh mới vào nhóm phù hợp, dùng tên mô tả rõ nội dung. Với ảnh có nhiều trạng thái hoặc khung chuyển động, giữ cách đặt tên, kích thước khung hình và pivot nhất quán để dễ sử dụng trong scene.

Kiểm tra độ trong suốt, cách cắt sprite, kích thước hiển thị và thứ tự lớp khi ghép ảnh. Cập nhật `asset-index.json` khi bổ sung hoặc thay thế tài nguyên có trong danh sách.

Tài nguyên riêng của các bản thử nằm trong `Assets/Prototypes`, cùng với từng prototype.
