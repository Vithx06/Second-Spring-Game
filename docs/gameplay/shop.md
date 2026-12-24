# Chợ và đơn hàng

Theo đặc tả thiết kế v3, mục 5, 6 và 10.

## Mua và bán

- Chợ dùng chung kho và ví với trồng trọt, chăn nuôi và các phân hệ còn lại.
- Người chơi chọn mặt hàng và số lượng; chỉ giao dịch theo chiều được hỗ trợ trong bảng giá.
- Vật phẩm mua vào kho. Con non mua vào đúng chuồng hoặc ao, không qua kho.
- Chợ tra [đơn giá con giống](animal-prices.md) theo loài rồi chuyển loài, số lượng và đơn giá cho dịch vụ mua con giống qua `IAnimalPurchaseService`. Người chơi cần đủ tiền và đủ chỗ cho toàn bộ số con yêu cầu.
- Mua vật phẩm cần đủ tiền và chỗ kho cho toàn bộ số lượng yêu cầu.
- Bán cần đủ hàng trong kho; bán sản phẩm, không bán vật nuôi sống.
- Nếu giao dịch thất bại, hoàn nguyên các thay đổi để tiền, kho và đàn giữ nguyên.
- Ví dụ mua 2 gà con hết **40 $**. Nếu chuồng chỉ còn 1 chỗ thì không trừ tiền và không thêm con nào.

## Danh mục giao dịch

- Có **29 loại vật phẩm**: 8 loại giống cây, 8 nông sản, 2 phân bón, 3 thức ăn và 8 sản phẩm động vật.
- Có **5 loại con giống**: gà, vịt, bò, lợn và cá.
- Giống cây, phân bón và thức ăn chỉ mua; nông sản chỉ bán.
- Sản phẩm chăn nuôi, kể cả thịt cá, chỉ được bán. Cá giống chỉ được mua.
- Giá cho mỗi đơn vị và quyền mua/bán xem bảng giá thực vật, bảng giá chăn nuôi.

## Đơn hàng hằng ngày

- Ván mới có một đơn đầu tiên. Mỗi ngày mới sinh **một đơn**.
- Chọn ngẫu nhiên một loại hàng được phép bán; đơn yêu cầu đúng **10 đơn vị cùng loại**.
- Giao đủ toàn bộ yêu cầu trong một lần, nhận **2 × 10 × giá bán lẻ** của loại hàng đó.
- Không giao một phần và không nhận tiền lần hai cho đơn đã hoàn thành.
- Qua ngày, đơn cũ hết hạn, không phạt; thay bằng đơn của ngày mới.
- Giao nông sản hoặc sản phẩm chăn nuôi có sẵn trong kho.
- Ví dụ giao 10 trứng gà thu từ chuồng nhận **200 $**.
- Không đủ hàng hoặc đơn đã giao thì từ chối yêu cầu, giữ nguyên hàng và tiền.

## Lưu và tải đơn

- Bản lưu phải có đủ ngày, mặt hàng, tiền thưởng và cờ hoàn thành `Completed`. Nếu thiếu cờ này, game từ chối tải để tránh mở lại đơn đã giao.
- Tải lại đúng đơn đã lưu, không sinh lại đơn và không trả thưởng lần nữa cho đơn đã giao.
- Khi ván đã kết thúc, chặn mua, bán và giao đơn theo luật kết thúc ván.
