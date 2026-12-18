# Kỹ năng lá bài • Unity 6000.0.24f1

Chọn lá trong trận rồi bấm **Glossary** để xem mô tả kỹ năng đang áp dụng. Vào **Menu** để xem nhật ký. Khi dùng **Play**, kéo thẻ lên sân hoặc chọn **Use Flash**, nếu kỹ năng cho chọn mục tiêu và có nhiều lá hợp lệ thì chọn một lá trong bảng **Choose Target**. Back hủy trước khi trả phí. Một mục tiêu hợp lệ duy nhất được chọn tự động. Với hiệu ứng nhiều mục tiêu, game tự xử lý các lá tiếp theo.

## Standard

- Ex-Aid Action Gamer Level 2 xem ba lá đầu, thêm Spirit EX-AID khác tên đầu tiên phù hợp vào tay, đưa các lá còn lại xuống đáy. Gasha Hound rút một lá khi triệu hồi. Blaze Draw rút hai lá ở Main, hoặc tăng 2000 BP khi dùng Flash.
- Spy Butterfly Papirioni và Twilight Empress gọi lại Spirit tím từ Trash với giới hạn Cost lần lượt là 2 và 3. Vẫn cần Core duy trì. Twilight Empress Lv2 khi chặn rút một Core thường khỏi lá tấn công.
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

Luật được viết cho phiên bản offline. Các bước chọn bài từ đầu bộ, xếp thứ tự đáy bộ, hiệu ứng phụ, nhiều điều kiện tùy chọn và phản ứng của bot được tự động hóa. Một số nhóm được suy ra từ màu hoặc mã. EX, Succession, F Change, Super Unleash và một số điều kiện trên mặt bài chưa được mô phỏng đầy đủ. Việc thay chữ trong Catalog.json chỉ sửa mô tả. Logic nằm trong Scripts/Battle/Duel.cs và Scripts/Battle/CardEffects.cs.

## Club+ metadata

Each optional effect in Resources/BSC/Catalog.json has a clubSkill handler, a numeric clubValue (BP change or cost limit) and clubText for the English tooltip. Supported handlers are weaken, recoverPurple, boostEx, readyGreen, attackBoost and attackDestroy. Cards without these fields keep their Standard behavior. New kinds of effects still require a handler in Battle.
