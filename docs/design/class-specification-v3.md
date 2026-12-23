# 1. Sơ đồ lớp tổng thể

Trang **Models Overview — Simplified** thể hiện 59 lớp, interface và kiểu dữ liệu. Trang **Models Overview — Full** mô tả thuộc tính, phương thức và 16 enum. Chín phân hệ gồm trồng trọt, chăn nuôi, kho, tiền tệ, chợ, thời gian, minigame, nhà chính và điều kiện thắng thua, lưu/tải.

| Thành phần | Trách nhiệm |
| - | - |
| `FarmingService` và `AnimalService` | Điều phối thao tác trồng và nuôi. `FarmPlot`, `Crop`, `AnimalPen` và `Animal` giữ trạng thái của đối tượng đang chơi. |
| `Inventory` và `Wallet` | Quản lý số lượng vật phẩm và số dư dùng chung qua `IInventory`, `IWallet`. |
| `ShopFacade` và `AnimalPurchaseService` | Chợ tra đơn giá theo loài. Dịch vụ mua con giống kiểm tra số dư và sức chứa, đưa con non vào đúng chuồng hoặc ao rồi thanh toán. |
| `GameClock` và `MinigameManager` | Phát thời gian game, quản lý lời mời và lượt minigame. |
| `MainHouseFacade` và `WinConditionManager` | Tổng hợp dữ liệu để hiển thị và xác định kết quả ván. |
| `FarmSession` và `FarmSessionController` | `FarmSession` tập hợp trạng thái và dịch vụ của một ván. `FarmSessionController` quản lý phiên hiện tại và gắn các controller vào phiên mới khi tải thành công. |
| `SaveManager` và `JsonSaveRepository` | `SaveManager` điều phối lưu, tải và trả về `SaveResult`. `JsonSaveRepository` thực thi `ISaveRepository` để đọc và ghi tệp JSON. |

**Ví dụ mua hai gà con.** Giao diện gọi `ShopFacade.BuyAnimal(Chicken, 2)`. Chợ tra được giá 20 $ mỗi con từ `ShopCatalog` rồi gọi `AnimalPurchaseService.BuyAnimal(Chicken, 2, 20)`. Dịch vụ kiểm tra số dư ví và tìm chuồng gà qua `AnimalPenRegistry` để kiểm tra hai chỗ trống. Creator tạo hai cá thể có ID riêng dùng chung `AnimalDefinition` của gà. Khi giao dịch thành công, ví giảm 40 $ và chuồng tăng hai con. Nếu chỉ còn một chỗ, cả tiền và đàn đều giữ nguyên.

# 2. Sơ đồ lớp chi tiết và mẫu thiết kế

Trong một ô lớp, `−` là thành phần riêng tư, `+` là công khai, `#` cho phép lớp con truy cập, `~` biểu thị phạm vi `internal` trong C#. Ví dụ, `AnimalPen` giữ danh sách `_animals`, cho đọc `AdultCount`, dùng `GetAdultById` hoặc `GetAllAdults` để chọn cá thể và `RemoveAdults` để loại các cá thể đã chọn sau khi nhập sản phẩm thành công.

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
| Dâu tây | 2 ngày | 2 ngày | 3 | Tái sinh tối đa 2 lần, mỗi lần 1 ngày |
| Táo | 4 ngày | 4 ngày | 4 | Tái sinh tối đa 2 lần, mỗi lần 2 ngày |
| Cam | 5 ngày | 5 ngày | 4 | Tái sinh tối đa 2 lần, mỗi lần 2 ngày |

## Nước và phân bón

- Bắt đầu mỗi giai đoạn, cây chờ tưới. Tưới lần đầu mới bắt đầu đếm thời gian phát triển. Lần 2–4 trong cùng giai đoạn giữ nguyên tốc độ. Lần thứ 5 làm cây chết.

- Hai mốc thiếu nước đều tính từ đầu lượt chờ. Sau 12 giờ mất 25% sản lượng gốc, sau 24 giờ vẫn thiếu nước thì cây chết. Tưới lại dừng và đặt lại bộ đếm thiếu nước. Phạt năng suất chỉ xảy ra một lần trong vòng đời và được giữ qua các lứa.

