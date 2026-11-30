# 1. Sơ đồ lớp tổng thể

Trang **Models Overview — Simplified** thể hiện các lớp, interface và kiểu dữ liệu chính. Trang **Models Overview — Full** mô tả thuộc tính, phương thức và enum. Chín phân hệ gồm trồng trọt, chăn nuôi, kho, tiền tệ, chợ, thời gian, minigame, nhà chính và điều kiện thắng thua, lưu/tải. Code hiện tại bổ sung các exception nghiệp vụ và phục hồi dùng chung; quy ước API hiện hành được ghi tại mục 12.

| Thành phần | Trách nhiệm |
| - | - |
| `FarmingService` và `AnimalService` | Điều phối thao tác trồng và nuôi. `FarmPlot`, `Crop`, `AnimalPen` và `Animal` giữ trạng thái của đối tượng đang chơi. |
| `Inventory` và `Wallet` | Quản lý số lượng vật phẩm và số dư dùng chung qua `IInventory`, `IWallet`. |
| `ShopFacade` và `AnimalPurchaseService` | Nhận lệnh giao dịch. Hàng thường vào kho, con non vào đúng chuồng hoặc ao. |
| `GameClock` và `MinigameManager` | Phát thời gian game, quản lý lời mời và lượt minigame. |
| `MainHouseFacade` và `WinConditionManager` | Tổng hợp dữ liệu để hiển thị và xác định kết quả ván. |
| `SaveManager` và `JsonSaveRepository` | Chụp, kiểm tra, ghi và khôi phục trạng thái toàn ván. |

**Ví dụ mua hai gà con.** Giao diện gọi `ShopFacade.BuyAnimal(Chicken, 2)`. `AnimalPurchaseService` tra giá ở `ShopCatalog`, kiểm tra ví và hai chỗ trong chuồng qua `AnimalPenRegistry`. Creator tạo hai cá thể có ID riêng dùng chung `AnimalDefinition` của gà. Khi giao dịch thành công, ví giảm 40 $ và chuồng tăng hai con. Nếu chỉ còn một chỗ, cả tiền và đàn đều giữ nguyên.

# 2. Sơ đồ lớp chi tiết và mẫu thiết kế

Trong một ô lớp, `−` là thành phần riêng tư, `+` là công khai, `#` cho phép lớp con truy cập, `{readOnly}` cho phép phía gọi đọc. Ví dụ, `AnimalPen` giữ danh sách `_animals`, cho đọc `AdultCount`, dùng `SelectAdults` để chọn con và `RemoveAdults` để loại chúng sau khi nhập sản phẩm thành công.

| Quan hệ | Ví dụ trên sơ đồ |
| - | - |
| Kế thừa · tam giác rỗng, nét liền | `RegrowingCrop` kế thừa `Crop`. |
| Thực thi · tam giác rỗng, nét đứt | `Inventory` thực thi `IInventory`. |
| Liên kết có hướng | `ShopFacade` giữ tham chiếu đến `IWallet`. |
| Phụ thuộc | `Minigame` nhận `MinigameInput`. Nhãn `«create»` chỉ việc tạo đối tượng. |
| Hợp thành · thoi đen | `AnimalPen` chứa `Animal`, `FarmPlot` giữ cây hiện tại. |
| Kết tập · thoi trắng | `ShopCatalog` tập hợp các `ShopOffer`. |

| Mẫu | Các lớp phối hợp |
| - | - |
| Factory Method | `ICropCreator` và `IAnimalCreator` có `CanCreate` và phương thức tạo. Các creator cụ thể tạo cây một lần, cây tái sinh, vật nuôi cho sản phẩm định kỳ hoặc vật nuôi chỉ thu khi trưởng thành. |
| Type Object | `CropDefinition` và `AnimalDefinition` giữ cấu hình chung của loại. Mỗi cây, con giữ trạng thái riêng. |
| Observer | `GameClock` thông báo cho các `IGameTimeListener`. Ví phát `BalanceChanged` sau giao dịch để xét thắng. |
| Facade | `ShopFacade` cung cấp thao tác chợ. `MainHouseFacade` cung cấp truy vấn tổng quan, tốc độ và lưu/tải. |
| Template Method | `Minigame` giữ quy trình và quản lý mạng, thời gian, kết thúc. Hai lớp con cài các bước chơi, xét kết quả và tạo thưởng. |

