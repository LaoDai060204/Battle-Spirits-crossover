# Hiển thị thẻ trên Unity 6000.0.24f1

Các prefab DeckCardTile và InspectorCardView, cùng bảng DeckPrint bên trái, ghép thẻ khi hiển thị. PrintFocus.cs tạo PrintedFace theo hệ tọa độ 1038 × 1516. Các ô trên thanh kéo ngang dùng lại thành phần khi đổi lá.

- **Khung** dùng ba texture trong `Assets/Texture/Resources/BSC/PrintFace`. Inlay nhận màu của lá, Filigree tạo viền vàng và bảng tên, Jewel vẽ biểu tượng.
- **Tranh** lấy từ Picture/Artwork nếu có, sau đó dùng ảnh có sẵn trong Restored. Dự án không thay ảnh thẻ in, không tạo lại tranh trong lần sửa này.
- **Chữ** hiển thị ngay từ khi tạo thẻ. Tên, loại, Cost, số giảm phí, Lv, Core, BP, độ hiếm, mã và hiệu ứng lấy từ dữ liệu game. Nội dung có thể khác chữ trên bản in. Trong bảng lớn, cuộn phần hiệu ứng để đọc tiếp. Bấm vào tranh bên trái hoặc chọn View Original Print để xem bản in đầy đủ.
- **Chỉnh bộ bài** bằng cách bấm thẻ trong lưới để chọn. Dùng dấu trừ hoặc cộng ngay bên dưới để thay đổi một bản. Chọn lá khác để chuyển điều khiển. Trong Rails dùng hai nút dưới lá giữa mỗi hàng. Giới hạn 3 bản cùng tên và 60 lá mỗi bộ. Undo khôi phục một lần sửa.
- Chạy `python Tools/Tests/verify_card_layers.py` và `./PlayCheck.ps1`. Kiểm tra thẻ có tên dài, Magic, Nexus và Spirit, rồi đối chiếu bản in ở 1080p và 4K.

- Bản dựng AI lấy mẫu từ phần tranh của thẻ in trong Cards. AI tái tạo nền, phần tranh dưới huy hiệu và các chi tiết trong từng ô của 7 bảng tham chiếu. Tranh tái dựng có thể khác bản in về nét mặt, màu, trang bị hoặc bối cảnh. Bản gốc vẫn mở bằng View Original Print.
- Inspector và hiệu ứng dùng ảnh xem trước 960 × 682 từ Assets/Texture/Resources/BSC/Restored. Zoom Art trong Details và trong trận tải riêng JPEG 3840 × 2730 từ Assets/StreamingAssets/BSC/Restored4K trên Windows. 3840 là chiều dài ảnh xuất sau nội suy, không phải độ chi tiết nguyên bản. JPEG này giữ tỷ lệ gần với khung minh họa. Tắt bảng xem để giải phóng texture lớn. Hiển thị ảnh xem trước khi bản lớn không tải được.
- PNG tùy chỉnh trong Picture/Artwork được ưu tiên. Nếu không tìm thấy bản dựng, dùng Models cho Spirit và Artwork cho Magic hoặc Nexus. Không dùng lại UV từ bản in.
- Chạy `python Tools/Tests/verify_artwork.py` để kiểm tra tệp, sau đó kiểm tra đổi lá, đóng bảng khi đang tải và mở lại Zoom Art ở 1080p và 4K trong Unity.
- Chỉnh Family và Rarity trong `Assets/Resources/BSC/CardPresentation.json`. Family là tên tiếng Anh hiển thị, không thay điều kiện luật. Rarity lấy từ ký hiệu trên ảnh. Bốn màu hiện tại dùng các vị trí 0 đến 3, bảng màu trình bày dành sẵn 4 cho trắng và 5 cho vàng.
- Dữ liệu luật nằm trong Catalog. Bản địa hóa dùng Data/locales/en-US/cards.json khi locale là en-US. Thay ảnh qua Picture/DIY như trước. Mặt thẻ dùng mipmap, lọc trilinear và không nén. PNG nguyên bản chỉ dùng trong màn xem bản in. Số lượng và chữ KEY nằm dưới mặt thẻ.
- Lần mở đầu, Editor tìm gói TMP Essential Resources trong uGUI và nhập nếu thiếu TMP Settings. Nếu chưa có, dùng Window > TextMeshPro > Import TMP Essential Resources rồi mở lại dự án. Thư mục tài nguyên TMP có thể xuất hiện trên máy sau khi nhập. Font nguồn tùy chọn nằm tại Assets/Fonts/Resources/BSC/InterfaceFont.ttf. Khi không có font riêng, dùng LegacyRuntime của Unity. Atlas SDF động 2048, cỡ mẫu 90, padding 6. Thiếu tài nguyên TMP sẽ dùng chữ uGUI dự phòng.
- Chạy `python Tools/Tests/verify_card_layers.py` để kiểm tra bảng 61 lá và cấu trúc prefab. Chạy `./PlayCheck.ps1` trên laptop. Kiểm tra bằng mắt ở 1920×1080 và 3840×2160, nhất là tên dài, cuộn đến dòng cuối, đổi lá khi cuộn Rails, xoay thẻ mệt, bài foil và góc bấm để xem bản in.