- Mỗi cây được bón một lần trong vòng đời, khi đang phát triển. Một lần bón tốn **1 đơn vị phân**. Phân năng suất cộng 50% trên sản lượng gốc. Có cả phân năng suất và phạt hạn thì còn 125% mức gốc.

- Phân chín nhanh giảm 25% toàn bộ thời gian phát triển còn lại đến **lần chín kế tiếp**, gồm phần còn lại của giai đoạn hiện tại và giai đoạn sau nếu có. Thời gian chờ tưới giữ nguyên. Ví dụ táo còn 2 ngày giai đoạn 1 và 4 ngày giai đoạn 2 thì lần lượt còn 1 ngày 12 giờ và 3 ngày. Sau khi hái, táo tái sinh theo mức gốc 2 ngày.

## Sản lượng của một lứa chín

1. Tính sản lượng sau khi áp dụng mọi hệ số lên sản lượng gốc.

2. **Làm tròn ngay, đúng một lần cho lứa đó**, trước kiểm tra kho hay thực hiện nghiệp vụ tiếp theo. Phần lẻ dưới 0,5 làm tròn xuống, từ 0,5 làm tròn lên.

3. Kiểm tra kho theo **số nguyên đã chốt**. Đủ chỗ thì nhập đủ sản lượng. Thiếu chỗ thì cây và kho giữ nguyên. Bấm lại hoặc tải lại ván phải dùng đúng kết quả cũ.

4. Cây thu một lần để lại bã thân ngay sau khi thu. Cây nhiều lứa chỉ tăng `HarvestCount` khi kho nhận đủ sản phẩm. Sau lần đầu và lần thứ hai, cây đặt lại bộ đếm tưới và thiếu nước rồi chờ tưới để tái sinh. Lượt bón đã dùng và phạt hạn vẫn được giữ. Lần thứ ba đạt giới hạn `RegrowingCrop.MaxHarvestCount = 3`, cây để lại bã thân.

5. Cây chín đủ **2 ngày game** chưa thu thì thối, áp dụng cho cả tám giống. Cây chết để lại tàn dư, không tạo sản phẩm. Xới dọn để gieo lại.

**Ví dụ kho còn 4 chỗ.** Lúa có sản lượng 4,5. Sản lượng được làm tròn lên 5 nên kho còn thiếu một chỗ. Lần sau vẫn cần đủ 5 chỗ, kể cả sau khi tải ván.

# 4. Chăn nuôi

`AnimalPenRegistry` quản lý chuồng theo `AnimalType`. `AnimalPurchaseService.BuyAnimal(type: AnimalType, quantity: int, unitPrice: int)` nhận đơn giá từ chợ, tính tổng tiền và kiểm tra sức chứa bằng `CanAdd()`. Dịch vụ trả về `AnimalPurchaseResult` của phân hệ Động vật. `AnimalService` đọc ngày và giờ từ `GameClock` dùng chung để kiểm tra `FeedPen`, kể cả ngay sau khi tải. Mỗi chuồng hoặc ao chứa tối đa 20 con.

| Loài | Bắt đầu cho ăn | Ngày nuôi đủ để trưởng thành | Tuổi tối đa | Sản phẩm định kỳ khi đã trưởng thành | Khi thu một con |
| - | -: | -: | -: | - | - |
| Gà | 07:00 | 3 | 18 | 1 trứng/ngày đủ ăn | 2 thịt gà |
| Vịt | 09:00 | 4 | 22 | 1 trứng/2 ngày đủ ăn | 3 thịt vịt |
| Lợn | 11:00 | 5 | 20 | — | 6 thịt lợn |
| Bò | 14:00 | 7 | 35 | 2 sữa/2 ngày đủ ăn | 8 thịt bò |
| Cá | 17:00 | 4 | 15 | — | 2 đơn vị thịt cá |

- Cho ăn cả đàn một lần trong ngày, từ giờ bắt đầu đến hết ngày. Lượng thức ăn bằng số con lúc bấm cho ăn chia 5, làm tròn lên. Gia cầm, gia súc và cá dùng ba loại thức ăn tương ứng.

