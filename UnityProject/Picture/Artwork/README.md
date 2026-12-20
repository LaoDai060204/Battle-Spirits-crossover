# Tranh thẻ bài

Thư mục này dùng cho PNG toàn cảnh đã được phép đưa vào trò chơi. Ví dụ `Picture/Artwork/26RBS03-X06.png`. Không thêm Cost, tên lá, viền hay mô tả. Game giữ nguyên tỷ lệ. Để tiết kiệm bộ nhớ khi mở Deck, có thể thêm bản nhỏ cùng tên trong `Preview`. Dùng PNG không quá 32 MiB mỗi tệp. Khởi động lại sau khi thay.

Thứ tự chọn ảnh trong ô nhỏ là Preview, toàn cảnh, rồi JPEG Restored, cuối cùng là PNG đóng gói trong Models hoặc Artwork theo mã lá. Inspector và Zoom Art bỏ qua Preview. PNG tùy chỉnh toàn cảnh thay cả bản dựng 4K. Mã ảnh thay thế trong Data/cards_Alt.json có ưu tiên cao hơn mã thẻ trong cùng thư mục. Nếu một ô được tái sử dụng khi kéo thanh bài thì ảnh cũ được ẩn hoặc thay bằng ảnh mới. View Original Print luôn dùng nguồn thẻ in riêng.

Ảnh ở đây được bỏ qua khi commit bằng Git. Khi build Win64, PublishContent chép ảnh khớp mã vào cạnh file chạy. Chỉ đặt ảnh có quyền phân phối vào đây. Để kiểm tra chạy `python Tools/Tests/verify_artwork.py` từ UnityProject.