# 3. Khởi tạo ván và trồng trọt

- Ván mới bắt đầu ngày 1 lúc 07:00, tốc độ ×1, ví có **1.000 $**. Kho, bốn chuồng và ao đều trống. Mỗi vị trí trồng trên bản đồ ứng với một `FarmPlot` chưa xới và trồng được một cây thuộc bất kỳ giống nào trong tám giống.

- Cuốc là thao tác có sẵn. Xới đất hoặc dọn tàn dư mất **1 giờ game/ô**. Nhiều ô được xới đồng thời. Một ô đang xới chỉ có một lượt đang chạy.

- Đất sẵn sàng mới được gieo. Gieo thành công trừ **1 hạt đúng loại** và tạo cây qua creator. Gieo thất bại giữ nguyên hạt.

| Cây | Giai đoạn 1 | Giai đoạn 2 | Sản lượng gốc | Sau khi hái |
| - | -: | -: | -: | - |
| Lúa | 1 ngày | 1 ngày | 3 | Thu một lần |
| Ngô | 2 ngày | 2 ngày | 3 | Thu một lần |
| Mía | 2 ngày | 2 ngày | 3 | Thu một lần |
| Hoa hồng | 2 ngày | 2 ngày | 2 | Thu một lần |
| Hoa lan | 3 ngày | 3 ngày | 2 | Thu một lần |
| Dâu tây | 2 ngày | 2 ngày | 3 | Tái sinh 1 ngày |
| Táo | 4 ngày | 4 ngày | 4 | Tái sinh 2 ngày |
| Cam | 5 ngày | 5 ngày | 4 | Tái sinh 2 ngày |

## Nước và phân bón

- Bắt đầu mỗi giai đoạn, cây chờ tưới. Tưới lần đầu mới bắt đầu đếm thời gian phát triển. Lần 2–4 trong cùng giai đoạn giữ nguyên tốc độ. Lần thứ 5 làm cây chết.

- Hai mốc thiếu nước đều tính từ đầu lượt chờ. Sau 12 giờ mất 25% sản lượng gốc, sau 24 giờ vẫn thiếu nước thì cây chết. Tưới lại dừng và đặt lại bộ đếm thiếu nước. Phạt năng suất chỉ xảy ra một lần trong vòng đời và được giữ qua các lứa.

- Mỗi cây được bón một lần trong vòng đời, khi đang phát triển. Một lần bón tốn **1 đơn vị phân**. Phân năng suất cộng 50% trên sản lượng gốc. Có cả phân năng suất và phạt hạn thì còn 125% mức gốc.

- Phân chín nhanh giảm 25% toàn bộ thời gian phát triển còn lại đến **lần chín kế tiếp**, gồm phần còn lại của giai đoạn hiện tại và giai đoạn sau nếu có. Thời gian chờ tưới giữ nguyên. Ví dụ táo còn 2 ngày giai đoạn 1 và 4 ngày giai đoạn 2 thì lần lượt còn 1 ngày 12 giờ và 3 ngày. Sau khi hái, táo tái sinh theo mức gốc 2 ngày.

## Sản lượng của một lứa chín

1. Tính sản lượng sau khi áp dụng mọi hệ số lên sản lượng gốc.

2. **Làm tròn ngay, đúng một lần cho lứa đó**, trước kiểm tra kho hay thực hiện nghiệp vụ tiếp theo. Phần lẻ dưới 0,5 làm tròn xuống, trên 0,5 làm tròn lên, đúng 0,5 chọn ngẫu nhiên lên/xuống với tỷ lệ dự kiến 50/50.

3. Kiểm tra kho theo **số nguyên đã chốt**. Đủ chỗ thì nhập đủ sản lượng. Thiếu chỗ thì cây và kho giữ nguyên. Bấm lại hoặc tải lại ván phải dùng đúng kết quả cũ.

4. Sau khi thu, cây một lần để lại bã thân. Cây nhiều lứa ở lại trên ô, đặt lại bộ đếm tưới và thiếu nước, rồi chờ tưới để chạy một giai đoạn tái sinh. Lượt bón đã dùng và phạt hạn vẫn được giữ.

5. Cây chín đủ **2 ngày game** chưa thu thì thối, áp dụng cho cả tám giống. Cây chết để lại tàn dư, không tạo sản phẩm. Xới dọn để gieo lại.