- Con mua thêm sau bữa ăn được hưởng trạng thái `FedDay` của chuồng, không thu thêm thức ăn. Ví dụ đã cho 5 gà ăn rồi mua thêm 5 gà thì cả 10 con được tính ngày nuôi đó.

- Sau khi kiểm tra tuổi thọ, chỉ những con còn sống và được ăn đủ mới tăng tiến độ. Con non ở đầu ngày chỉ tăng trưởng. Con đã trưởng thành từ đầu ngày mới tích ngày sản xuất. Gà ăn đủ ba ngày thì trưởng thành cuối ngày nuôi thứ 3 và đẻ quả đầu cuối ngày nuôi thứ 4.

- Bỏ ăn tạm dừng tiến độ. Bò ăn ngày 1, nghỉ ngày 2, ăn ngày 3 thì cuối ngày 3 đủ chu kỳ cho 2 sữa nếu đã trưởng thành từ đầu chu kỳ. Vật nuôi không ốm, chết đói hay tự sinh sản.

**Tuổi thọ và thứ tự cập nhật đàn**

`AnimalDefinition.MaxAgeDays` là số ngày tuổi tối đa của loài, có kiểu `int` và chỉ cho phép đọc. Mỗi con bắt đầu ở tuổi 0. `Animal.IsAdult()` dựa vào số ngày đủ ăn, còn `Animal.IsDead()` kiểm tra `_age >= Definition.MaxAgeDays`. Con non cũng có thể chết già nếu bỏ ăn nhiều ngày.

1. Lúc 00:00, `AnimalService.OnDayChanged()` gọi `AnimalPen.ApplyDailyUpdate(day)` cho từng chuồng và ao. Chuồng dùng ngày đã cho ăn để xác định đàn có được ăn trong ngày vừa kết thúc hay không.
2. `Animal.AdvanceOneDay(penFed)` tăng tuổi đúng một ngày kể cả khi bỏ ăn, rồi gọi `IsDead()`. Nếu đã hết tuổi thọ, phương thức trả về 0 ngay, trước khi tăng tiến độ lớn hoặc tạo trứng, sữa.
3. Sau khi duyệt đàn, chuồng gọi phương thức riêng `RemoveDeadAnimals()` để loại các con chết già. Thao tác này giải phóng chỗ trong chuồng, không nhập thịt vào kho và không trừ sản phẩm đã tích. Chỉ con trưởng thành còn sống mới cho thịt qua thao tác thu hoạch.

- Trứng và sữa tích trong chuồng không giới hạn. Thu gom tối đa lượng kho còn chứa được. Sản phẩm còn lại vẫn ở chuồng kể cả khi đàn đã được thu hết.

- Với mọi loài, kể cả cá, `AnimalPenView` hiển thị mã của các con trưởng thành còn sống trong chuồng hoặc ao đang chọn. `AnimalPenRegistry` cung cấp danh sách mã chỉ đọc qua `IAnimalQuery.GetAdultIds(type)`.
- Khi người chơi chọn một con, `AnimalService.HarvestAnimal(type, id)` gọi `AnimalPen.GetAdultById(id)` trong đúng chuồng hoặc ao. Khi chọn tất cả, `AnimalService.HarvestAllAdults(type)` gọi `AnimalPen.GetAllAdults()`. Chuồng kiểm tra lại điều kiện trưởng thành và còn sống tại thời điểm thu hoạch.
- Cả hai thao tác tính tổng lượng thịt của các con đã chọn và chỉ gọi `RemoveAdults(animals)` với chính các con đó sau khi kho nhận đủ thịt. Nếu mã không hợp lệ, không có con đủ điều kiện hoặc kho thiếu chỗ, thao tác trả về `false` và giữ nguyên đàn cùng kho. Mỗi cá trưởng thành cho 2 đơn vị thịt cá. Người chơi chỉ bán sản phẩm đã nhập kho.

# 5. Kho và ví tiền

- `ItemDefinition` mô tả vật phẩm, `ItemCatalog` thực thi `IItemCatalog` để tra theo `ItemType`. `Inventory` giữ số lượng theo loại. `GetItems()` trả các `ItemStack` để hiển thị. Khi số lượng về 0, xóa mục khỏi kho.

