# Code dùng chung cho prototype

Thư mục này chỉ phục vụ các bản thử trong `Assets/Prototypes`.

- `Model`: bản riêng của trồng trọt, kho và đồng hồ để các demo tiếp tục chạy độc lập với Scripts chính.
- `Compatibility`: constructor, thuộc tính và mã vật phẩm dạng chuỗi của các giao diện demo cũ.
- `Economy`, `Shop`: ví và chợ của prototype, giữ hành vi thử nghiệm cũ.

Toàn bộ prototype được biên dịch trong assembly `SecondSpring.Prototypes`. Assembly này không tham chiếu Scripts chính và không được tự động tham chiếu bởi Scripts chính. Các công cụ dựng scene nằm trong hai assembly chỉ dành cho Editor.

Các file trong `Model` là bản sao độc lập tại thời điểm tách prototype, không tự đồng bộ theo Model chính. Chỉ cập nhật chúng khi cần sửa demo. Code sản phẩm tiếp tục được viết trong `Assets/Scripts`; API tương thích cũ chỉ được giữ phía prototype.

Khi thay assembly, các scene prototype vẫn giữ GUID script, tên lớp và dữ liệu đã dựng. Không dùng script prototype cho scene chính.
