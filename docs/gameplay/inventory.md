# Kho và ví tiền

Theo đặc tả thiết kế v3, mục 3 và 5.

## Kho dùng chung

- Trồng trọt, chăn nuôi, mua bán, giao đơn và nhận thưởng minigame dùng chung một kho.
- Ván mới có kho trống. Vật phẩm cùng loại được cộng dồn; khi số lượng về 0 thì loại đó không còn trong danh sách kho.
- Mỗi loại hạt giống, thức ăn hoặc phân bón chứa tối đa **50 đơn vị**.
- Mỗi loại nông sản hoặc sản phẩm động vật chứa tối đa **100 đơn vị**.
- Kho không giới hạn riêng số loại vật phẩm. Giới hạn trên áp dụng cho từng loại, không phải tổng số lượng của cả nhóm.
- Không làm thông báo hết hạn trong kho.
- Động vật sống nằm trong chuồng hoặc ao; tiền nằm trong ví và không chiếm chỗ kho.

## Nhận toàn bộ hoặc một phần

- Thu trứng, sữa và nhận thưởng minigame được nhận một phần theo chỗ còn lại của đúng loại vật phẩm. Phần chưa nhận vẫn ở chuồng hoặc danh sách thưởng chờ.
- Ví dụ kho có 98 trứng gà, chuồng còn 5: thu được 2, kho thành 100 và chuồng còn 3.
- Thu cây hoặc thịt (kể cả thịt cá) cần đủ chỗ cho **toàn bộ sản lượng của lượt thu**. Không đủ chỗ thì kho, cây và đàn giữ nguyên.
- Mua, bán và giao đơn phải hoàn tất toàn bộ số lượng yêu cầu. Giao dịch thất bại giữ nguyên tiền, hàng và đàn liên quan.
- Khi thu cây, kiểm tra chỗ theo sản lượng nguyên đã chốt của lứa; bấm lại hay tải ván không được làm tròn lại.

## Ví tiền

- Vốn ban đầu trong ví dùng chung lấy từ [GameConfig.asset](../../Assets/Settings/GameConfig.asset), mặc định **100 $**.
- Mua hàng hoặc con giống trừ tiền; bán hàng và giao đơn cộng tiền sau khi giao dịch thành công.
- Không đủ tiền thì từ chối toàn bộ yêu cầu mua.
- Mục tiêu chiến thắng dùng số dư hiện có, không dùng tổng tiền từng kiếm được. Xem nhà chính và kết quả ván.

Xem thêm chợ và đơn hàng, luật trồng trọt, luật chăn nuôi và minigame.