- Mỗi loại hạt, thức ăn hoặc phân chứa tối đa **50**. Mỗi loại nông sản hoặc sản phẩm động vật chứa tối đa **100**. Kho không giới hạn riêng số loại.

- Thu trứng/sữa và nhận thưởng minigame được nhận một phần. Ví dụ kho có 98 trứng, chuồng còn 5, thu xong kho có 100, chuồng còn 3. Khi thu cây hoặc thịt (kể cả thịt cá) phải đủ chỗ cho toàn bộ lượt. Mua, bán và giao đơn cũng phải hoàn tất trọn yêu cầu.

- `Wallet` thực thi `IWallet` qua `CanAfford`, `TrySpend`, `TryEarn`. Chỉ phát `BalanceChanged` sau giao dịch thành công.

# 6. Chợ và đơn hàng

- `ShopCatalog` giữ giá từng loại con giống. `ShopOffer` ghi giá mua, giá bán và quyền giao dịch của từng vật phẩm. `ShopFacade` kiểm tra mặt hàng, số lượng, ví và kho khi giao dịch vật phẩm. Nếu giao dịch lỗi thì hoàn nguyên các thay đổi liên quan.

- Khi mua con giống, `ShopFacade.BuyAnimal(type, quantity)` gọi `ShopCatalog.FindAnimalPrice(type)`. Nếu không có giá, chợ trả về `TradeResult.OfferNotFound` trước khi gọi dịch vụ. Nếu có giá, chợ truyền loài, số lượng và đơn giá cho `AnimalPurchaseService`. Chỉ phân hệ Chợ và giao dịch truy cập bảng giá.

- `ShopFacade` chuyển từng giá trị của `AnimalPurchaseResult` sang giá trị cùng tên của `TradeResult` gồm `Success`, `InvalidQuantity`, `NotEnoughMoney`, `PenFull` và `TransactionFailed`. Giao diện nhận `TradeResult`. Nếu mua thất bại, số dư và đàn vật nuôi giữ nguyên.

- Ván mới có một đơn đầu tiên. Mỗi ngày mới sinh **một đơn**, chọn ngẫu nhiên một loại được phép bán, yêu cầu đúng **10 đơn vị cùng loại**. Giao trọn đơn một lần nhận **2 × 10 × giá bán lẻ**. Qua ngày, đơn cũ hết hạn và không phạt. Tải lại mở đúng đơn đã lưu.

- Nông sản và sản phẩm chăn nuôi chỉ được bán hoặc giao đơn. Giao 10 trứng gà thu từ chuồng nhận 100 $.

- `TradeResult` phân biệt các tình huống như thiếu hàng, thiếu tiền, đầy chuồng, kho đầy hoặc đơn đã giao.

# 7. Đồng hồ và nhà chính

- `GameClock` bắt đầu 07:00 ngày 1. Tốc độ ×1, ×2, ×5 tương ứng một ngày đầy đủ dài 300, 150 và 60 giây thực. Khi mở kho, chợ, nhà chính, cài đặt hoặc minigame, đồng hồ nông trại tiếp tục chạy.

- `OnTimeElapsed` truyền số giờ game đã trôi để cập nhật xới và sinh trưởng. `OnHourChanged` phục vụ lịch ăn và mời chơi. `OnDayChanged` kết toán ngày trước, kiểm tra hạn và đổi đơn. Khi chạy nhanh phải xử lý đủ các mốc đã đi qua.

- `MainHouseFacade.GetOverview()` lấy thống kê cây qua `IFarmingQuery`, thống kê đàn qua `IAnimalQuery`, rồi tổng hợp cùng số dư, mục tiêu và số ngày còn lại vào `FarmOverviewData`. Nhà chính cung cấp chỉnh tốc độ và lưu/tải. Hướng dẫn thuộc cài đặt.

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

- Khi lưu, `SaveManager.CaptureState()` lấy dữ liệu từ `FarmSession` hiện tại. `JsonSaveRepository` ghi tệp tạm trước khi thay bản chính.

- Khi tải, `FarmSessionController` tạo một phiên tạm với đồng hồ và ví riêng. `SaveManager.RestoreState()` khôi phục dữ liệu vào phiên đó, bao gồm tốc độ và ID tiếp theo của vật nuôi. Nếu thành công, controller chuyển sang phiên mới và giải phóng phiên cũ. Nếu thất bại, controller hủy phiên tạm và giữ nguyên ván đang chơi.