**Ví dụ kho còn 4 chỗ.** Lúa có sản lượng 4,5. Nếu đã làm tròn thành 4 thì nhập 4 ngay. Nếu đã thành 5 thì chưa thu được. Lần sau vẫn cần đủ 5 chỗ, kể cả sau khi tải ván.

# 4. Chăn nuôi

`AnimalPenRegistry` quản lý chuồng theo `AnimalType`. `AnimalPurchaseService` mua con non. `AnimalService` đọc ngày và giờ từ `GameClock` dùng chung để kiểm tra `FeedPen`, kể cả ngay sau khi tải. Mỗi chuồng hoặc ao chứa tối đa 20 con.

| Loài | Bắt đầu cho ăn | Ngày nuôi đủ để trưởng thành | Sản phẩm định kỳ khi đã trưởng thành | Khi thu một con |
| - | -: | -: | - | - |
| Gà | 07:00 | 3 | 1 trứng/ngày đủ ăn | 2 thịt gà |
| Vịt | 09:00 | 4 | 1 trứng/2 ngày đủ ăn | 3 thịt vịt |
| Lợn | 11:00 | 5 | — | 6 thịt lợn |
| Bò | 14:00 | 7 | 2 sữa/2 ngày đủ ăn | 8 thịt bò |
| Cá | 17:00 | 4 | — | 1 đơn vị cá |

- Cho ăn cả đàn một lần trong ngày, từ giờ bắt đầu đến hết ngày. Lượng thức ăn bằng số con lúc bấm cho ăn chia 5, làm tròn lên. Gia cầm, gia súc và cá dùng ba loại thức ăn tương ứng.

- Con mua thêm sau bữa ăn được hưởng trạng thái `FedDay` của chuồng, không thu thêm thức ăn. Ví dụ đã cho 5 gà ăn rồi mua thêm 5 gà thì cả 10 con được tính ngày nuôi đó.

- Khi kết toán ngày, con còn non ở đầu lần cập nhật chỉ tăng trưởng. Con đã trưởng thành ở đầu lần cập nhật mới tích ngày sản xuất. Gà ăn đủ ba ngày thì trưởng thành cuối ngày nuôi thứ 3 và đẻ quả đầu cuối ngày nuôi thứ 4.

- Bỏ ăn tạm dừng tiến độ. Bò ăn ngày 1, nghỉ ngày 2, ăn ngày 3 thì cuối ngày 3 đủ chu kỳ cho 2 sữa nếu đã trưởng thành từ đầu chu kỳ. Vật nuôi không ốm, chết đói hay tự sinh sản.

- Trứng và sữa tích trong chuồng không giới hạn. Thu gom tối đa lượng kho còn chứa được. Sản phẩm còn lại vẫn ở chuồng kể cả khi đàn đã được thu hết.

- Khi lấy thịt hoặc cá, người chơi chọn số lượng. `SelectAdults` chọn các con trưởng thành theo **ID tăng dần**. Chỉ loại chúng khỏi đàn sau khi toàn bộ sản lượng đã nhập kho thành công. Người chơi bán sản phẩm, không bán vật nuôi sống.

# 5. Kho và ví tiền

- `ItemDefinition` mô tả vật phẩm, `ItemCatalog` thực thi `IItemCatalog` để tra theo `ItemType`. `Inventory` giữ số lượng theo loại. `GetItems()` trả các `ItemStack` để hiển thị. Khi số lượng về 0, xóa mục khỏi kho.

- Mỗi loại hạt, thức ăn hoặc phân chứa tối đa **50**. Mỗi loại nông sản hoặc sản phẩm động vật chứa tối đa **100**. Kho không giới hạn riêng số loại.

- Thu trứng/sữa và nhận thưởng minigame được nhận một phần. Ví dụ kho có 98 trứng, chuồng còn 5, thu xong kho có 100, chuồng còn 3. Khi thu cây, thịt hoặc cá phải đủ chỗ cho toàn bộ lượt. Mua, bán và giao đơn cũng phải hoàn tất trọn yêu cầu.

- `Wallet` thực thi `IWallet` qua `CanAfford`, `TrySpend`, `TryEarn`. Chỉ phát `BalanceChanged` sau giao dịch thành công.

# 6. Chợ và đơn hàng

- `ShopCatalog` giữ giá từng loại con giống. `ShopOffer` ghi giá mua, giá bán và quyền giao dịch của từng vật phẩm. `ShopFacade` kiểm tra mặt hàng, số lượng, ví và kho hoặc sức chứa chuồng. Nếu giao dịch lỗi thì hoàn nguyên các thay đổi liên quan.

