# Kỹ năng lá bài • Unity 6000.0.24f1

Chọn thẻ rồi bấm **Glossary** để xem hiệu ứng hoặc **Menu** để xem nhật ký. Khi nhiều bản sao cùng tên nằm trên sân, so số thứ tự và số Core. Ký hiệu (S) cho biết lá đang giữ Soul Core.

## Chọn khi chơi trên máy

- **PLAY / USE FLASH** mở bảng phí. Chọn EX trước nếu có. Dùng **KEEP** để giữ Soul Core, **PAY COST** để trả phí hoặc **PLACE** để đặt lên lá mới. Dùng **+ PLACE** và **- PLACE** để điều chỉnh số Core trên thẻ. Nút **+ / -** dưới từng lá chọn số Core thường lấy từ lá đó. Phần còn lại lấy từ Reserve. **DEPLETES** cảnh báo lá sẽ mất Core duy trì. Phí tính trước khi rút Core khỏi sân.
- **BACK** hủy ở bước chuẩn bị. Khi hiệu ứng đã bắt đầu, người chơi phải giải quyết lựa chọn để tránh xem bài rồi hoàn tác. **SKIP** chỉ xuất hiện nếu có thể bỏ qua. Khi chỉ có một kết quả hợp lệ bắt buộc, game có thể giải quyết ngay.
- **REVEAL** hiển thị các lá vừa lật. Lá không hợp lệ ghi **INELIGIBLE**. Sau khi chọn lá lên tay hoặc vào Trash, bấm các lá còn lại theo thứ tự rút mong muốn. Trong nhóm trả về đáy, #1 sẽ được rút trước, số cuối cùng nằm dưới cùng. Bấm lại lá đã chọn để bỏ chọn rồi xếp lại. Các lá vẫn nằm trong bộ được rút trước nhóm này.
- Khi quy định người giữ Core lựa chọn, hộp thoại xuất hiện cả trong lượt bot nếu có hai cách trả. **INCLUDE SOUL** đưa Soul Core về Reserve, **ORDINARY ONLY** giữ Soul Core trên thẻ. Hiệu ứng chỉ định Core thường không cho phép lấy Soul Core.
- Với triệu hồi tiếp theo, chọn nguồn Core cho từng lần trả hoặc đặt. **RESERVE** là lấy từ dự trữ, **ALLY** là lấy từ lá trên sân. Dùng **FINISH** khi đã đặt đủ. Nếu hiệu ứng có mục tiêu tiếp theo, chọn trong danh sách còn hợp lệ sau mỗi bước.
- Xem [luật Standard](https://www.battlespirits.com/pdf/comprehensive-rules-standard.pdf) mục 9-3-2 và 11-1 đến 11-3. Ví dụ về quyền chọn và thứ tự bài có trong bản in 26RBS01-X06, 26RBS03-X04, 26RCB01-041 và 26RSD02-X01. Tra mã tại [CardAudit.json](CardAudit.json).

## Đối chiếu 61 bản in Standard ngày 19/12/2026

[CardAudit.json](CardAudit.json) ghi nguồn tiếng Nhật theo mã, số Core và BP từng cấp, Cost, mức giảm, hệ và mô tả tiếng Anh. Mỗi phần tử của `levels` có dạng `[core tối thiểu, BP cơ bản]`. Nexus dùng 0 ở cột BP vì không có BP. Magic dùng danh sách rỗng. Mục `level` trong Catalog là số Core cần cho Lv2. Ví dụ Para-DX cần 3 Core để đạt Lv2. Số 99 trong tên cũng không phải cấp trên sân.

Cả 42 Spirit và 3 Nexus đều có hai cấp. 16 Magic không có cấp. Không có lá Lv3. Phần kiểm thử Lv3 dùng thẻ giả lập riêng. Chỉ số trên ảnh tiếng Anh cũ có thể khác chữ trong Details. Đối chiếu theo mã bản in Nhật trong bảng nguồn.

Chạy `python Tools/Tests/verify_card_prints.py` từ UnityProject để so bản đã rà với hai catalog, cards_Lite, bản dịch en-US và script.zip. Đây là kiểm tra ngoại tuyến. Khi thay bản in cần mở lại nguồn và rà hiệu ứng bằng tay.

### EX Symbol và Succession

Đối chiếu [luật Standard](https://www.battlespirits.com/pdf/comprehensive-rules-standard.pdf) mục 9-3-2-1, 11 và 12-2-1 cùng [FAQ về chi phí cố định](https://www.battlespirits.com/faq/list.php?format=eternal&prodname=&update=2026-05-22). Nguồn từng lá nằm trong [CardAudit.json](CardAudit.json).

- 23 mã có biểu tượng EX in sẵn (`exSymbol`). 14 mã có Succession (`inherit`). EX-AID là hệ thẻ riêng. Trên sân biểu tượng EX vẫn giảm phí bình thường.
- Khi chơi lá có Succession, chọn từng bản sao cùng màu trong Trash trước bước tính biểu tượng trên sân. Bấm lại để bỏ chọn. Có thể chọn 0 đến số ô giảm phí in trên lá. Xác nhận xong mới chuyển lá sang OUT. Hủy trước khi chơi sẽ giữ nguyên Trash. OUT không thể hồi sinh hay dùng lại để giảm phí.
- Ritenia cộng 2.000 BP vào ngưỡng mục tiêu ban đầu 4.000 cho mỗi lá EX hệ 紅雲 hoặc 煉翼 đã loại. Hiệu ứng này vẫn có ích khi sân đã đủ giảm phí. Vào Main, chọn Aster Lv2 rồi **EX SYMBOL** để đổi biểu tượng một Spirit tím trong Trash đến hết Main. Mỗi Aster chỉ kích hoạt một lần mỗi lượt.
- Dùng **+ CORE** để chọn Soul Core trên sân. True Release cho phép lên Lv2 bằng Soul Core. Soul Magic có thể trả bằng Soul Core trên sân khi có biểu tượng cùng màu. Xem cảnh báo DEPLETES nếu chuyển Core cuối cùng khỏi Spirit.
- Chọn **F-CHANGE** trên Maximum Gamer đang kiệt sức để đổi sang Muteki từ tay. Para-DX có tùy chọn Cost 5 trong kiểm tra F-Change khi một bên còn tối đa 3 Life. Trong 61 mã hiện tại không có nguồn F-Change nhận Para-DX Cost 5. Hiệu ứng triệu hồi miễn phí bỏ qua Succession.
- **REFRESH** của Deep Nest cho chọn Armored Fish trong cửa sổ Flash. Green Abyss cho chọn lá đưa xuống đáy bộ. Genm, Desperado, Duke và Deep Nest có bảng chọn nhiều mục tiêu. Với số lượng cố định, lấy đủ số có thể. Với giới hạn tối đa, được chọn 0.
- Bot quyết định phần của mình. Người chơi quyết định phần của mình khi có nhiều phương án. Replay ghi trạng thái đã giải quyết, không phát lại từng lần bấm.

## Standard

- Ex-Aid Action Gamer Level 2 xem ba lá đầu, thêm Spirit EX-AID khác tên đầu tiên phù hợp vào tay, đưa các lá còn lại xuống đáy. Gasha Hound rút một lá khi triệu hồi. Blaze Draw rút hai lá ở Main, hoặc tăng 2000 BP khi dùng Flash.
- Spy Butterfly Papirioni và Twilight Empress gọi lại Spirit thuộc hệ Dark Purple từ Trash với Cost tối đa 3. Papirioni trả phí sau giảm trừ. Twilight Empress miễn phí triệu hồi. Vẫn cần Core duy trì. Twilight Empress Lv2 khi chặn rút một Core thường khỏi lá tấn công.
- Snipe Simulation Gamer Level 50 đang sẵn sàng có thể tự kiệt sức để diệt hai Spirit Cost tối đa 4 khi một đồng minh EX-AID khác tấn công hoặc chặn. Muteki được bảo vệ khỏi Magic đối phương ở Attack Step nếu tất cả Spirit cùng phe đều là EX-AID.
- Flame Storm có tổng giới hạn BP khi diệt nhiều lá. Flame Summoning tăng BP theo số Spirit kiệt sức, thêm khả năng phá Nexus Cost tối đa 4 khi đánh trực tiếp. Desperado rút Core khi vào sân, nhận một Core nếu gây cạn Core.
- Green Abyss Lv2 có nút **Recycle** trong Main khi còn Armored Fish hợp lệ. Mỗi lượt một lần, đưa Fish có Cost tối đa 4 xuống đáy rồi rút một lá.
- BP tăng hoặc giảm tạm thời được đặt lại khi đổi lượt. BP thấp nhất là 0. Mất Core duy trì khác với bị tiêu diệt. Chỉ bị tiêu diệt mới kích hoạt kỹ năng như rút bài của Irurion.

## Free Battle → Rules / Club+

Đây là bảy kỹ năng tự thiết kế cho những lá không có kỹ năng trong Standard. Chế độ mặc định là Standard. Club+ áp dụng đối xứng cho cả hai bên trong Free Battle. Story, League và Bot Lab dùng Standard.

| Lá | Kỹ năng bổ sung |
| --- | --- |
| Scud Beast | Khi triệu hồi, giảm 2000 BP của một Spirit địch đến hết lượt |
| Bugiruga | Khi triệu hồi, giảm 3000 BP của một Spirit địch đến hết lượt |
| Burukureiten | Lấy một Spirit tím Cost tối đa 2 từ Trash lên tay |
| Roppu=Yara | Khi tấn công ở Lv2, tăng 1000 BP đến hết lượt |
| Lazer Bike Gamer Level 2 | Khi triệu hồi, tăng 2000 BP cho một đồng minh EX-AID khác đến hết lượt |
| Brave Quest Gamer Level 2 | Khi tấn công ở Lv2, phá một Spirit địch đã kiệt sức Cost tối đa 3 |
| Mola Mola | Khi triệu hồi, làm mới một Spirit xanh lá khác đã kiệt sức |

## Phạm vi

Bản offline áp dụng cho 61 mã trong bảng nguồn. Thay chữ trong Catalog chỉ đổi mô tả. Mã xử lý nằm trong Assets/Scripts/BattleSpiritsCrossover/Battle.

### Chọn thứ tự hiệu ứng

Theo [luật Standard](https://www.battlespirits.com/pdf/comprehensive-rules-standard.pdf?v2=) mục 9-4 và 10-2-2, người đang có lượt chọn hiệu ứng kế tiếp của cả hai bên. Khi có nhiều lựa chọn, chọn lá theo nhãn ALLY hoặc FOE, số vị trí và tên hiệu ứng rồi bấm RESOLVE NEXT. Không cần chọn trước thứ tự cả chuỗi. Trong lượt bot, WindBot chấm điểm các nguồn còn hợp lệ sau mỗi lần giải quyết. Nếu đồng điểm, bot giữ thứ tự ban đầu. Quyết định có dùng hiệu ứng tùy chọn và chọn mục tiêu vẫn thuộc về bên được chỉ định.

Triggers.cs giữ riêng từng nhóm khi tấn công, chặn, mất Life, kiệt sức do hiệu ứng, phá hủy và End Step. Xử lý nhóm mới trước khi tiếp tục nhóm cũ. Kiểm tra lại vị trí, cấp và điều kiện sau từng lần. Chỉ chuyển nhóm thẻ đang chờ phá hủy vào Trash sau khi xử lý. Nếu thẻ bị mất hết Core trong lúc chờ thì hủy hiệu ứng phá hủy chưa giải quyết của nó. Các chỉ dẫn nối tiếp trong cùng một hiệu ứng vẫn theo văn bản lá bài.

Kiểm tra thủ công trong Unity với Muteki Lv2 và Snipe đang sẵn sàng. Cho Muteki tấn công rồi chọn hồi phục bằng cách làm kiệt sức Snipe. Snipe không còn được bắn. Ở một trận khác chọn Snipe trước, kiểm tra chọn mục tiêu và quay lại nhóm ban đầu nếu còn hiệu ứng hợp lệ. Thử thêm hai Ritenia Lv2 cuối lượt với một Core thường trong Trash, chọn bản thứ hai và xác nhận chỉ bản đó nhận Core.

### WindBot

ClubBot.Act điều khiển đối thủ Expert, Bot Lab và các trận mô phỏng chiến thuật. Chế độ đơn giản vẫn dùng Duel.Step. Sáu hồ sơ trong Data/Windbot/Profiles.json tiếp tục điều chỉnh chiến thuật. WindBot.cs đánh giá trạng thái công khai và bài của bot. Chỉ xem bài lật sau khi hiệu ứng đã lật bài.

- Bot ưu tiên dùng Snipe trước khi Muteki làm nó kiệt sức. Khi có nhiều mục tiêu, nó cân nhắc Spirit đang giao chiến, nguy cơ mất cấp, hiệu ứng khi phá hủy và khả năng làm cạn Core.
- Flame Storm xét các tổ hợp đến ba Spirit trong giới hạn BP. Bot không sử dụng cách chọn này thay cho người chơi.
- Bot có thể lấy Core dư trên sân để trả chi phí mà vẫn giữ cấp hiện tại. Bot dành Core cho Flash khi tay có Soul Magic và biểu tượng phù hợp. Khi tăng cấp, bot ưu tiên mốc BP vượt đối thủ và kỹ năng mới mở.

Các quyết định là ước lượng chiến thuật tại thời điểm chọn. Bot không duyệt mọi diễn biến tương lai. Bộ kiểm tra riêng cho 61 lá gọi PlayPlanned với từng lá có sẵn và đủ tài nguyên. Các bài kiểm tra chiến thuật riêng kiểm tra kết quả của những lựa chọn cụ thể.

## Club+ metadata

Each optional effect in Resources/BSC/Catalog.json has a clubSkill handler, a numeric clubValue (BP change or cost limit) and clubText for the English tooltip. Supported handlers are weaken, recoverPurple, boostEx, readyGreen, attackBoost and attackDestroy. Cards without these fields keep their Standard behavior. New kinds of effects still require a handler in Battle.