## Phân hệ định nghĩa trạng thái

Mỗi phân hệ tự định nghĩa dữ liệu mà `CaptureState()` trả về và `RestoreState()` nhận lại. Màu tiêu đề của lớp trên sơ đồ cho biết phân hệ sở hữu kiểu dữ liệu. Hậu tố `SaveData` chỉ mục đích của bản ghi.

| Phân hệ | Kiểu dữ liệu | Trường tương ứng trong `SaveGame` |
| --- | --- | --- |
| Thực vật | `FarmPlotSaveData` chứa `CropSaveData` khi ô có cây | `Plots` |
| Động vật | `AnimalPenSaveData` chứa danh sách `AnimalSaveData`. Khi ghi JSON, `AnimalHerdSaveData` gộp danh sách chuồng và ID tiếp theo. | `Pens`, `NextAnimalId` |
| Chợ và giao dịch | `DailyOrderSaveData` lưu tên `ItemType` trong `Item` | `DailyOrder` |
| Thời gian | `GameClockSaveData` | `Clock` |
| Minigame | `MinigameSaveData` | `Minigame` |
| Kho | `Dictionary<ItemType, int>`. Khóa JSON và tên icon dùng đúng tên `ItemType`, ví dụ `RiceSeed` và `Rice`. | `InventoryItems` |
| Tiền tệ | `int` | `Balance` |
| Nhà chính và điều kiện chiến thắng | `GameStatus` | `Status` |

Phân hệ Lưu trữ định nghĩa `SaveGame` để tập hợp các trạng thái trên và ghi thời điểm lưu vào `SavedAt`. Bảy phân hệ đầu không cần tham chiếu đến `SaveManager`, `SaveGame` hay lớp xử lý tệp JSON. Khi tải, `SaveManager` chuyển từng phần dữ liệu đã kiểm tra cho phân hệ tương ứng.

## Quan hệ giữa Nhà chính và Lưu trữ

- **Nhà chính → Lưu trữ.** `MainHouseFacade` gọi `SaveWithResult()` hoặc `LoadWithResult()` của `SaveManager` để nhận `SaveResult`. Hai hàm `SaveGame()` và `LoadGame()` trả về `bool`.
- **Điều kiện lưu và tải.** `SaveManager` gọi `FarmSessionController.CanSave()` để kiểm tra trạng thái ván và minigame. Khi khôi phục, `SaveManager` gọi `WinConditionManager.EvaluateRestoredState()` sau khi đã phục hồi số dư, đồng hồ và `GameStatus`.

Hai lớp `MainHouseFacade` và `WinConditionManager` cùng thuộc phân hệ Nhà chính và điều kiện chiến thắng. Vì vậy, phụ thuộc hai chiều xuất hiện ở cấp phân hệ. `SaveManager` không gọi ngược lại `MainHouseFacade`.

## Dữ liệu cần giữ

| Nhóm dữ liệu | Trạng thái phải giữ |
| - | - |
| Đất và cây | Trạng thái ô, thời gian xới, tàn dư, loại và giai đoạn cây, nước, phạt hạn, phân, bộ đếm tăng trưởng, thời gian đã chín và sản lượng nguyên đã chốt của lứa hiện tại. |
| Đàn | Loại chuồng, `FedDay` và sản phẩm chưa thu kể cả khi chuồng trống. Mỗi con còn sống lưu ID, `Age`, tiến độ lớn và tiến độ sản xuất nếu có. Khi tải, lấy `MaxAgeDays` từ cấu hình loài, không lưu cờ chết già và không tăng tuổi. |
| Kho, ví và đồng hồ | Số lượng từng loại, số dư, ngày, giờ, phần thời gian lẻ và hệ số tốc độ. |
| Minigame | Lời mời hiện tại và phần thưởng chưa nhận. |
| Đơn và kết quả ván | Ngày, mặt hàng, tiền thưởng, trạng thái hoàn thành đơn và `GameStatus`. |

