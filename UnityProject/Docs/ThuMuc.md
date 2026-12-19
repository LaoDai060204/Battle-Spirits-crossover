# Battle Spirits Crossover · bố cục Unity 6000.0.24f1

Mở UnityProject bằng Unity Hub. Trong Editor, thư mục gốc dữ liệu là UnityProject. Bản Windows đọc cạnh Crossover.exe. Chạy game ở nơi có quyền ghi để lưu deck và lịch sử trận.

| Đường dẫn | Dùng để làm gì |
|---|---|
| Assets/Scripts/BattleSpirits/Core/IO | Đọc cấu hình, giải mã deck, kiểm tra mã lá và ghi file qua bản tạm |
| Assets/Scripts/BattleSpirits/Managers | Nạp PNG, OGG, hiệu ứng, deck bot và lưu nhật ký |
| Assets/Scripts/BattleSpirits/Editor | Đóng gói dữ liệu mặc định sau khi build Windows x64 |
| Assets/BattleSpiritsCrossover | Logic Duel, ClubBot, UI, prefab, shader và tài nguyên dự phòng. Giữ đường dẫn và GUID cũ |
| Data/config.conf | locale chọn thư mục ngôn ngữ. Đặt externalSound hoặc recordMatches bằng 0 để tắt |
| Data/pack/Catalog.json | Bản tham chiếu cho công cụ. Luật gốc nằm trong Assets/BattleSpiritsCrossover/Resources/BSC/Catalog.json |
| Data/locales/en-US/cards.json | Văn bản effect và clubText theo mã thẻ, chưa dịch toàn bộ UI. Để trống một trường sẽ dùng nội dung tích hợp |
| Deck | SAVE ghi bộ cá nhân. Thứ tự đọc là bộ cá nhân hợp lệ, PlayerPrefs cũ, Starter, công thức tích hợp |
| Data/Windbot/Decks | Bốn bộ bài riêng của ClubBot. Bot không chạy engine Yu-Gi-Oh! |
| Picture/DIY → CardGenerated → Art | Thứ tự tìm mặt bài PNG theo mã. Nếu không có, dùng bản trong Assets |
| Platforms/StandaloneWindows64/MonsterCutin → Picture/Closeup | PNG nền trong suốt cho chân dung và hình nổi dự phòng. Mesh 3D lấy từ Figurines.txt |
| Sound/SFX | Sáu OGG nạp bất đồng bộ, dùng âm tích hợp trong lúc chờ |
| specials → expansions | Cấu hình hiệu ứng theo mã thẻ, mục hợp lệ nạp sau sẽ ghi đè |
| replay | Bản ghi v2 có trạng thái bàn đấu, hai deck, nhật ký và kết quả. Mở Replays từ menu chính. Git bỏ qua các bản lưu cá nhân |
| Tools | Chạy python Tools/RuntimeData/verify.py để kiểm tra nội dung. Tools/Translations/export.py xuất mẫu văn bản |
| Video/Art | MP4 H.264 cho từng Spirit, xem Video/Art/README.md |
| Sound/Voice | Sáu bộ thoại OGG tiếng Anh và phụ đề |
| Puzzle/CardEffect, Data/Windbot/Dialogs | Khu vực dự trữ có hướng dẫn, chưa có trình phát hoặc chế độ chơi tương ứng |

Khởi động lại Play Mode sau khi sửa nội dung. Muốn thay ảnh Desperado, đặt Picture/DIY/26RBS03-X06.png. Muốn thay bài của bot, mở Data/Windbot/Decks/DarkPurple.bscdeck và thay từng mã sau #main. Dùng 40–60 lá và tối đa 3 bản cùng tên.

Build Windows có thêm bản dữ liệu rời, tốn thêm dung lượng ổ đĩa. Bản build mới chỉ đóng gói nội dung mặc định, không mang theo deck cá nhân, nhật ký, ảnh DIY hay bản ghi đè expansions. Giữ Library, Logs, Temp, obj, UserSettings và các file IDE do máy phát triển sinh ngoài Git.

Tham khảo cách phân vai của Program, FileManager, Deck, TextureManager và AudioManager tại [Card-Game cb251af31f](https://github.com/LaoDai060204/Card-Game/tree/cb251af31f255d9f01ca23751dad70847a279001). Các định dạng dữ liệu và mã tích hợp trong dự án này dành cho Battle Spirits.
