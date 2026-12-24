# Second Spring — Game mô phỏng nông trại

**Bài tập cuối kỳ: Lập trình hướng đối tượng — MI4090**  
Nhóm 77 | Mã lớp 174373 | Học kỳ 20261

Game được viết bằng C# trên Unity. Người chơi trồng trọt, chăn nuôi và buôn bán để tích lũy vốn khởi nghiệp.

| Thành viên | MSSV | GitHub | Phần phụ trách |
|---|---|---|---|
| Đinh Thế Vinh | 202419017 | [Vithx06](https://github.com/Vithx06) | Chăn nuôi, thời gian, minigame, nhà chính và lưu/tải |
| Phạm Đình Vũ | 202419021 | [dinhvu07112k6-cmyk](https://github.com/dinhvu07112k6-cmyk) | Trồng trọt, kho vật phẩm, ví tiền và chợ |

## Mục lục

1. [Môi trường phát triển](#môi-trường-phát-triển)
2. [Cấu trúc dự án](#cấu-trúc-dự-án)
3. [Hướng dẫn khai thác mã nguồn](#hướng-dẫn-khai-thác-mã-nguồn)
4. [Cấu hình ván chơi](#cấu-hình-ván-chơi)
5. [Thiết kế hướng đối tượng](#thiết-kế-hướng-đối-tượng)
6. [Các nguyên lý SOLID](#các-nguyên-lý-solid)
7. [Mẫu thiết kế](#mẫu-thiết-kế)
8. [Xử lý ngoại lệ](#xử-lý-ngoại-lệ)
9. [Kiểm thử](#kiểm-thử)
10. [Hướng dẫn cài đặt và chơi game](#hướng-dẫn-cài-đặt-và-chơi-game)
11. [Lưu và tải ván](#lưu-và-tải-ván)
12. [Demo với bản lưu mẫu](#demo-với-bản-lưu-mẫu)

## Môi trường phát triển

| Thành phần | Công nghệ / Công cụ |
|---|---|
| Ngôn ngữ lập trình | C# 9.0 |
| Game Engine | Unity 6.6 (6000.6.8f1) |
| Công cụ lập trình | Visual Studio Code 1.151.1 |
| Quản lý phiên bản | Git 2.55.0.windows.5, GitHub |
| Công cụ thiết kế | draw.io (diagrams.net) |
| Công cụ kiểm thử | Unity Test Framework 1.8.0 (NUnit) |
| Định dạng lưu trữ | JSON |
| Nền tảng mục tiêu | Windows (PC), 64-bit |

## Cấu trúc dự án

```text
Second-Spring-Game/
├── Assets/
│   ├── Art/                        # Hình ảnh nông trại, công trình và giao diện
│   ├── Resources/                  # Phông chữ tải khi chạy game
│   ├── Scenes/
│   │   └── MainFarm.unity          # Cảnh chính của trò chơi
│   ├── Scripts/
│   │   ├── Application/
│   │   │   ├── Data/               # Dữ liệu tổng quan nông trại và bản lưu
│   │   │   ├── Interfaces/         # Giao diện mua con giống và lưu trữ
│   │   │   ├── Services/           # Điều phối nghiệp vụ giữa các phân hệ
│   │   │   └── FarmSession.cs      # Quản lý trạng thái và dịch vụ của một ván
│   │   ├── Domain/
│   │   │   ├── Animals/            # Vật nuôi, chuồng và ao
│   │   │   ├── Farming/            # Ô đất, cây trồng và phân bón
│   │   │   ├── Inventory/          # Danh mục và số lượng vật phẩm
│   │   │   ├── MainHouse/          # Trạng thái ván chơi
│   │   │   ├── Minigames/          # Cắt cỏ và đập chuột
│   │   │   ├── Time/               # Đồng hồ và các mốc thời gian
│   │   │   ├── Trading/            # Danh mục hàng hóa và đơn hàng hằng ngày
│   │   │   ├── Wallet/             # Số dư và giao dịch tiền
│   │   │   └── GameSettings.cs     # Bộ thông số dùng chung trong một ván
│   │   ├── Exceptions/             # Ngoại lệ nghiệp vụ và dữ liệu bản lưu
│   │   ├── Infrastructure/
│   │   │   ├── Configuration/      # Đọc cấu hình từ Unity
│   │   │   └── Persistence/        # Đọc và ghi bản lưu JSON
│   │   └── PlayerInteraction/
│   │       ├── Controllers/        # Khởi tạo phiên và xử lý thao tác
│   │       └── Views/              # Hiển thị các màn hình và nhận đầu vào
│   ├── Settings/
│   │   └── GameConfig.asset        # Vốn, mục tiêu, thời hạn, độ dài ngày và giờ bắt đầu
│   └── Tests/
│       ├── Editor/                 # Cấu hình dùng chung cho kiểm thử
│       ├── Vinh/
│       │   └── Editor/
│       │       ├── Integration/    # Kiểm thử tích hợp
│       │       └── Unit/           # Kiểm thử đơn vị
│       └── Vu/
│           └── Editor/
│               ├── Integration/    # Kiểm thử tích hợp
│               └── Unit/           # Kiểm thử đơn vị
├── Demo/
│   └── second-spring.json          # Bản lưu mẫu lúc 09:00 ngày 15
├── docs/
│   ├── design/                     # Sơ đồ UML và đặc tả lớp
│   ├── gameplay/                   # Luật chơi và bảng giá
│   └── testing/                    # Thư mục dành cho tài liệu kiểm thử
├── Packages/                       # Các gói phụ thuộc của Unity
├── ProjectSettings/                # Thiết lập dự án Unity
├── Checklist.xlsx                  # Bảng kiểm yêu cầu đồ án
├── CONTRIBUTING.md                 # Quy ước đóng góp mã nguồn
├── LICENSE                         # Giấy phép sử dụng
└── README.md                       # Giới thiệu và hướng dẫn chạy game
```

</details>

## Hướng dẫn khai thác mã nguồn

1. Tải và giải nén mã nguồn từ [GitHub](https://github.com/Vithx06/Second-Spring-Game) hoặc chạy lệnh `git clone https://github.com/Vithx06/Second-Spring-Game.git`.
2. Cài Unity Editor **6000.6.8f1** qua Unity Hub. Chọn **Add** và mở thư mục chứa `Assets`, `Packages` và `ProjectSettings`.
3. Chờ Unity nhập tài nguyên, mở `Assets/Scenes/MainFarm.unity` rồi nhấn **Play** để chạy thử.
4. Mở thư mục dự án trong Visual Studio Code. Mã C# nằm trong `Assets/Scripts`, các bài kiểm thử nằm trong `Assets/Tests`.

## Cấu hình ván chơi

Chọn `Assets/Settings/GameConfig.asset` trong Unity và chỉnh **Inspector** trước khi nhấn **Play**.

| Trường | Mặc định | Ý nghĩa |
|---|---:|---|
| Starting Money | 100 $ | Vốn ban đầu |
| Money Goal | 100.000 $ | Số dư để thắng, phải lớn hơn vốn ban đầu |
| Last Playable Day | 365 | Ngày cuối được chơi |
| Real Seconds Per Day | 300 | Số giây thực mỗi ngày ở tốc độ ×1 |
| Start Hour | 7 | Giờ bắt đầu ngày 1, từ 0 đến 23 |

Khi tải ván, game giữ số dư đã lưu và xét thắng thua theo cấu hình hiện hành.

## Thiết kế hướng đối tượng

| Nguyên lý | Ứng dụng tiêu biểu |
|---|---|
| Đóng gói | Ví và kho kiểm soát mọi thay đổi về số dư và số lượng vật phẩm. |
| Trừu tượng hóa | Nhà chính truy vấn số liệu tổng quan qua giao diện chung của từng phân hệ. |
| Kế thừa | Các loại cây trồng kế thừa cơ chế tưới nước, bón phân và sinh trưởng. |
| Đa hình | Cùng một thao tác thu hoạch cho kết quả khác nhau tùy loại cây. |

## Các nguyên lý SOLID

| Nguyên lý | Ứng dụng tiêu biểu |
|---|---|
| SRP – Đơn trách nhiệm | Tách việc hiển thị, xử lý nghiệp vụ và lưu trữ dữ liệu. |
| OCP – Mở rộng và đóng sửa | Có thể bổ sung quy tắc sản xuất cho nhóm vật nuôi mới mà vẫn giữ cơ chế quản lý chuồng. |
| LSP – Thay thế Liskov | Các minigame tuân theo cùng quy tắc bắt đầu, cập nhật và kết thúc lượt chơi. |
| ISP – Phân tách giao diện | Tách giao diện truy vấn đàn vật nuôi khỏi giao diện mua con giống. |
| DIP – Đảo ngược phụ thuộc | Dịch vụ lưu và tải dùng giao diện lưu trữ chung, độc lập với cách đọc ghi JSON. |

## Mẫu thiết kế

| Mẫu | Ứng dụng |
|---|---|
| Factory Method | Phân hệ Thực vật và Động vật tạo cây trồng và vật nuôi thông qua các lớp khởi tạo tương ứng với từng loại. |
| Type Object | Phân hệ Thực vật, Động vật và Kho quản lý đặc tính chung theo giống cây, loài vật nuôi và loại vật phẩm. |
| Observer | Phân hệ Thời gian thông báo các mốc giờ và ngày cho các phân hệ đã đăng ký. |
| Facade | Chợ tập hợp các thao tác mua bán vật phẩm và mua con giống. Nhà chính cung cấp thống kê nông trại, điều chỉnh tốc độ và lưu ván. |
| Template Method | Phân hệ Minigame dùng chung quy trình điều khiển lượt chơi, còn Cắt cỏ và Đập chuột có luật chơi riêng. |

## Xử lý ngoại lệ

Các tình huống nghiệp vụ thông thường như thiếu tiền, kho đầy hoặc chưa đủ điều kiện gieo hạt được xử lý bằng giá trị trả về.

| Ngoại lệ | Trường hợp phát sinh | Cách xử lý |
|---|---|---|
| `ArgumentNullException` | Thiếu đối tượng phụ thuộc bắt buộc. | Từ chối khởi tạo đối tượng. |
| `ArgumentException`<br>`ArgumentOutOfRangeException` | Tham số cấu hình hoặc dữ liệu khôi phục không hợp lệ. | Dừng khởi tạo nếu cấu hình sai. Khi tải, trả về `InvalidData` và giữ nguyên ván hiện tại. |
| `InvalidOperationException` | Cảnh thiếu cấu hình, trùng mã ô đất hoặc thiếu thành phần hiển thị. | `GameBootstrap` dừng khởi tạo và ghi nguyên nhân vào Console. |
| `InvalidSaveDataException` | Bản lưu hỏng, trùng mã ô đất hoặc chứa trạng thái cây không hợp lệ. | Từ chối tải, trả về `InvalidData` và giữ nguyên ván hiện tại. |
| `InvalidDataException` | Dữ liệu ghi vượt giới hạn 4 MiB. | Hủy ghi, giữ bản lưu cũ và trả về `InvalidData`. |
| `SerializationException`<br>`XmlException`<br>`FormatException`<br>`OverflowException` | Lỗi chuyển đổi dữ liệu hoặc giá trị vượt phạm vi biểu diễn. | Trả về `InvalidData`. Khi đọc JSON, `JsonSaveRepository` cũng nhận diện các lỗi này nếu Unity bọc chúng trong `TargetInvocationException`. |
| `IOException`<br>`UnauthorizedAccessException`<br>`SecurityException`<br>`NotSupportedException` | Lỗi đọc ghi tệp, thiếu quyền truy cập hoặc thao tác lưu trữ không được hỗ trợ. | Trả về `StorageError` khi lưu hoặc tải. Khi xem trước, ẩn thông tin bản lưu nếu không đọc được. |

`InvalidSaveDataException` là ngoại lệ do nhóm định nghĩa, kế thừa `BusinessException` để biểu diễn lỗi dữ liệu bản lưu.

## Kiểm thử

Các bài kiểm thử nằm trong `Assets/Tests`, gồm kiểm thử đơn vị (`Unit`) và kiểm thử tích hợp (`Integration`) cho từng phân hệ.

Trong Unity, chọn **Window → General → Test Runner → EditMode → Run All** để chạy cả 64 ca kiểm thử. Có thể lọc theo thành viên trong Test Runner.

| Thành viên | Thư mục | Số ca |
|---|---|---:|
| Vũ (`Vu`) | `Assets/Tests/Vu/Editor` | 34 |
| Vinh (`Vinh`) | `Assets/Tests/Vinh/Editor` | 30 |
| **Tổng** | | **64** |

Chạy `ExceptionIntegrationTests` trong Unity EditMode để kiểm tra bốn tình huống ngoại lệ do Vũ phụ trách. Hai ca dùng bản xem trước của cảnh để mô phỏng thiếu thành phần hiển thị hoặc ảnh cây trồng. Hai ca còn lại kiểm tra khả năng thử lại sau lỗi quyền truy cập hoặc bản lưu trùng mã ô đất.

## Hướng dẫn cài đặt và chơi game

### Cài đặt

Bản Windows 64-bit chạy trực tiếp sau khi giải nén, không cần cài Unity.

1. Vào [trang phát hành](https://github.com/Vithx06/Second-Spring-Game/releases), chọn vào bản phát hành mới nhất và tải `Second-Spring-Windows-x64.zip` trong mục **Assets**.
2. Giải nén toàn bộ gói và chạy `SecondSpring.exe` trong thư mục `Second-Spring-Windows-x64`. Giữ nguyên các tệp đi kèm.
3. Tại màn hình bắt đầu, chọn chơi ván mới hoặc tiếp tục ván đã lưu.

### Cách chơi

Bắt đầu với **100 $** lúc 07:00 ngày 1. Để thắng, hãy đạt số dư **100.000 $** trước 00:00 ngày 366.

| Khu vực | Thao tác |
|---|---|
| Chợ | Mua vật tư, con giống, bán sản phẩm và giao đơn hàng trong ngày. |
| Ruộng | Xới đất, gieo hạt, tưới từng giai đoạn và thu hoạch khi chín. |
| Chuồng và ao | Cho ăn đúng giờ, thu trứng, sữa hoặc thu hoạch con trưởng thành. |
| Nhà kho | Kiểm tra vật phẩm. Con giống mua ở chợ vào thẳng chuồng hoặc ao. |
| Nhà chính | Xem tổng quan, lưu ván và chọn tốc độ ×1, ×2 hoặc ×5. |

Ở tốc độ ×1, một ngày kéo dài **5 phút thực**. Minigame cắt cỏ mở lúc 06:00, đập chuột lúc 18:00.

## Lưu và tải ván

Trên Windows, game lưu một ván duy nhất trong thư mục cá nhân của người chơi.

`%USERPROFILE%\AppData\LocalLow\Team77\Second Spring\second-spring.json`

`%USERPROFILE%` là thư mục của tài khoản Windows đang đăng nhập.

- **Lưu** tại Nhà chính. Game ghi xong tệp tạm trước khi thay tệp chính.
- **Tải** từ màn hình bắt đầu. Game chỉ chuyển sang ván đã lưu khi khôi phục thành công toàn bộ dữ liệu.

## Demo với bản lưu mẫu

Bản lưu mẫu có sẵn cây trồng, vật nuôi và đơn hàng để trình diễn cách các phân hệ phối hợp.

### Nạp bản mẫu trên Windows

1. Dừng **Play** hoặc đóng game.
2. Nhấn **Win + R** và mở `%USERPROFILE%\AppData\LocalLow\Team77\Second Spring`. Tạo thư mục nếu chưa có.
3. **Sao lưu tệp hiện tại trước khi ghi đè.** Chép [`Demo/second-spring.json`](Demo/second-spring.json) vào thư mục vừa mở.
4. Chạy game và chọn **Tiếp tục ván đã lưu trước**.

Muốn chơi tiếp ván cá nhân, đóng game rồi chép lại tệp đã sao lưu.

<details>
<summary>Xem kịch bản demo và kết quả từng bước</summary>

**09:00 ngày 15 | 5.000 $ | 9 ô đã chín | 23 vật nuôi**

Giữ tốc độ ×1. Từ 09:00 còn khoảng 3 phút 8 giây thực trước khi chợ đổi đơn lúc 00:00.

| Bước | Thao tác | Kết quả |
|---|---|---|
| 1 | **Chợ → Đơn hàng → Giao hàng** | Kho có 7/10 lúa, chợ báo **Chưa đủ hàng**. |
| 2 | **Ô đất 01 → Thu hoạch** | Kho nhận 3 lúa, đủ 10 lúa. |
| 3 | Giao lại đơn tại chợ | Kho còn 0 lúa, ví tăng 160 $ lên **5.160 $**. |
| 4 | Cho gà ăn rồi thu trứng | Thức ăn gia cầm giảm từ 20 xuống 18, trứng tăng từ 12 lên 20. |
| 5 | Bán 8 trứng gà rồi mua 2 gà con | Ví còn **5.200 $**, chuồng có 8 con gà. |
| 6 | **Nhà chính → Lưu tiến trình**, xác nhận ghi đè rồi tải lại ván | Vẫn có 5.200 $, 8 con gà và đơn đã giao. |

</details>
