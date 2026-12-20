# Giao diện 4K và ảnh Spirit

Dùng Unity 6000.0.24f1. Mở Assets/Scenes/Boot.unity. Trong Game View, chọn 3840 × 2160 và xem ở Scale 1x để kiểm tra từng pixel. Khi chơi trên laptop, bạn có thể giữ độ phân giải gốc của màn hình. Game không đổi thiết lập màn hình Windows.

Canvas giữ bố cục 16:9 và căn giữa khi màn hình rộng hoặc hẹp hơn. Ở 3840 × 2160, mỗi đơn vị bố cục ứng với 2,4 pixel. Lớp nền có độ phân giải riêng để giảm tải GPU. Xem [các mức chất lượng](LivePlaymats.md).

## Xem và thay ảnh

1. Mở Deck Builder, vào Edit Deck, rê chuột lên lá rồi bấm ảnh lớn bên trái. Màn đọc mở ở chế độ Fit. Bấm Details để đọc hiệu ứng dưới dạng chữ riêng. Chế độ 1:1 hiển thị mỗi pixel ảnh đã nhập bằng một pixel đầu ra. Kéo để đọc chữ, cuộn để phóng to quanh con trỏ hoặc chọn Fit và 2X. Màn đọc không có lớp phản chiếu.
2. Tìm mã thẻ trong [CardAssets.csv](CardAssets.csv). Bảng ghi lại kích thước tệp gốc của phiên bản này. Tên tiếng Anh và thông số nằm trong Assets/Resources/BSC/Catalog.json. Chữ in sẵn trên PNG chỉ đổi khi bạn thay ảnh.
3. Để thay mặt thẻ, dùng PNG có cùng mã trong Assets/Texture/Resources/BSC/Cards. Ví dụ với Scud Beast, thay Cards/26RBS01-003.png. Nên giữ tỷ lệ rộng/cao khoảng 0,685 và dùng bản gốc rõ chữ. Muốn có nhiều chi tiết hơn khi phóng lớn cần ảnh nguồn lớn hơn. Không ghi đè các tệp .meta.
4. Texture cho mô hình 3D nằm ở Assets/Texture/Resources/BSC/Models. Thay đúng mã PNG nền trong suốt. Muốn đổi tư thế hoặc bố cục, cập nhật các mốc trong Tools/Sculpt.py rồi chạy python Tools/Sculpt.py và python Tools/Tests/verify_sculpt.py. Ảnh ở Picture/Closeup chỉ thay phần minh họa riêng, không thay lưới đã dựng.
5. Unity tự xử lý ảnh khi nhập. Nếu ảnh cũ chưa đổi, chọn Crossover → Art → Reimport cards and models. Giới hạn nhập là 4096 pixel cho cạnh dài. Mặt bài không nén để giữ chữ, model dùng nén chất lượng cao và giữ alpha. Trong Editor và bản build, mặt bài đóng gói dùng RGBA32 với mipmap và lọc trilinear. Shader PrintClarity kết hợp bốn mẫu trong mỗi điểm ảnh và tăng nhẹ tương phản cục bộ lúc thu nhỏ. Chế độ đọc 1:1 giữ nguyên mẫu ảnh. Cấu hình này có thể tăng bộ nhớ đồ họa.

## Sàn đấu

SPIRIT 3D là mặc định. Khi triệu hồi, mô hình có xương xuất hiện rồi đứng trên lá bài. Khi REST, lá bài xoay và mô hình vẫn hiện. SUMMON VIDEO phát phim trước khi hiện mô hình. Đổi sang CARD ONLY ở menu chính hoặc trong trận nếu cần giảm tải. Bản cập nhật bỏ lựa chọn ảnh phẳng cũ một lần và ghi nhớ các lựa chọn mới.

Nếu chỉ thấy ảnh nổi, kiểm tra Console với từ khóa BSC Spirit 3D unavailable để biết lỗi shader, dữ liệu xương hoặc bộ nhớ đồ họa.

## Kiểm tra thủ công

Thử kéo thẻ ở 1920 × 1080 và 3840 × 2160, đổi giữa Fit và 1:1, rồi thử kéo một Spirit xuống sân, chọn, tấn công và đổi sang CARD ONLY. Các thao tác này cần kiểm tra trong Unity trên máy chơi.

## Mẫu 3D theo tranh thẻ

[Xem chính diện](SpiritRoster.jpg) và [góc nghiêng 36 độ](SpiritAngle.jpg). Đây là ảnh dựng thử bằng Blender. Lưới có mặt trước, mặt lưng, đường nối và trọng số xương. Hoa văn, khuôn mặt và tỷ lệ nhìn từ trước lấy từ ảnh minh họa. Phần bị che và chi tiết lưng là ước lượng. Một số tranh bị cắt ngang thân nên không có đủ chân tay. Hoạt ảnh dùng khớp đầu và thân, chưa có khớp điều khiển môi và mắt.