- Ván mới có một đơn đầu tiên. Mỗi ngày mới sinh **một đơn**, chọn ngẫu nhiên một loại được phép bán, yêu cầu đúng **10 đơn vị cùng loại**. Giao trọn đơn một lần nhận **2 × 10 × giá bán lẻ**. Qua ngày, đơn cũ hết hạn và không phạt. Tải lại mở đúng đơn đã lưu.

- **Được giao hàng mua từ chợ.** Mua 10 trứng gà hết 80 $, giao đơn trứng gà nhận 100 $, ví tăng ròng 20 $. Kho chỉ cần nhận diện loại hàng và số lượng.

- Các lệnh giao dịch báo lỗi bằng exception cụ thể như thiếu hàng, thiếu tiền, đầy chuồng, kho đầy hoặc đơn đã giao. Giao dịch thành công hoàn tất lệnh, không trả mã kết quả.

# 7. Đồng hồ và nhà chính

- `GameClock` bắt đầu 07:00 ngày 1. Tốc độ ×1, ×2, ×5 tương ứng một ngày đầy đủ dài 300, 150 và 60 giây thực. Khi mở kho, chợ, nhà chính, cài đặt hoặc minigame, đồng hồ nông trại tiếp tục chạy.

- `OnTimeElapsed` truyền số giờ game đã trôi để cập nhật xới và sinh trưởng. `OnHourChanged` phục vụ lịch ăn và mời chơi. `OnDayChanged` kết toán ngày trước, kiểm tra hạn và đổi đơn. Khi chạy nhanh phải xử lý đủ các mốc đã đi qua.

- `MainHouseFacade.GetOverview()` lấy thống kê cây qua `IFarmingQuery`, thống kê đàn qua `IAnimalQuery`, rồi tổng hợp cùng số dư, mục tiêu và số ngày còn lại vào `FarmOverviewData`. Nhà chính cung cấp chỉnh tốc độ và lưu/tải. Âm lượng và hướng dẫn thuộc cài đặt.

- `WinConditionManager` chuyển sang `Won` ngay khi số dư hiện tại đạt **100.000 $** trong hạn 365 ngày. Đến **00:00 ngày 366** nếu chưa thắng thì chuyển `Lost` trước nghiệp vụ ngày mới, dừng đồng hồ, hủy lượt minigame và chặn thao tác tiếp. Mục tiêu tiền là thông số để đánh giá lại khi cân bằng game.

# 8. Minigame

Minigame dùng **30 giây thực, 3 mạng**. Mỗi lời mời tồn tại 1 giờ game, có thể nhận hoặc từ chối. Trong lượt chơi không phát lời mời mới. Đủ mục tiêu thì thắng ngay, hết mạng hoặc hết giờ khi chưa đạt thì thua.

| Luật | Cắt cỏ | Đập chuột |
| - | - | - |
| Giờ mời | 06:00 | 18:00 |
| Bàn chơi | 10 × 10, gồm 90 cỏ và 10 đá | 3 × 3 |
| Điều khiển | Rê chuột, tính cả các ô trên đường rê | Bấm mục tiêu xuất hiện mỗi giây, tồn tại 0,5 giây |
| Mất mạng | Chạm đá mất 1 mạng mỗi lần tiếp xúc | Bỏ lỡ chuột mất 1 mạng, bấm ô trống không mất mạng |
| Thắng | Cắt ít nhất 72 ô cỏ | Đập trúng 20 con |
| Thưởng | 3 đơn vị của một loại thức ăn ngẫu nhiên | 3 đơn vị của một loại phân ngẫu nhiên |

`MinigameManager` giữ lời mời, lượt chơi và `PendingRewards`. `MinigameInput` mang ô hiện tại, ô trước đó và thao tác bấm/rê. `MinigameResult` mang kết quả và thưởng. Hai lớp con xử lý thao tác riêng, gọi `LoseLife()` và để lớp cha kết thúc lượt. Thưởng cộng dồn theo loại. Kho có 49 thức ăn cá, đang chờ 3 thì nhận 1, còn chờ 2.

# 9. Lưu và tải

- Một ô lưu JSON. Người chơi lưu thủ công tại nhà chính và xác nhận ghi đè. Tải từ menu hoặc nhà chính. Chặn lưu giữa minigame và sau khi ván kết thúc. Thời gian ngoài game không được tính vào ván.

