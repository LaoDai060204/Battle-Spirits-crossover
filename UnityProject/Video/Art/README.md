# Spirit summons

Chọn SUMMON VIDEO, VFX / FULL và tốc độ thường để xem video khi triệu hồi trực tiếp. Mặc định SPIRIT 3D dùng mô hình. Sau phim, Spirit đứng trên thẻ ở sân.

Mỗi mã có một tệp MP4 H.264 yuv420p 480 × 480, 24 fps, 40 khung hình, không có kênh âm thanh. Thay video bằng tệp cùng tên, hình vuông, dưới 4 giây. Phát bằng Unity VideoPlayer. Nếu thiếu video, không chuẩn bị được trong 1,4 giây hoặc phát lỗi, game quay về hoạt cảnh mô hình 3D.

Tái tạo từ mô hình Forge bằng python -B Tools/Media/summon.py trên Linux có g++, FFmpeg/libx264, NumPy và SciPy. Công cụ ghi đè video mặc định. Chạy python Tools/Tests/verify_media.py để kiểm tra gói mặc định.
