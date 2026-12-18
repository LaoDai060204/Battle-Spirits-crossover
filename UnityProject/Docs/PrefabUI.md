# Giao diện prefab cho Unity 6000.0.24f1

Thư mục gốc là `Assets/BattleSpiritsCrossover/Resources/BSC`. Mở từng prefab bằng Prefab Mode. Các màn hình dùng chung Canvas 1600 × 900, căn giữa và giữ khung hình 16:9. Kích thước tham chiếu không giới hạn độ phân giải đầu ra.

| Khu vực | Prefab chính |
| --- | --- |
| Canvas, vùng cắt và EventSystem | UI/Canvas |
| Menu và nhân vật | MainMenu, UI/Hero, UI/Chrome |
| Cốt truyện | UI/Story, UI/Dialogue |
| Chọn đối thủ và giải đấu | UI/FreeBattle, UI/Ranked |
| Danh sách deck và sửa bài | UI/DeckEditor, UI/Edit, UI/Rail |
| Cửa hàng | UI/Shop, UI/PackOpening, UI/Reveal |
| Tùy chỉnh và nền | UI/Customization, UI/LiveBackdrop |
| Sàn đấu | UI/Battle, UI/SideHud, UI/HandFan, UI/FieldSpirit |
| Công, thủ và Flash | UI/Commands, UI/Reactions, UI/TargetPicker, UI/EffectPanel |
| Cận cảnh và tác động | UI/CutIn, UI/Impact, UI/Overlay, UI/SetupEffects, UI/LoadSignatures |
| Xem thẻ | CardView, UI/Inspect, UI/Inspection, UI/CardReader |
| Hộp thoại | UI/Modal, UI/Guide, UI/Pause, UI/RemoveCore |
| Kết quả | UI/Result |
| Kiểm tra bot và hiệu ứng | UI/TrialRoom, UI/Benchmark, UI/EffectGallery, UI/SignatureGallery |

## Chỉnh giao diện

- Chỉnh RectTransform, font, cỡ chữ và các lớp của nút trực tiếp trong prefab. Ví dụ, mở MainMenu, chọn Btn_FREE_BATTLE để di chuyển và mở Caption để chỉnh chữ. Chỉnh UI/Hero riêng cho khung nhân vật dùng chung.
- Các tên con là khóa liên kết với C#. Khi đổi tên, cập nhật cả đường dẫn trong Scripts/UI hoặc Scripts/Effect. Giữ CanvasRenderer trên các thành phần Graphic. Không xóa Prism khỏi CardView.
- Một số prefab chứa nhiều trạng thái loại trừ nhau hoặc mẫu lặp. Trong Prefab Mode chúng có thể chồng lên nhau. Những kích thước ban đầu bằng 0 nhận thêm chiều rộng hoặc chiều cao từ dữ liệu lúc chạy. Với các mẫu lặp, RectTransform là mốc gốc và mã cộng độ lệch của từng bản sao.
- PrefabViews.cs nạp mẫu, sử dụng con có sẵn trên trang và tạo bản sao cho phần tử lặp. Arena liên kết nút, dữ liệu thẻ, màu đội, text động và chuyển động. Độ nghiêng, số lượng thẻ trên tay, vị trí mục tiêu, Input Module và hạt vẫn được tính lúc chạy. Mở Boot.unity trong Play Mode để xem toàn bộ bố cục đã ghép.
- Chọn **Crossover → Validate UI prefabs** để kiểm tra script bị thiếu, CanvasRenderer, Caption, Canvas và các khóa liên kết. Bước này cũng nằm trong quy trình build Windows.