- `SaveManager` thu trạng thái qua `CaptureState()`. `JsonSaveRepository` ghi tệp tạm trước khi thay bản chính. Khi tải, kiểm tra dữ liệu trước khi phục hồi. Nếu lỗi giữa chừng thì hoàn nguyên. Khôi phục im lặng, tránh phát lại giao dịch, kết toán ngày hay tặng lại thưởng.

- Sau tải, khôi phục tốc độ, đồng bộ ID vật nuôi để con mua sau có ID mới và gọi `EvaluateRestoredState()` để đánh giá trạng thái ván.

- Không được lưu thì báo `SaveNotAllowedException`. Tải khi chưa có bản lưu báo `SaveNotFoundException`; JSON hoặc trạng thái các phân hệ không hợp lệ báo `InvalidSaveDataException`. Lỗi đọc/ghi và lỗi tải đã hoàn nguyên an toàn báo `SaveOperationException`, có giữ nguyên nhân gốc.

- Nếu tải thất bại và rollback cũng thất bại, giữ đồng hồ dừng và ném `SaveRecoveryException` chứa cả hai nguyên nhân. Đọc thông tin ô lưu chỉ trả `null` khi chưa có bản lưu; bản lưu hỏng hoặc không đọc được phải được báo lỗi cụ thể.

| Nhóm dữ liệu | Trạng thái phải giữ |
| - | - |
| Đất và cây | Trạng thái ô, thời gian xới, tàn dư, loại và giai đoạn cây, nước, phạt hạn, phân, bộ đếm tăng trưởng, thời gian đã chín và sản lượng nguyên đã chốt của lứa hiện tại. |
| Đàn | Loại chuồng, `FedDay`, sản phẩm tại chuồng, ID, tuổi, tiến độ lớn và tiến độ sản xuất của từng con. |
| Kho, ví và đồng hồ | Số lượng từng loại, số dư, ngày, giờ, phần thời gian lẻ và hệ số tốc độ. |
| Minigame | Lời mời hiện tại và phần thưởng chưa nhận. |
| Đơn và kết quả ván | Ngày, mặt hàng, tiền thưởng, trạng thái hoàn thành đơn và `GameStatus`. |

**Hai chi tiết triển khai so với bản vẽ v30.** `AnimalService` cần đọc cùng một `GameClock` khi người chơi bấm cho ăn. `CropSaveData` hiện chưa vẽ trường riêng cho kết quả đã làm tròn. Khi viết code cần bảo toàn được số nguyên của lứa qua thu thất bại và lưu/tải, ví dụ dùng một giá trị số nguyên có thể trống trên cây và dữ liệu lưu. Xóa giá trị của lứa cũ khi bắt đầu lứa mới.

# 10. Bảng giá giao dịch

Giá tính bằng $ cho một đơn vị. Dấu — chỉ chiều giao dịch không được hỗ trợ. Danh mục gồm 29 loại vật phẩm và 5 loại con giống.

| Giống cây | Giá mua giống | Sản phẩm | Giá bán sản phẩm |
| - | -: | - | -: |
| Hạt lúa | 10 | Lúa | 8 |
| Hạt ngô | 15 | Ngô | 12 |
| Giống mía | 20 | Mía | 16 |
| Giống dâu tây | 60 | Dâu tây | 14 |
| Cây giống táo | 120 | Táo | 20 |
| Cây giống cam | 120 | Cam | 20 |
| Giống hoa hồng | 20 | Hoa hồng | 18 |
| Giống hoa lan | 35 | Hoa lan | 30 |

Giống cây chỉ mua. Nông sản chỉ bán. Phân tăng năng suất và phân chín nhanh đều chỉ mua với giá **5 $/đơn vị**. Thức ăn gia cầm, gia súc và cá cũng chỉ mua với giá **5 $/đơn vị**.

| Con giống | Mua | Sản phẩm động vật | Mua | Bán |
| - | -: | - | -: | -: |
| Gà con | 20 | Trứng gà | 8 | 5 |
| Vịt con | 25 | Trứng vịt | 10 | 7 |
| Bê | 200 | Sữa bò | 25 | 18 |
| Lợn con | 100 | Thịt lợn | 200 | 150 |
| Cá giống | 10 | Cá | 50 | 35 |
| | | Thịt gà | 100 | 70 |
| | | Thịt vịt | 120 | 85 |
| | | Thịt bò | 350 | 250 |

