# MVC là gì? Cách áp dụng vào Second Spring

MVC là cách chia một chức năng thành ba phần: **Model**, **View** và **Controller**. Mục đích là để mỗi phần có trách nhiệm rõ ràng: phần xử lý dữ liệu và luật, phần hiển thị, và phần kết nối thao tác với việc xử lý.

## Ví dụ ngoài thực tế: gọi món ở nhà hàng

Hãy tưởng tượng bạn vào nhà hàng và gọi một món ăn:

- **View** giống thực đơn và cách nhà hàng trình bày thông tin cho bạn. Bạn nhìn thực đơn để biết có món gì và giá bao nhiêu.
- **Controller** giống nhân viên phục vụ. Nhân viên nhận yêu cầu gọi món, chuyển yêu cầu đến bếp, rồi mang kết quả trở lại cho bạn.
- **Model** giống phần bếp và quy tắc xử lý đơn: kiểm tra nguyên liệu, chế biến món và cho biết món có thể phục vụ hay không.

Quá trình diễn ra như sau:

1. Bạn xem thực đơn và chọn một món.
2. Nhân viên nhận yêu cầu, chuyển cho bếp.
3. Bếp kiểm tra và chế biến; nếu hết nguyên liệu thì báo không thể làm món.
4. Nhân viên nhận kết quả và thông báo hoặc mang món ra cho bạn.

Đây là ví dụ để dễ hình dung, không phải quy định kỹ thuật cứng: trong code, tên class và cách các phần liên lạc có thể khác. Điều quan trọng là **giao diện không cần tự thực hiện toàn bộ luật xử lý**.

## Áp dụng vào game

Với minigame đập chuột trong Second Spring:

- **Model** là `WhackAMoleMinigame`: quản lý ô có chuột, điểm, mạng, thời gian và kết quả thắng/thua.
- **View** hiển thị bảng 9 ô, hình chuột, điểm, mạng và thời gian; đồng thời nhận thao tác click của người chơi.
- **Controller** nhận thông tin ô được click, gọi Model kiểm tra và cập nhật View theo trạng thái mới.

Ví dụ người chơi bấm ô số 4:

1. View phát hiện click ở ô 4 và báo cho Controller.
2. Controller tạo `MinigameInput` với `CellIndex = 4`, `IsClick = true`, rồi gọi `MinigameManager.HandleInput(...)`.
3. Model kiểm tra ô đó có chuột không và cập nhật điểm nếu đập trúng.
4. Controller đọc trạng thái mới; View hiển thị lại điểm và hình chuột.

Tương tự, Controller gọi `MinigameManager.Tick(...)` bằng số giây thực đã trôi qua. Manager chuyển thao tác và thời gian cho lượt chơi hiện tại; Model quyết định lúc nào chuột chui xuống hoặc lượt chơi kết thúc. View hiển thị thời gian và kết quả cho người chơi.

Hiện các Model minigame **đã có code**, còn View và Controller của minigame **chưa được viết**. Phần trồng trọt đã có Controller và View riêng. Chưa có luồng khởi tạo nối đầy đủ mọi module trong scene chính.

## Thư mục trong dự án

```text
Assets/Scripts/
├── Model/
│   ├── Animals/
│   ├── Economy/
│   ├── Exceptions/
│   ├── Inventory/
│   ├── MainHouse/
│   ├── Minigames/
│   ├── Plants/
│   ├── Save/
│   ├── Shop/
│   └── Time/
├── Controllers/
│   ├── FarmPlotController.cs
│   └── PlantSystemController.cs
└── Views/        # Các file View hiện đặt trực tiếp tại đây
```

`Model/` chia theo chín module nghiệp vụ và có thêm `Exceptions/` dùng chung. Trong mỗi module, các thư mục con được tạo theo thành phần thực tế như `Entities`, `Definitions`, `Services`, `Contracts`, `Enums`, `Data`, `Factories` hoặc `Repositories`. Các lớp như `AnimalService`, `ShopFacade` và `SaveManager` vẫn thuộc Model vì chúng xử lý nghiệp vụ, dù tên không có chữ “Model”.

Interface nằm trong module định nghĩa hợp đồng đó: `IInventory` ở `Inventory/Contracts`, `IWallet` ở `Economy/Contracts`, `IGameTimeListener` ở `Time/Contracts`. Module khác sử dụng trực tiếp các hợp đồng này. Lưu/tải nằm trong `Model/Save`; kiến trúc hiện tại không có module thành tựu.

## Viết và gắn vào Unity như thế nào?

1. **Viết Model:** đặt luật trong `Model/<chức năng>/` và kiểm thử bằng dữ liệu giả. Ví dụ, kiểm tra đập trúng thì điểm tăng và hết mạng thì thua.
2. **Tạo View:** dựng bảng, nút, hình và chữ trong Unity hoặc tạo bằng code. Script View hiện đặt trực tiếp trong `Views/`.
3. **Viết Controller:** hiện đặt trực tiếp trong `Controllers/`; Controller gọi Model khi View báo thao tác, sau đó cập nhật View.
4. **Gắn component:** nếu script View hoặc Controller kế thừa `MonoBehaviour`, có thể gắn nó lên GameObject. Kéo các nút, hình, chữ vào các trường tương ứng trong Inspector khi script đã khai báo những trường đó.
5. **Chạy thử:** mở scene và kiểm tra người chơi bấm được, Model xử lý đúng và View hiển thị đúng.

Các lớp C# thuần trong `Model/` **không kéo trực tiếp lên GameObject**. Chúng được tạo bằng code hoặc nhận từ một nơi khởi tạo chung. Chỉ đặt file vào `Views/` hay `Controllers/` cũng không tự làm script kéo thả được; class cần được viết phù hợp với Unity.

