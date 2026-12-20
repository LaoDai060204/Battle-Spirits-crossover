# Chơi và kiểm tra bản Club

Dùng Unity 6000.0.24f1. Mốc đã qua Play Mode và Win64 trước đợt thay đổi này là `110cc5b`. Nhánh `backup/stable-win64-20261220-110cc5b` giữ nguyên mốc đó.

## Bắt đầu

- Chọn **How to Play** để vào bốn bài thực hành. Bấm **Rules** để xem lại luật. Bài thứ hai yêu cầu nâng Spirit lên Lv2 trước khi thắng.
- Từ **Story Mode**, chọn **Battle Suki Quiz**. Mỗi trong 12 thế cờ và 4 bài thực hành thưởng 300 G khi thắng lần đầu trên hồ sơ hiện tại. **Reset** khôi phục thế cờ. Hoàn thành trong lượt hiện tại.
- Ở vòng 6 **Local League**, có thể chọn **Tag Final**. Chọn deck đầu bằng nút tên deck, sau đó chọn deck thứ hai. Đánh bại Toya rồi Miyabi trong hai trận liên tiếp. Chỉ nhận thưởng chung kết sau khi thắng cả hai. Bỏ qua trận thứ hai sẽ mất tiến độ chuỗi. Mỗi trận có replay riêng nếu bật ghi trận.
- Trong **Deck Style → Avatars**, chọn giọng và màu banner. **Save to Deck** lưu cùng sân, sleeve và avatar cho deck đang chọn. **Apply Global** thay mặc định và xóa tùy chỉnh của deck hiện tại.
- **Smart** ưu tiên lần xuất hiện đầu tiên của mỗi loại Spirit ở mỗi bên, lá KEY và X-Rare. **Fast** hoặc chế độ hiệu ứng nhẹ bỏ qua màn mở trận. KEY vẫn được ưu tiên trong Fast.

## Kiểm tra bản mới

Đóng Unity Editor rồi chạy `./PlayCheck.ps1` từ UnityProject trong PowerShell. Script kiểm tra biên dịch, Play Mode, build Windows và chạy thử EXE. Chế độ tự kiểm tra bỏ qua phim mở trận và thoại, không ghi tiến độ. Cần kiểm tra riêng các bước sau trên máy thật.

1. Chơi Free Battle ở 1080p và 4K. Kiểm tra hai chân dung, khay Life, tiếng Core, nút chuột phải và các tooltip. Kiểm tra lại ở Fast.
2. Đặt Soul Core lên Spirit, dùng Soul Magic và nhận sát thương khi còn 3 Life. Kiểm tra tiếng vỡ, nhạc, chân dung và tương tác sau hiệu ứng.
3. Đổi deck và mở lại game để kiểm tra thiết lập riêng. Triệu hồi KEY hai lần và một Spirit thường hai lần.
4. Chơi lại cùng một bài để kiểm tra thưởng một lần. Kiểm tra Tag Final khi thắng, thua và rời giữa hai trận.

Bản này dùng chuyển động UI và thay đổi khung hình chân dung hiện có. Không có bộ hình biểu cảm mới. Các đoạn chuyển cảnh dùng đồ họa trong game và thoại có sẵn.
