# Second Spring · Prototype tích hợp

Mở `Scenes/integrated_prototype.unity` bằng Unity **6000.6.8f1** và nhấn **Play**. Scene có bản đồ và tài nguyên hình ảnh từ hai bản thử, với một đồng hồ, kho và ví chung.

Các ảnh của scene nằm trong `Art/`. Chọn **Integrated Farm** trong Hierarchy và bấm asset **Artwork** trong trường **Art** để chỉnh atlas cây trồng, ảnh vật nuôi, ảnh giao diện hoặc ảnh hiệu ứng phong cảnh. Các công trình và lớp bản đồ có sprite riêng trên từng `SpriteRenderer`.

`Art/References/` gom ảnh tham chiếu gốc của bản đồ (`game_layout.png`), bảng hình vật nuôi (`asset_animals.png`) và ba ảnh nguồn của Vũ (`PixelFarmAtlas.png`, `FarmItemBags.png`, `FarmCoin.png`). Scene tích hợp dùng trực tiếp ba ảnh nguồn của Vũ trong thư mục này.

## Chơi thử

- Chọn một ô đất để mở thanh công cụ. Chọn cuốc, rồi bấm hoặc giữ chuột trái và rê qua các ô đất. Sau khi xới xong, chọn gói giống và gieo. Tưới ở từng giai đoạn, thu hoạch khi cây chín và xới lại để dọn tàn dư. Phân bón áp dụng cho một ô khi nhả chuột.
- Bấm chuồng hoặc ao để mua giống, cho ăn và thu sản phẩm. Trong chợ có mục **Mua con giống** để mua nhiều con cùng lúc. Thức ăn được lấy từ kho và sản phẩm thu được đưa vào kho để bán.
- Mở **Trò chơi nhỏ** hoặc nhận lời mời trên bản đồ. Câu cá lấy cá trưởng thành từ ao và đưa vào kho. Thắng đập chuột nhận phân bón dùng được trên ruộng.
- Vào **Nhà chính** để chỉnh âm lượng hoặc chọn tốc độ thử `×1`, `×2`, `×5`. Tốc độ này chỉ ảnh hưởng đồng hồ nông trại.

Phiên thử bắt đầu với 1.000 xu và một ít giống, phân, thức ăn. Đóng Play Mode sẽ đặt lại dữ liệu. Scene mở trực tiếp trong Editor. Scene tích hợp đã được đặt đầu danh sách Build Settings; scene thử của Vinh vẫn được giữ phía sau.

## Nối Model v3

- `SecondSpring.Integration` tham chiếu `SecondSpring.Runtime` trong `Assets/Scripts`, dùng trực tiếp Model cây trồng, kho, ví, chợ và thời gian v3. Không dùng bản sao Model cây/kho trong `Prototypes/Shared`.
- `IntegratedPrototypeSession` tạo một `Inventory`, `Wallet`, `GameClock` dùng chung. `FarmingService` và `ShopFacade` dùng cùng các đối tượng đó; mua giống, gieo, thu hoạch, bán và thức ăn chuồng đều tác động lên cùng kho.
- `IntegratedPlot` nối mỗi ô với `FarmPlot` có ID riêng. `IntegratedPrototypeView` nhận click/rê và cập nhật hình; không gắn thêm `PlantSystemController` vào scene này để tránh hai vòng cập nhật độc lập.
- `ItemType` dùng xuyên suốt kho và chợ; sản phẩm các loài cá gom thành `ItemType.Fish` theo v3. 300 giây thực = một ngày ở ×1; ×2/×5 do `GameClock.SetSpeed` xử lý.
- Chuồng/ao và minigame hiện giữ hành vi prototype của Vinh qua adapter riêng trong `Legacy`/`LegacyGames`; **chưa thay bằng AnimalService/MinigameManager v3 và chưa nối SaveManager**. Thư mục `Scripts/Minigames` vẫn thuộc assembly prototype cũ qua asmref để các scene thử cũ hoạt động độc lập.
