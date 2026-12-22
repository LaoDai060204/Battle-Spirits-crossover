# Kiểm tra Windows x64

Dùng Unity Hub cài **6000.0.24f1**, Windows Build Support và kích hoạt Editor. Đóng phiên Editor đang mở dự án. Mở PowerShell trong UnityProject và chạy:

```powershell
.\PlayCheck.ps1
```

### Đối chiếu giao diện bằng ảnh của bản Windows

Chạy `.\PlayCheck.ps1 -VisualReview` để yêu cầu cửa sổ 1920×1080 và lưu 14 ảnh PNG vào `Logs/Visual-<thời gian>/` trong lần kiểm tra bản Windows. Cờ này cũng dùng được với `.\BuildCheck.ps1`. Chỉ bản game chạy kiểm thử mới chụp khung hình. Ảnh nằm trên máy và không tự tải lên GitHub.

Đối chiếu `DeckEdit.png`, `DeckRails.png` và `Inspector.png` với ảnh mẫu trong `Game Interface/`. Kiểm tra chữ, huy hiệu và nút ±. Dùng `Opening.png` và `Field.png` để soi vị trí hai chân dung, vùng Life, hàng bài và thanh lệnh. So sánh cùng một thế cờ trong `Field.png`, `FieldInspector.png` và `FieldGlossary.png` để kiểm tra tranh, phần chữ và khả năng quan sát sân khi đọc hiệu ứng. Bảy ảnh còn lại ghi lại menu, danh sách deck, chọn đối thủ, kết quả, tùy chỉnh, shop và mở gói.

Xem các dòng `BSC_VISUAL` trong log Smoke để biết độ phân giải thực tế. Unity có thể thu cửa sổ trên màn hình nhỏ. Script kiểm tra sự hiện diện của ảnh, còn độ sắc nét và bố cục cần đối chiếu bằng mắt.

Để kiểm tra đường dẫn trước khi chạy, dùng `.\Tools\Tests\ResolveUnity.ps1`. Script tìm trong cấu hình Hub, Registry và các thư mục cài đặt thường gặp trên ổ cứng. Nếu chưa tìm thấy, mở Unity Hub → Installs → 6000.0.24f1 → Show in Explorer. Truyền đường dẫn thật của Unity.exe qua `-Editor` hoặc đặt biến môi trường `BSC_UNITY_EDITOR`. Tham số trực tiếp được ưu tiên.

```powershell
# Ví dụ khi cài trên ổ D
.\PlayCheck.ps1 -Editor 'D:\Unity\Hub\Editor\6000.0.24f1\Editor\Unity.exe'
```

 Script mở Unity ở batch mode, chạy kiểm tra tài nguyên, mô phỏng 320 trận, build Windows x64 và chạy bản vừa build với cờ `-clubSmoke`. Cần phiên Windows có màn hình và GPU. Không chạy với `-nographics`.

PlayCheck gọi CheckCompilation.ps1, chạy Play Mode trong Boot rồi gọi BuildCheck.ps1 để build và mở Crossover.exe. Đóng Editor trước. Nếu cần gói video, chạy `python Tools/Media/restore_movies.py` trước khi build.

Hai lượt kiểm tra chờ Addressables, đọc Spine và kiểm tra 42 mesh. Luồng tự động gọi sự kiện nút ở Menu, Deck Builder, Edit Deck, Free Battle, Start Battle, Rematch và Customization. Kiểm tra thêm TEST HAND, REDRAW, mở gói, REVEAL ALL và RESET trong Battle Suki Quiz. Hai bot dùng bộ mẫu. Replay dùng hai khung đầu của Demo.json qua hàm Jump. Không ghi tiến độ. Bài kiểm tra bỏ qua thoại, phim và thao tác chuột vật lý.

Đọc Logs/Play-*.log và Logs/Smoke-*.log. Mỗi lượt cần mã thoát 0 và CLUB_SMOKE_PASS. CLUB_SMOKE_AVG_FPS đo trung bình toàn luồng kể cả tải, không phải FPS riêng trong trận. Thời gian chờ cho Editor là 15 phút, cho game là 5 phút. Các bản build nằm trong Builds/Windows-*/Crossover.exe.

Nếu chỉ cần build, dùng **Crossover → Build Windows x64**. Kiểm tra thủ công thêm ở 1080p và 4K trong Play Mode và Windows. Di chuột qua 6 nút, thử chọn và phóng to thẻ, xem viền Prism, chuyển nền, kéo hàng thẻ, thử công và thủ, nghe âm thanh khi bị mất Life. Kiểm tra tự động không xác nhận độ đẹp, độ chính xác của vùng bấm hay chất lượng âm thanh.

## Cấu hình

ProjectSettings dùng Unity **6000.0.24f1 (11fa355cd605)**, scene Boot, Built-in Render Pipeline, Linear, chất lượng High trên Windows, cả hai hệ thống nhập liệu và LivePlaymat trong Always Included Shaders. Canvas luôn dùng một Input Module theo ký hiệu biên dịch. Game ưu tiên độ phân giải gốc của màn hình ở chế độ cửa sổ toàn màn hình.

Bộ thông số nền dựa trên [ExampleProject cùng phiên bản Editor](https://github.com/sschoener/unity-unmanaged/tree/68ea58f981c82d79735dbb2664777d2e61579d65/ExampleProject/ProjectSettings), đã điều chỉnh cho dự án này. Cấu hình của package Entities và Code Coverage không nằm trong dự án. Chưa mở lại bằng Editor trên Windows.

Nếu máy đã tự sinh ProjectSettings và Git báo tệp cục bộ sẽ bị ghi đè, hãy giữ nguyên thư mục cũ và clone nhánh vào thư mục mới. Company Name và Product Name mới có thể khiến PlayerPrefs cũ chưa hiện ra. Không xóa dữ liệu cũ.
