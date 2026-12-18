# Hiệu ứng trận đấu • Unity 6000.0.24f1

Vào Free Battle, chọn đối thủ rồi mở **Menu → Effects** trong trận. Bấm tên hiệu ứng để xem thử trên nền tối. Game tạm dừng khi bảng này mở. Chọn **VFX / Light** để giảm số hạt và giới hạn cập nhật lớp hiệu ứng ở 30 lần mỗi giây. **Full** cập nhật tối đa 60 lần mỗi giây. Nút Back đóng bảng và tiếp tục trận.

## Chỉnh trong Inspector

Trong Project, mở **Assets/AssetBundles/Duel/Effects** rồi chọn một tệp .asset. Chỉnh Tint (màu), Duration (giây), Radius (đơn vị trên sân 1600 × 900), Count (số hạt hoặc đoạn vệt), Team Blend (độ pha màu theo sự kiện), Volume và Pitch (Hz). Guard và Highlight dùng hình cố định. Đổi Pitch trước khi vào Play vì game lưu âm thanh đã tạo. Không đổi Cue nếu chỉ muốn chỉnh hình.

| Thư mục | Tệp cấu hình | Thời điểm |
| --- | --- | --- |
| Summon | Summon | Khi lá được đưa lên sân |
| Attack | Attack, Trail | Khi khai báo tấn công và khi luồng sáng di chuyển |
| Guard | Guard | Khi chặn và khi đòn đánh chạm khiên |
| Flash | Flash | Khi dùng Magic ở Main hoặc Flash |
| Hit | Hit | Đánh trực tiếp hoặc lật thẻ trong gói |
| Life | Life | Khi Life giảm |
| Break | Break | Khi thẻ rời sân |
| Grave | Grave | Khi thẻ từ sân vào Trash |
| Buff | Buff | Khi số Core hoặc BP cộng thêm thay đổi |
| Highlight | Highlight | Khi chọn thẻ trên sân |
| Other | Tap | Khi bấm nút |

## Tích hợp

- **Assets/BattleSpiritsCrossover/Scripts/Effect** chứa lớp vẽ, cấu hình và phần nối với Arena. Thư mục Scripts/Effects có sẵn vẫn phụ trách âm nhạc và nền HD.
- **Assets/BattleSpiritsCrossover/Resources/BSC/DuelEffects.asset** tham chiếu 12 cấu hình. Tên thư mục AssetBundles theo cách sắp xếp trong danh mục MDPro3. Dự án tải cấu hình qua Resources, không cần build bundle hay cài MDPro3.
- **Crossover → Effects → Check profiles** kiểm tra liên kết bị thiếu, trùng Cue hoặc thông số không hợp lệ.
- Khi cập nhật, lấy toàn bộ commit cùng các tệp .meta. Chỉ sao chép một thư mục sẽ thiếu phần tích hợp trong UI.