Khi di chuyển asset hoặc script, giữ file `.meta` để Unity giữ liên kết.

## Phối hợp giữa các Model

- **Dùng chung dữ liệu:** các dịch vụ của một ván nhận cùng kho, ví, đồng hồ và registry chuồng. `ShopFacade` gọi trực tiếp `AnimalPurchaseService` để mua con giống; dịch vụ mua xử lý tiền và đàn. Nhà chính lấy số liệu qua `IFarmingQuery` và `IAnimalQuery`.
- **Giữ cấu hình thống nhất:** bộ `CropDefinition` đăng ký cho `FarmingService` cũng là bộ dùng khi gieo và tải. Mỗi ô đất có ID duy nhất. Cấu hình vật nuôi dùng chung với chuồng tương ứng.
- **Nhận thời gian:** nơi khởi tạo đăng ký các `IGameTimeListener` vào `GameClock`. Controller chuyển giây thực cho `GameClock.Advance(...)`; đồng hồ đổi sang giờ game rồi thông báo cho các dịch vụ. Minigame nhận giây thực riêng qua `Tick(...)`, không nhân tốc độ nông trại.
- **Xét kết thúc ván:** nối `Wallet.BalanceChanged` với `WinConditionManager.OnBalanceChanged` và đăng ký `WinConditionManager` trước các listener nghiệp vụ khác. Khi kết thúc ván, đồng hồ dừng, lượt minigame bị hủy và các dịch vụ từ chối thao tác gameplay.
- **Lưu và tải:** `SaveManager` kiểm tra dữ liệu của từng module trước khi khôi phục. Đọc thông tin bản lưu không thay đổi ván đang chơi. Callback sau tải hoặc rollback thay `AnimalService` cũ bằng service mới và đăng ký lại listener để kết toán đúng ngày. Nếu rollback thất bại, đồng hồ được giữ dừng.

Phần khởi tạo và đăng ký các đối tượng thuộc phía Controller. Model giữ luật nghiệp vụ và các phụ thuộc cần thiết để thực hiện luật đó.

## Báo lỗi nghiệp vụ

Các lệnh ở `FarmingService`, `AnimalService`, `AnimalPurchaseService`, `ShopFacade`, cùng thao tác bắt đầu/nhận thưởng minigame và đổi tốc độ tại nhà chính, dùng exception để báo thất bại. Lệnh hoàn tất mà không ném lỗi nghĩa là đã thành công. Controller bắt `BusinessException` để thông báo lý do; có thể đọc các thuộc tính như loại vật phẩm, lượng cần và lượng hiện có để dùng tên hiển thị phù hợp.

`Inventory.TryAdd`, `TryRemove`, `Wallet.TrySpend`, `TryEarn` và các hàm kiểm tra `Can...` vẫn trả `bool`. Các truy vấn vẫn trả dữ liệu phù hợp, ví dụ giá dự tính có thể là `null` khi không hỗ trợ giao dịch. Trạng thái cây, ô đất và chuồng được thao tác thông qua dịch vụ tương ứng để áp dụng đủ kiểm tra nghiệp vụ.

`SaveManager.SaveGame()`, `LoadGame()` và các hàm tương ứng ở `MainHouseFacade` trả `void`. `ISaveRepository.Write(...)` cũng trả `void`. Không có bản lưu thì tải báo `SaveNotFoundException`; dữ liệu lỗi báo `InvalidSaveDataException`; lỗi đọc/ghi hoặc tải không hoàn tất báo `SaveOperationException`. `GetSaveInfo()` chỉ trả `null` khi chưa có bản lưu, các lỗi khác được chuyển tới nơi gọi. `HasSaveGame()` vẫn là truy vấn `bool` và trả `false` trong lúc manager bận.

`TransactionRollbackException` và `SaveRecoveryException` kế thừa trực tiếp `Exception`, được xử lý riêng với `BusinessException`. Model giữ đồng hồ dừng khi không thể bảo toàn dữ liệu. Controller cần giữ trạng thái dừng, thông báo lỗi nghiêm trọng và cho người chơi tải lại một bản lưu hợp lệ. `SaveRecoveryException` giữ riêng lỗi tải và lỗi rollback, đồng thời đưa cả hai vào `InnerException`.

## MVC và các mẫu thiết kế khác

MVC chia trách nhiệm giữa dữ liệu, giao diện và điều phối. Nó không thay thế những mẫu đã dùng trong nghiệp vụ: minigame vẫn có thể dùng **Template Method**, còn đồng hồ và các hệ thống nhận thông báo thời gian vẫn có thể dùng **Observer**.

## Kiểm thử

```text
Assets/Tests/
├── Unit/
├── Integration/
└── System/
```

- **Unit:** kiểm tra luật của một thành phần, ví dụ tính thức ăn, sản lượng hoặc điều kiện thắng.
- **Integration:** kiểm tra các Model phối hợp, ví dụ mua vật nuôi thay đổi đúng ví và chuồng, hoặc lưu/tải giữ đúng trạng thái cây, đàn và đơn hàng.
- **System:** kiểm tra luồng chơi hoàn chỉnh trên scene chính, gồm thao tác, hiển thị, thời gian và kết thúc ván.

Bộ test được đưa lên repository hiện gồm 10 Unit Test và 10 Integration Test của Vinh. Hai assembly kiểm thử chạy ở Edit Mode, tham chiếu `SecondSpring.Runtime` và dùng NUnit có sẵn của Unity. Mở **Window > General > Test Runner**, chọn **EditMode** để chạy; có thể lọc theo category `Vinh`, `Unit` hoặc `Integration`.

`System/` chưa có bài kiểm thử. Các test Model cần được bổ sung bằng kiểm tra scene, Inspector và thao tác thực tế trong Unity.
