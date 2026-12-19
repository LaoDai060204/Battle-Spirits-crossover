# Kiểm tra bản nâng cấp giao diện và trận đấu

Nhánh `unity/crossover-6000-offline` dùng Unity 6000.0.24f1. Đã đối chiếu 33 mục với mã nguồn và dữ liệu. Cột cuối dẫn đến phần xử lý chính. Đường dẫn mặc định tính từ `Assets/Scripts/BattleSpiritsCrossover/`. Đây là các thay đổi cần nghiệm thu trên máy Windows. Kết quả chạy trước ngày cập nhật chỉ áp dụng cho bản cũ.

| Mục | Phạm vi triển khai và cách kiểm tra | Mã hoặc dữ liệu |
|---|---|---|
| 01 | Canvas 1920×1080, Match 0,5. Khung logic 1600×900 giữ tỉ lệ 16:9, cách mép trên và dưới 48 px ở 1080p. Thử cả Free Aspect. | `Assets/Prefabs/Resources/BSC/UI/Canvas.prefab`, `UI/StudioChrome.cs` |
| 02 | Viền cyan, gradient vàng cam, font tiêu đề Bahnschrift và nội dung Segoe UI nếu có trên Windows. Kiểm tra chữ dài với font dự phòng. | `UI/MetalButton.cs`, `UI/PrefabViews.cs`, `UI/Arena.cs` |
| 03 | Bấm phải lên bài trên sân hoặc trên tay để xem 1:1. Thử kéo bài trên tay, click phải hủy, lăn chuột trên kho bài và ảnh 1:1. | `UI/Pulse.cs`, `UI/HandDrag.cs`, `UI/PrintReader.cs` |
| 04 | Thử bốn kênh Master, Music, SFX, Voice và nhiều âm cùng lúc. CUSTOMIZATION → SOUND TEST có 9 OGG cho 8 nhóm, tách Hover và Click. Thử nhấn CORE nhiều lần rồi tắt SFX. Xem [Sound.md](Sound.md). | `Audio/ClubAudio.cs`, `UI/Music.cs`, `Tools/Media/club_sfx.py` |
| 05 | Thử bản sao thiếu phim, sculpt, catalog theo QA.md. | `Effect/BattleCinema.cs`, `Effect/SpiritFigure.cs` |
| 06 | Import tách nền liền với mép ảnh Actors. Kiểm tra tóc, áo trắng, avatar nhỏ và Toya lớn. PNG gốc giữ nguyên. | `Editor/CardTexturePolicy.cs`, `UI/Pages.cs` |
| 07 | Kiểm tra dấu phân nhóm số, rê lên biểu tượng B, G, R. | `UI/Arena.cs`, `UI/StudioChrome.cs` |
| 08 | Logo, sáu nút, hover trượt trái và highlight. | `UI/Pages.cs`, `UI/MetalButton.cs` |
| 09 | Hình chuột, nốt nhạc, hai chiều thay âm lượng nhạc. | `UI/Music.cs`, `UI/StudioChrome.cs` |
| 10 | Di chuyển con trỏ để kiểm tra parallax, nhịp thở, vòng xoay và hạt. | `UI/Pages.cs` |
| 11 | Story có ba chương. Puzzle/CardEffect/Challenges.json chứa thế cờ. | `UI/Pages.cs`, `Puzzle/CardEffect/Challenges.json` |
| 12 | Kiểm tra khóa chương, thưởng lần đầu, G và BC khi chơi lại. | `UI/Pages.cs`, `UI/BattleView.cs` |
| 13 | Story → Battle Suki Quiz. Ba bài thắng một lượt. RESET phải dựng lại cùng thế cờ và không cộng thưởng. BACK sau khi giải phải về Story. | `UI/Training.cs`, `Tests/StudioChecks.cs` |
| 14 | Click qua hội thoại hoặc SKIP để vào trận. | `UI/Pages.cs` |
| 15 | Thử hai mức AI và Local League 6 vòng. | `UI/BattleView.cs`, `AI/ClubBot.cs` |
| 16 | Data/Windbot/Profiles.json điều chỉnh ưu tiên của sáu đối thủ chiến thuật. | `Data/Windbot/Profiles.json`, `AI/ClubBot.cs` |
| 17 | Thử đánh lại vòng đã qua. Sau khi giành cúp có thể chơi lại cả sáu vòng. Dùng đúng bot, thưởng như Free Battle và không đổi vòng thi đấu. | `UI/Pages.cs`, `UI/BattleView.cs` |
| 18 | Bốn starter deck, 61 mã, 40–60 lá, tối đa ba lá cùng tên. Lưu rồi mở lại. | `Data/pack/Catalog.json`, `Battle/Duel.cs` |
| 19 | Deck Builder → Edit Deck. Ba cột, xem chữ và hiệu ứng, lọc, style riêng. RAILS mở giao diện kéo cũ. Nếu catalog có lv3Cores và lv3BP hợp lệ, dòng Lv3 xuất hiện và bot có thể nâng cấp. Cả 61 mã hiện tại giữ nguyên dữ liệu gốc. | `UI/DeckDesk.cs`, `Battle/Duel.cs` |
| 20 | Click trái kho để thêm, click phải để bớt. TEST HAND / REDRAW rút bốn lá. BOT LAB báo số thắng, lượt trung bình và lá còn trên tay nhiều nhất khi kết thúc. | `UI/DeckDesk.cs`, `UI/CardView.cs` |
| 21 | Kiểm tra trận thường, Club+, 3D và replay cũ. | `Battle/CardEffects.cs`, `Battle/Duel.cs` |
| 22 | Kiểm tra BP, Lv, Soul Core khi mô hình che nhau. HUD được vẽ sau các Spirit, ảnh mô hình không nhận raycast. | `UI/WideField.cs`, `UI/SpiritStand.cs` |
| 23 | Xem giá khi hover. Thử CONFIRM, hủy chọn mục tiêu, giữ Soul Core, dùng core dư và cảnh báo RECALL. Không tự rút core cuối. | `UI/CorePayment.cs`, `Battle/Duel.cs` |
| 24 | Kiểm tra Flash, PASS, khóa Protected, đường cong chọn đích và SKIP khi triệu hồi và tấn công Club+. Chọn chính xác lá đã kiệt sức khi có nhiều mục tiêu. | `UI/ChooseEffect.cs`, `UI/BattleControls.cs` |
| 25 | Full / Smart / Fast điều khiển độ dài. Smart dành cảnh dài cho lần đầu mỗi mã và X-Rare. Thử đổi tốc độ AI riêng. Chọn SUMMON VIDEO để dùng phim. Click giữa khi đang diễn để bỏ qua. Thời lượng từng hiệu ứng vẫn phụ thuộc cấu hình. | `UI/BattleView.cs`, `Effect/BattleCinema.cs` |
| 26 | Thưởng bay vào ví. MVP theo Life gây ra rồi BP khi tấn công. Kiểm tra +50 G khi thua, gói thưởng League và sleeve chung kết. | `UI/Training.cs`, `UI/BattleView.cs` |
| 27 | Rematch hoặc Next Opponent, Edit Deck, Main Menu. | `UI/Training.cs` |
| 28 | Ba tab. 300 G cho 5 lá. X-Rare theo mã -X hoặc -CX, 5% mỗi lượt rút, bảo đảm chậm nhất ở gói thứ 10. Chỉ số bảo hiểm dùng chung các chủ đề. Bộ cố định 6.000 G hoặc 600 BC. Cosmetic 150 BC. Các giá ngoài booster và hoàn 30 G cho bản dư là mức tạm. | `UI/ClubStudio.cs`, `Battle/PackRules.cs` |
| 29 | Mở x1 hoặc x5. Thẻ được cấp ngay lúc mua để đóng sớm không mất thẻ. Xé gói, lật riêng hoặc REVEAL ALL, xem NEW FOIL và G hoàn lại. | `UI/ClubStudio.cs` |
| 30 | Mở Replays từ menu và thử Gallery qua Collection. | `Effect/CardSignatureDirector.cs`, `Assets/Scripts/BattleSpirits/Managers/ReplayViewer.cs` |
| 31 | Các starter đã bao phủ 61 mã. Lọc NORMAL hoặc FOIL riêng. Kho chỉ thống kê, không khóa deck cũ. Lưu deck tự chỉnh và mở lại không cấp thêm lá. Kiểm tra SHOW ALL khi bộ lọc rỗng. Nguồn ghi lần cấp gần nhất làm tăng số bản. | `Effect/CardSignatureDirector.cs`, `UI/DeckDesk.cs` |
| 32 | Đổi sleeve, mat, avatar, tốc độ AI và chất lượng nền. | `UI/StudioSettings.cs` |
| 33 | Preview dùng RenderTexture của LivePlaymat. APPLY GLOBAL thay mặc định và xóa ghi đè deck đang chọn. SAVE TO DECK lưu mat, avatar và sleeve. Âm lượng và nhịp summon áp dụng ngay toàn game. | `UI/LivePlaymat.cs`, `UI/StudioSettings.cs` |

## Kiểm tra trên Windows

Đóng Unity. Trong PowerShell tại UnityProject chạy `.\CheckCompilation.ps1` để kiểm tra biên dịch riêng hoặc `.\PlayCheck.ps1` để kiểm tra từ biên dịch đến bản Windows. Khôi phục phim bằng `python Tools/Media/restore_movies.py` nếu máy chưa có. Xem [Windows.md](Windows.md) để đọc log và [QA_VALIDATION.json](QA_VALIDATION.json) để phân biệt kết quả cũ với bản hiện tại.
