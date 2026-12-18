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
| Break | Break | Khi thẻ từ sân vào Trash |
| Grave | Grave | Khi thẻ từ sân vào Trash |
| Buff | Buff | Khi số Core hoặc BP cộng thêm thay đổi |
| Highlight | Highlight | Khi chọn thẻ trên sân |
| Other | Tap | Khi bấm nút |

## Tích hợp

- **Assets/BattleSpiritsCrossover/Scripts/Effect** chứa lớp vẽ, cấu hình và phần nối với Arena. Thư mục Scripts/Audio phụ trách âm nhạc. [Nền thời gian thực](LivePlaymats.md) nằm trong Scripts/UI và Resources/BSC.
- **Assets/BattleSpiritsCrossover/Resources/BSC/DuelEffects.asset** tham chiếu 12 cấu hình. Tên thư mục AssetBundles theo cách sắp xếp trong danh mục MDPro3. Dự án tải cấu hình qua Resources, không cần build bundle hay cài MDPro3.
- **Crossover → Effects → Check profiles** kiểm tra liên kết bị thiếu, trùng Cue hoặc thông số không hợp lệ.
- Khi cập nhật, lấy toàn bộ commit cùng các tệp .meta. Chỉ sao chép một thư mục sẽ thiếu phần tích hợp trong UI.

## Hiệu ứng riêng của 61 lá

Vào trận rồi mở **Menu → Effects → Card Effects**. Dùng Previous và Next để chọn lá, Replay để xem lại, General FX để về danh sách chung. Trận đấu tạm dừng khi xem. Hiệu ứng riêng là lớp hình ảnh và âm thanh bổ sung. Tên hiện trong cảnh cắt là tên hiệu ứng mỹ thuật, không thay đổi kỹ năng hay chỉ số của lá.

Cấu hình nằm trong [CardSignatures.json](../Assets/BattleSpiritsCrossover/Resources/BSC/CardSignatures.json). Mỗi dòng khớp một mã trong Catalog.json, độc lập với thứ tự bộ bài. 42 Spirit, 16 Magic và 3 Nexus dùng 17 mẫu chuyển động. Spirit hiện hiệu ứng khi ra sân, đánh và chặn. Nexus hiện khi ra sân. Magic hiện khi dùng, ở giữa sân. Đòn tấn công hướng vào lá chặn hoặc chân dung đối thủ. Âm thanh ngắn được tạo từ kiểu hình, màu bộ bài và số chi tiết, sau đó lưu tạm trong bộ nhớ.

| Trường | Cách chỉnh |
| --- | --- |
| code | Giữ trùng mã lá trong Catalog.json |
| name | Tên hiển thị trong cảnh cắt và phòng xem |
| pattern | Phoenix, Wings, Claw, Slash, Wave, Bubble, Eclipse, Meteor, Cyclone, Bloom, Thorn, Hive, Scope, Circuit, Pixel, Glyph hoặc Star |
| color | Màu dạng #RRGGBB |
| count | Số chi tiết từ 2 đến 10 |
| size | Bán kính từ 40 đến 200 đơn vị bố cục |
| seconds | Thời lượng từ 0.3 đến 2 giây ở tốc độ thường |

Sau khi chỉnh, chọn **Crossover → Effects → Check profiles** rồi vào lại Play. Nếu thiếu cấu hình một lá, hệ thống vẫn phát hiệu ứng chung. Chế độ Light giảm số đoạn vẽ và bỏ quầng sáng phụ. Lớp riêng dùng tối đa bốn hiệu ứng đồng thời.

## Spirit 3D Relief

Trong **Free Battle → Menu → Effects**, chọn Summon, Attack, Guard hoặc Break để xem hiệu ứng. Chọn **Card Effects** rồi Previous, Next và Replay để xem từng lá. Nếu đã chuyển sang Flat, hãy bật lại 3D Relief trong Menu để xem Spirit nổi.

- Summon mở vòng ánh sáng, nâng Spirit khỏi lá bài, xoay và hạ xuống vị trí trên sân. Lưới dùng ảnh gốc và 33 × 33 mẫu độ sâu. Bản Full có 2.048 tam giác, bản Light và hình đứng trên sàn dùng 512 tam giác. Đây là phù điêu 3D nhìn từ phía trước, chưa có mặt lưng hay xương hoạt hình.
- Attack tiến theo cung đến mục tiêu. Guard bật khiên lục giác, đổi hướng đòn đánh và tạo phản lực. Light tắt rung và giảm số tia. AI Fast rút ngắn thời gian.
- Break dùng ảnh mặt thẻ, tách thành 96 mảnh ở Full hoặc 24 mảnh ở Light. Giới hạn số hiệu ứng vỡ đồng thời là 6 hoặc 2. Các thẻ khác vẫn có hiệu ứng Break và Grave cơ bản.

### Khi thay ảnh Spirit

Game đọc sẵn Resources/BSC/Reliefs.json. Chỉ khi thay đường viền của PNG trong Models hoặc thêm mã mới cần tạo lại dữ liệu. Tại UnityProject chạy hai lệnh sau với Python có sẵn trên máy.

```powershell
python -m pip install numpy scipy pillow
python Tools/BakeReliefs.py
```

Công cụ đọc kênh alpha của những lá có model trong Catalog.json, giữ nguyên PNG và thay Reliefs.json sau khi hoàn thành. Mở FieldSpirit.prefab, chọn Img_art__3 và chỉnh Depth của SpiritRelief để thay đổi độ nổi. Đặt Depth thấp hơn nếu chi tiết nhỏ bị kéo giãn. Dùng Crossover → Validate assets and simulate 320 matches để kiểm tra liên kết dữ liệu trong Unity.