# 11. Tình huống nghiệm thu

| Thao tác | Kết quả cần quan sát |
| - | - |
| Chơi mới | 1.000 $, kho và đàn trống, đất chưa xới, ngày 1 lúc 07:00. |
| Thu cây đã làm tròn thành 5 khi kho còn 4 chỗ, sau đó lưu và tải | Cây còn chín, sản lượng vẫn là 5. Giải phóng 1 chỗ rồi thu được đủ 5. |
| Cho 5 gà ăn rồi mua thêm 5 gà trước khi sang ngày | Chỉ trừ 1 thức ăn. Cả 10 con được tính ngày lớn. |
| Bò trưởng thành ăn, nghỉ một ngày rồi ăn lại | Giữ tiến độ qua ngày nghỉ, đủ hai ngày ăn thì thu được 2 sữa. |
| Thu 1 bò cho 8 thịt khi kho chỉ còn 7 chỗ | Số bò và số thịt giữ nguyên. Khi đủ chỗ, chọn bò trưởng thành có ID nhỏ nhất. |
| Tải lúc 10:00 rồi cho gà ăn | Chuồng chưa ăn được cho ăn ngay. Chuồng đã ăn bị từ chối mà không mất thức ăn. |
| Giao 10 trứng mua ở chợ rồi tải lại bản lưu sau giao | Đơn ghi đã hoàn thành. Không thể nhận tiền lần hai. |
| Qua 00:00 ngày 366 khi chưa đủ tiền | Kết thúc ván trước nghiệp vụ ngày mới. |

# 12. Exception và giao ước API hiện hành

Các file trong `Model/Exceptions/` gồm lớp cha trừu tượng `BusinessException`, 15 lớp lỗi nghiệp vụ và 2 lớp lỗi nghiêm trọng. Controller bắt lỗi nghiệp vụ để thông báo; dữ liệu trong exception giúp xác định đúng mặt hàng, số lượng và lý do bị từ chối.

- **Tài nguyên:** `InsufficientMoneyException`, `InsufficientItemsException`, `InventoryFullException`, `PenFullException`.
- **Thao tác:** `InvalidQuantityException`, `InvalidActionException`, `OfferNotFoundException`, `TradeNotAllowedException`, `DailyOrderUnavailableException`, `GameNotRunningException`, `MinigameUnavailableException`.
- **Lưu/tải:** `SaveNotAllowedException`, `SaveNotFoundException`, `InvalidSaveDataException`, `SaveOperationException`.
- **Không thể phục hồi an toàn:** `TransactionRollbackException` và `SaveRecoveryException` kế thừa trực tiếp `Exception`, được xử lý riêng; Model giữ đồng hồ dừng trước khi chuyển lỗi tới nơi gọi.

Các lệnh `Till`, `Plant`, `Water`, `Fertilize`, `Harvest`, `FeedPen`, `CollectProducts`, `HarvestAnimals`, `Buy`, `Sell`, `BuyAnimal`, `CompleteDailyOrder`, `StartSelected`, `ClaimReward`, `SetSpeed`, `SaveGame`, `LoadGame` ở các dịch vụ/facade trả `void`. Lệnh bị từ chối ném exception tương ứng; các thao tác kiểm tra và các hàm `Try...` cấp thấp vẫn giữ `bool`. Hàm `SetSpeed` cấp thấp của `GameClock` cũng giữ `bool`.

`ISaveRepository.Read()` trả `SaveGame` hoặc ném lỗi đã phân loại, không dùng `null` để gộp tình huống thiếu tệp, dữ liệu hỏng và lỗi đọc. `Write(...)` trả `void`, ghi trọn bản lưu hoặc ném lỗi và giữ bản cũ. Các hàm khôi phục trạng thái cấp thấp tiếp tục kiểm tra tham số; `SaveManager` chuyển lỗi dữ liệu đó thành `InvalidSaveDataException` trước khi áp vào ván đang chơi.

Ảnh `Exceptions.png` mô tả bộ exception hiện hành. Các hình UML module khác vẫn thể hiện giao ước trả kết quả trước khi bổ sung exception. Khi đối chiếu chữ ký lệnh, sử dụng quy ước tại mục này; cấu trúc module và luật chơi vẫn theo các phần trên.
