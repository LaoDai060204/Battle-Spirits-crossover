# Kiểm tra Windows x64

Dùng Unity Hub cài **6000.0.24f1**, Windows Build Support và kích hoạt Editor. Đóng phiên Editor đang mở dự án. Mở PowerShell trong UnityProject và chạy:

```powershell
.\BuildCheck.ps1
```

Với vị trí cài đặt riêng, truyền đường dẫn qua tham số `-Editor`. Script mở Unity ở batch mode, chạy kiểm tra tài nguyên, mô phỏng 320 trận, build Windows x64 và chạy bản vừa build với cờ `-clubSmoke`. Cần phiên Windows có màn hình và GPU. Không chạy với `-nographics`.

Bài kiểm tra gọi sự kiện của các nút Free Battle, Start Battle và Rematch. Hai bên dùng bot. Bài kiểm tra dùng bộ bài mặc định và bỏ qua việc ghi điểm, tiền và tiến độ. Mã thoát 0 kèm CLUB_SMOKE_PASS trong Logs/Smoke-*.log xác nhận đã mở trận thứ hai. Nếu quá 5 phút, script dừng tiến trình game do chính nó khởi chạy. Build nằm trong Builds/Windows-*/Crossover.exe.

Nếu chỉ cần build, dùng **Crossover → Build Windows x64**. Kiểm tra thủ công thêm ở 1080p và 4K trong Play Mode và Windows. Di chuột qua 6 nút, thử chọn và phóng to thẻ, xem viền Prism, chuyển nền, kéo hàng thẻ, thử công và thủ, nghe âm thanh khi bị mất Life. Kiểm tra tự động không xác nhận độ đẹp, độ chính xác của vùng bấm hay chất lượng âm thanh.

## Cấu hình

Git hiện cố định phiên bản và scene build. Các file ProjectSettings còn thiếu sẽ do Editor tạo trên máy mở dự án. Chưa có bản đầy đủ do 6000.0.24f1 xuất và kiểm chứng. Kiểm tra thay đổi trong ProjectSettings sau khi đóng Unity, đặc biệt Player, Quality, Graphics và Input. Không đưa Library, Logs, Builds hoặc UserSettings vào Git.
