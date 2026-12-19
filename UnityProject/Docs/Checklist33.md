# Kiểm tra bản nâng cấp giao diện và trận đấu

Nhánh `unity/crossover-6000-offline` dùng Unity 6000.0.24f1. Bảng này theo thứ tự 33 mục trong checklist. Đây là các thay đổi cần nghiệm thu trên máy Windows. Kết quả chạy trước ngày cập nhật chỉ áp dụng cho bản cũ.

| Mục | Phạm vi triển khai và cách kiểm tra |
|---|---|
| 01 | Canvas 1920×1080, Match 0,5. Khung logic 1600×900 giữ tỉ lệ 16:9, cách mép trên và dưới 48 px ở 1080p. Thử cả Free Aspect. |
| 02 | Viền cyan, gradient vàng cam, font tiêu đề Bahnschrift và nội dung Segoe UI nếu có trên Windows. Kiểm tra chữ dài với font dự phòng. |
| 03 | Thử kéo bài trên tay, click phải hủy, lăn chuột trên kho bài và ảnh 1:1. |
| 04 | Thử bốn kênh Master, Music, SFX, Voice và nhiều âm cùng lúc. CUSTOMIZATION → SOUND TEST có 9 OGG cho 8 nhóm, tách Hover và Click. Thử nhấn CORE nhiều lần rồi tắt SFX. Xem [Sound.md](Sound.md). |
| 05 | Thử bản sao thiếu phim, sculpt, catalog theo QA.md. |
| 06 | Import tách nền liền với mép ảnh Actors. Kiểm tra tóc, áo trắng, avatar nhỏ và Toya lớn. PNG gốc giữ nguyên. |
| 07 | Kiểm tra dấu phân nhóm số, rê lên biểu tượng B, G, R. |
| 08 | Logo, sáu nút, hover trượt trái và highlight. |
| 09 | Hình chuột, nốt nhạc, hai chiều thay âm lượng nhạc. |
| 10 | Di chuyển con trỏ để kiểm tra parallax, nhịp thở, vòng xoay và hạt. |
| 11 | Story có ba chương. Puzzle/CardEffect/Challenges.json chứa thế cờ. |
| 12 | Kiểm tra khóa chương, thưởng lần đầu, G và BC khi chơi lại. |
| 13 | Story → Battle Suki Quiz. Ba bài thắng một lượt. RESET phải dựng lại cùng thế cờ và không cộng thưởng. BACK sau khi giải phải về Story. |
| 14 | Click qua hội thoại hoặc SKIP để vào trận. |
| 15 | Thử hai mức AI và Local League 6 vòng. |
| 16 | Data/Windbot/Profiles.json điều chỉnh ưu tiên của sáu đối thủ chiến thuật. |
| 17 | Thử đánh lại vòng đã qua. Trận này tính như Free Battle và không lùi thứ hạng. |
| 18 | Bốn starter deck, 61 mã, 40–60 lá, tối đa ba lá cùng tên. Lưu rồi mở lại. |
| 19 | Deck Builder → Edit Deck. Ba cột, xem chữ và hiệu ứng, lọc, style riêng. RAILS mở giao diện kéo cũ. Chỉ Lv1 và Lv2 có dữ liệu trong luật hiện hành. |
| 20 | Click trái kho để thêm, click phải để bớt. TEST HAND / REDRAW rút bốn lá. BOT LAB báo số thắng, lượt trung bình và lá còn trên tay nhiều nhất khi kết thúc. |
| 21 | Kiểm tra trận thường, Club+, 3D và replay cũ. |
| 22 | Kiểm tra BP, Lv, Soul Core khi mô hình che nhau. HUD được vẽ sau các Spirit, ảnh mô hình không nhận raycast. |
| 23 | Xem giá khi hover. Thử CONFIRM, hủy chọn mục tiêu, giữ Soul Core, dùng core dư và cảnh báo RECALL. Không tự rút core cuối. |
| 24 | Kiểm tra Flash, PASS, khóa Protected, đường cong chọn đích và SKIP cho Club+ triệu hồi tùy chọn. |
| 25 | Full / Smart / Fast điều khiển độ dài. Smart ưu tiên lần đầu và X-Rare. Chọn SUMMON VIDEO để dùng phim. Click giữa khi đang diễn để bỏ qua. Thời lượng từng hiệu ứng vẫn phụ thuộc cấu hình. |
| 26 | MVP theo Life gây ra rồi BP khi tấn công. Kiểm tra +50 G khi thua, gói thưởng League và sleeve chung kết. |
| 27 | Rematch hoặc Next Opponent, Edit Deck, Main Menu. |
| 28 | Ba tab. 300 G cho 5 lá. X-Rare theo mã -X hoặc -CX, 5% mỗi lượt rút, bảo đảm chậm nhất ở gói thứ 10. Chỉ số bảo hiểm dùng chung các chủ đề. Bộ cố định 6.000 G hoặc 600 BC. Cosmetic 150 BC. Các giá ngoài booster và hoàn 30 G cho bản dư là mức tạm. |
| 29 | Mở x1 hoặc x5. Thẻ được cấp ngay lúc mua để đóng sớm không mất thẻ. Xé gói, lật riêng hoặc REVEAL ALL, xem NEW FOIL và G hoàn lại. |
| 30 | Mở Replays từ menu và thử Gallery qua Collection. |
| 31 | Các starter đã bao phủ 61 mã. Lọc NORMAL hoặc FOIL riêng. Kho chỉ thống kê, không khóa deck cũ. Lưu deck tự chỉnh và mở lại không cấp thêm lá. Kiểm tra SHOW ALL khi bộ lọc rỗng. Nguồn ghi lần cấp gần nhất làm tăng số bản. |
| 32 | Đổi sleeve, mat, avatar, tốc độ AI và chất lượng nền. |
| 33 | Preview dùng RenderTexture của LivePlaymat. APPLY GLOBAL thay mặc định và xóa ghi đè deck đang chọn. SAVE TO DECK lưu mat, avatar và sleeve. Âm lượng và nhịp summon áp dụng ngay toàn game. |

## Kiểm tra trên Windows

Đóng Unity. Trong PowerShell tại UnityProject chạy `.\CheckCompilation.ps1` để kiểm tra biên dịch riêng hoặc `.\PlayCheck.ps1` để kiểm tra từ biên dịch đến bản Windows. Khôi phục phim bằng `python Tools/Media/restore_movies.py` nếu máy chưa có. Xem [Windows.md](Windows.md) để đọc log và [QA_VALIDATION.json](QA_VALIDATION.json) để phân biệt kết quả cũ với bản hiện tại.