`AnimalService` dùng đồng hồ của phiên để kiểm tra giờ cho ăn. `CropSaveData.Yield` lưu sản lượng nguyên đã chốt của lứa hiện tại để giữ nguyên kết quả qua lần thu hoạch thất bại và khi tải lại ván.

`CropSaveData.HarvestCount` lưu số lần thu thành công của từng cây tái sinh. Cây ở hai giai đoạn đầu và cây thu một lần luôn có giá trị 0. Cây đang tái sinh, đã chín hoặc đã thối có thể có giá trị từ 0 đến 2. Bã thân của cây tái sinh có giá trị 3. Bản lưu cũ thiếu trường này được đọc với giá trị 0. Nếu số lượt không hợp lệ, giữ nguyên phiên đang chơi.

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

| Con giống | Giá mua | Sản phẩm động vật | Giá bán |
| - | -: | - | -: |
| Gà con | 20 | Trứng gà | 5 |
| Vịt con | 25 | Trứng vịt | 7 |
| Bê | 200 | Sữa bò | 18 |
| Lợn con | 100 | Thịt lợn | 150 |
| Cá giống | 10 | Thịt cá | 20 |
| | | Thịt gà | 70 |
| | | Thịt vịt | 85 |
| | | Thịt bò | 250 |

# 11. Tình huống nghiệm thu

| Thao tác | Kết quả cần quan sát |
| - | - |
| Chơi mới | 1.000 $, kho và đàn trống, đất chưa xới, ngày 1 lúc 07:00. |
| Hái cây tái sinh | Lưu và tải lại sau 2 lần hái. Kho đầy thì giữ lượt cuối. Khi kho đủ chỗ, hái lần 3 nhận đủ sản phẩm và để lại bã thân. Xới dọn và gieo lại thì cây mới có 0 lượt đã hái. |
| Thu cây đã làm tròn thành 5 khi kho còn 4 chỗ, sau đó lưu và tải | Cây còn chín, sản lượng vẫn là 5. Giải phóng 1 chỗ rồi thu được đủ 5. |
| Cho 5 gà ăn rồi mua thêm 5 gà trước khi sang ngày | Chỉ trừ 1 thức ăn. Cả 10 con được tính ngày lớn. |
| Bò trưởng thành ăn, nghỉ một ngày rồi ăn lại | Giữ tiến độ qua ngày nghỉ, đủ hai ngày ăn thì thu được 2 sữa. |
| Chọn bò mã 9 khi cả bò mã 3 và 9 đều trưởng thành, kho còn 7 chỗ | Đàn và kho giữ nguyên. Khi có đủ 8 chỗ và chọn lại mã 9, kho nhận 8 thịt bò, chỉ bò mã 9 rời đàn. |
| Chọn gà chưa trưởng thành hoặc mã thuộc chuồng khác | Yêu cầu thất bại, đàn và kho giữ nguyên. |
| Thu tất cả trong ao có 2 cá trưởng thành và 1 cá non | Khi kho còn 3 chỗ, cả ao và kho giữ nguyên. Khi có đủ 4 chỗ và thu lại, kho nhận 4 thịt cá và ao còn cá non. |
| Lưu và tải khi gà 17 ngày tuổi, chuồng có 3 trứng. Cho gà ăn rồi sang ngày mới. | Sau tải gà vẫn 17 ngày tuổi. Khi đủ 18 ngày, gà rời đàn, không thêm thịt hay trứng. Vẫn thu được 3 trứng dù chuồng trống. |
| Cá 14 ngày tuổi chưa trưởng thành bỏ ăn, ao còn một con 5 ngày tuổi. | Sau 00:00 chỉ còn con 6 ngày tuổi. Ao trống thêm một chỗ và kho không nhận thịt cá. |
| Tải lúc 10:00 rồi cho gà ăn | Chuồng chưa ăn được cho ăn ngay. Chuồng đã ăn bị từ chối mà không mất thức ăn. |
| Giao 10 trứng thu từ chuồng rồi tải lại bản lưu sau giao | Đơn ghi đã hoàn thành. Không thể nhận tiền lần hai. |
| Qua 00:00 ngày 366 khi chưa đủ tiền | Kết thúc ván trước nghiệp vụ ngày mới. |
