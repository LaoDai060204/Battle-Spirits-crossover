# Spirit summons

Đóng Unity và game. Trong bản clone ở nhánh `unity/crossover-6000-offline`, chạy từ UnityProject trước khi build.

```powershell
git pull --ff-only origin unity/crossover-6000-offline
git fetch origin media/summons-wmf-39cb37b
python Tools/Media/restore_movies.py
```

Không chuyển sang nhánh media. Script đọc gói tùy chọn từ Git cục bộ trước, rồi thử GitHub Raw nếu thiếu lịch sử. Không cần cài FFmpeg để cập nhật. Script so SHA-256, tự thay đúng bản cũ từ 8a2b8d8, khôi phục tệp thiếu hoặc rỗng và giữ video tùy chỉnh. Nếu thấy `Preserved`, kiểm tra tên được in ra. Muốn dùng bản chuẩn, di chuyển video tùy chỉnh ra thư mục khác rồi chạy lại script. Sau khi cập nhật, build lại để bản Windows nhận video mới.

Chọn SUMMON VIDEO, VFX / FULL và tốc độ thường để xem video khi triệu hồi trực tiếp. Mặc định SPIRIT 3D dùng mô hình. Sau phim, Spirit đứng trên thẻ ở sân.

Mỗi mã có một tệp MP4 H.264 Constrained Baseline, BT.709 limited, yuv420p 480 × 480, 24 fps, 40 khung hình, PTS = DTS từ 0, không B-frame, không có kênh âm thanh. Thay video bằng tệp cùng tên, hình vuông, dưới 4 giây. Phát bằng Unity VideoPlayer. Nếu thiếu video, không chuẩn bị được trong 1,4 giây hoặc phát lỗi, hoạt cảnh dùng mặt thẻ 2D. Trên sân vẫn dùng model nếu model hợp lệ.

Gói WMF dùng lại chuyển động từ 42 video gốc. Khi phát triển, kiểm tra gói bằng `python Tools/Tests/verify_media.py --require-movies` với FFmpeg và ffprobe. Dùng `python -B Tools/Tests/verify_movie_restore.py` để kiểm tra quy trình cập nhật ngoại tuyến.

Công cụ riêng `python -B Tools/Media/summon.py` dựng phim mới từ model Forge hiện tại trên Linux có g++, FFmpeg/libx264, NumPy và SciPy. Chỉ chạy ở bản sao thử nghiệm vì công cụ ghi đè video và kết quả sẽ không có cùng SHA-256 với gói đã phát hành.
