# Second Spring — Game mô phỏng nông trại

**Bài tập cuối kỳ: Lập trình hướng đối tượng — MI4090**  
Nhóm 77 | Mã lớp 174373 | Học kỳ 20261

Người chơi xây dựng trang trại bằng trồng trọt, chăn nuôi và mua bán để tích lũy vốn khởi nghiệp. Dự án tập trung vào thiết kế và cài đặt hướng đối tượng bằng C# trong Unity.

| Thành viên | MSSV | GitHub | Phần phụ trách |
|---|---|---|---|
| Đinh Thế Vinh | 202419017 | Vithx06 | Chăn nuôi, thời gian, minigame, nhà chính và lưu/tải |
| Phạm Đình Vũ | 202419021 | dinhvu07112k6-cmyk | Trồng trọt, kho vật phẩm, ví tiền và chợ |

## Trạng thái dự án

Dự án đang phát triển theo đặc tả v3. Scene chính là `Assets/Scenes/MainFarm.unity`, hiện đã nối trồng trọt, kho vật phẩm và đồng hồ game cùng phần giao diện tương ứng.

Các phân hệ còn lại đã có khung thư mục và file trong Model để triển khai tiếp. Game chưa có luồng chơi hoàn chỉnh từ mua giống đến bán sản phẩm; kho khởi đầu trống và chợ chưa được nối vào scene chính. Lưu/tải toàn bộ ván cũng chưa hoàn thành.

Các bản prototype được giữ riêng để tham khảo và thử nghiệm. Chức năng chạy được trong prototype không đồng nghĩa với việc đã được tích hợp vào game chính. `Assets/Tests` trên repository hiện có 10 Unit Test và 10 Integration Test của Vinh cho Model, chạy bằng NUnit ở Edit Mode.

## Mở và chạy dự án

1. Cài Unity Editor **6000.6.8f1** qua Unity Hub. Phiên bản của project được ghi trong `ProjectSettings/ProjectVersion.txt`.
2. Clone repository về máy.
3. Trong Unity Hub, chọn **Add project from disk**, trỏ tới thư mục gốc chứa `Assets`, `Packages` và `ProjectSettings`.
4. Mở project và chờ Unity import tài nguyên, khôi phục các package.
5. Mở `Assets/Scenes/MainFarm.unity`, kiểm tra Console rồi nhấn **Play** để thử scene hiện tại.

Danh sách scene trong cấu hình build hiện vẫn chọn bản thử VinhPrototype. Cần cập nhật danh sách này khi đóng gói game chính.

## Cấu trúc thư mục

Cây dưới đây liệt kê các thư mục chính và một số file cần biết. File `.meta`, thư mục do Unity sinh ra và các file cấu hình chi tiết được lược bớt.

```text
Second-Spring-Game/
├── Assets/
│   ├── Art/                      # Hình ảnh và sprite sheet
│   │   ├── Animals/
│   │   ├── Backgrounds/
│   │   ├── Buildings/
│   │   ├── Decoration/
│   │   ├── Effects/
│   │   ├── Items/
│   │   ├── Minigames/
│   │   ├── Plants/
│   │   └── Water/
│   ├── Audio/                    # Nhạc và hiệu ứng âm thanh
│   ├── Data/                     # Dữ liệu cấu hình game
│   ├── Editor/                   # Công cụ hỗ trợ trong Unity Editor
│   ├── Prefabs/                  # Đối tượng Unity dùng lại
│   ├── Prototypes/               # Các bản thử riêng
│   │   ├── IntegratedPrototype/
│   │   ├── VinhPrototype/
│   │   └── VuPrototype/
│   ├── Scenes/
│   │   └── MainFarm.unity        # Scene chính
│   ├── Scripts/                  # Code game chính
│   │   ├── Controllers/          # Các file Controller đặt trực tiếp tại đây
│   │   ├── Model/                # Chia theo nghiệp vụ
│   │   │   ├── Animals/
│   │   │   ├── Economy/
│   │   │   ├── Inventory/
│   │   │   ├── MainHouse/
│   │   │   ├── Minigames/
│   │   │   ├── Plants/
│   │   │   ├── Save/
│   │   │   ├── Shop/
│   │   │   └── Time/
│   │   └── Views/                # Các file View và helper hiển thị
│   ├── Settings/                 # Cấu hình đồ họa, input và build của Unity
│   └── Tests/                    # Unit và Integration dùng NUnit; System chưa có test
│       ├── Unit/
│       ├── Integration/
│       └── System/
├── docs/
│   ├── design/                   # Sơ đồ lớp, đặc tả và bố cục game
│   ├── development/              # Kiến trúc và hướng dẫn phát triển
│   ├── gameplay/                 # Tài liệu nghiệp vụ và luật chơi
│   └── testing/                  # Tài liệu kiểm thử
├── Packages/
│   ├── manifest.json            # Danh sách package
│   └── packages-lock.json       # Phiên bản package đã chốt
├── ProjectSettings/              # Cấu hình project Unity
│   └── ProjectVersion.txt        # Phiên bản Unity Editor
├── .gitignore
├── CONTRIBUTING.md
├── LICENSE
└── README.md
```

## Làm việc với repository

Giữ file `.meta` đi cùng asset khi đổi tên hoặc di chuyển để bảo toàn tham chiếu trong Unity. Các thư mục `Library`, `Temp`, `Logs`, `UserSettings` và file project do Unity hoặc IDE sinh ra được bỏ qua trong Git.

Quy ước đóng góp được ghi trong `CONTRIBUTING.md`. Dự án sử dụng giấy phép MIT, nội dung nằm trong `LICENSE`.
