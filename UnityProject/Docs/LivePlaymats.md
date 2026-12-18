# Nền thời gian thực cho Unity 6000.0.24f1

Mở **Customization → Playmats** và chọn một trong 12 sân. Các sân 01–04 có vòng đá xoay, 05–08 có lưới phối cảnh và sóng sáng, 09–12 có cực quang phản chiếu. Trận đấu dùng sân đã chọn, giảm độ sáng để dễ đọc thẻ. Menu dùng chủ đề riêng.

Nhấn **Background** trong Customization để đổi chất lượng. Game lưu lựa chọn trên máy.

| Mức | Bề mặt nền | Nhịp vẽ nền tối đa | Số hạt tối đa |
| --- | --- | --- | --- |
| Lite (mặc định) | 800 × 450 | 20 FPS | 24 |
| Full | 1280 × 720 | 30 FPS | 72 |
| Static | 960 × 540 | Vẽ lại khi đổi nền hoặc mất bộ đệm | 0 |

Chỉ lớp nền dùng giới hạn này. Hình thẻ, chữ, nút và hiệu ứng kỹ năng nằm ở các lớp riêng. Nếu máy thiếu hỗ trợ shader, game dùng lưới tam giác dự phòng.

## Cách triển khai

- Assets/BattleSpiritsCrossover/Resources/BSC/LivePlaymat.shader vẽ nền bằng GPU.
- Scripts/UI/LivePlaymat.cs dùng chung một RenderTexture, tạo AnimationClip cho quầng sáng và dừng chuyển động nền ở Static.
- Scripts/UI/PlaymatDust.cs dùng Particle System mô phỏng hạt, tái sử dụng bộ đệm và đưa hạt lên Canvas qua một MaskableGraphic.
- Để kiểm tra trên laptop, chuyển qua ba mức, vào trận, mở xem thẻ và trở lại menu. Dùng Profiler so sánh thời gian GPU và bộ nhớ sau nhiều lần chuyển cảnh.

## Dọn dữ liệu MotionHD cũ

Git không tự xóa tệp đã tạo riêng trên máy. Sau khi cập nhật và đóng Unity, nếu muốn lấy lại dung lượng, chỉ xóa các tệp Club-01.bsc đến Club-12.bsc cùng tệp .sha256 tương ứng trong UnityProject/MotionHD. Giữ bản sao nếu còn dùng phiên bản cũ. Bốn tệp nền chiếm khoảng 6,72 GB, cả mười hai khoảng 20,16 GB theo hệ thập phân.
