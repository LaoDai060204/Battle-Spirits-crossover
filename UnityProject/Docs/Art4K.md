# Giao diện 4K và ảnh Spirit

Dùng Unity 6000.0.24f1. Mở Assets/Scenes/Boot.unity. Trong Game View, chọn 3840 × 2160 và xem ở Scale 1x để kiểm tra từng pixel. Khi chơi trên laptop, bạn có thể giữ độ phân giải gốc của màn hình. Game không đổi thiết lập màn hình Windows.

Canvas giữ bố cục 16:9 và căn giữa khi màn hình rộng hoặc hẹp hơn. Ở 3840 × 2160, mỗi đơn vị bố cục ứng với 2,4 pixel. Lớp nền có độ phân giải riêng để giảm tải GPU. Xem [các mức chất lượng](LivePlaymats.md).

## Xem và thay ảnh

1. Mở Deck Builder, vào Edit Deck, chọn một lá rồi bấm Details → Read Card. Chế độ 1:1 hiển thị mỗi pixel ảnh đã nhập bằng một pixel đầu ra. Kéo để đọc chữ, cuộn để phóng to quanh con trỏ hoặc chọn Fit và 2X. Màn đọc không có lớp phản chiếu.
2. Tìm mã thẻ trong [CardAssets.csv](CardAssets.csv). Bảng ghi lại kích thước tệp gốc của phiên bản này. Tên tiếng Anh và thông số nằm trong Assets/BattleSpiritsCrossover/Resources/BSC/Catalog.json. Chữ in sẵn trên PNG chỉ đổi khi bạn thay ảnh.
3. Để thay mặt thẻ, dùng PNG có cùng mã trong Resources/BSC/Cards. Ví dụ với Scud Beast, thay Cards/26RBS01-003.png. Nên giữ tỷ lệ rộng/cao khoảng 0,685 và dùng bản gốc rõ chữ. Muốn có nhiều chi tiết hơn khi phóng lớn cần ảnh nguồn lớn hơn. Không ghi đè các tệp .meta.
4. Để thay hình nổi, đặt PNG nền trong suốt cùng tên vào Models, ví dụ Models/26RBS01-003.png. Đặt chân nhân vật gần đáy, tránh chừa viền rỗng quá rộng. Giữ model bằng true trong Catalog cho Spirit có ảnh. Nếu thiếu model, game dùng mặt bài phẳng. Việc chép PNG mới không tự thêm luật hay lá mới vào bộ bài.
5. Unity tự xử lý ảnh khi nhập. Nếu ảnh cũ chưa đổi, chọn Crossover → Art → Reimport cards and models. Giới hạn nhập là 4096 pixel cho cạnh dài. Mặt bài không nén để giữ chữ, model dùng nén chất lượng cao và giữ alpha. Mipmap chỉ bật cho model. Mặt bài dùng RGBA32, không mipmap. Trong Editor, game đọc PNG gốc và dùng bản nhập Unity dự phòng. Cấu hình này có thể tăng bộ nhớ đồ họa.

## Sàn đấu

Cả 42 Spirit có ảnh RGBA riêng. Khi triệu hồi, ảnh đứng trên lá nghiêng cùng bóng và vòng sáng. Chọn hoặc rê chuột để nâng hình lên. REST cho biết trạng thái đã dùng. Trong trận, vào Menu → Spirits để đổi giữa 3D Relief và Flat. Lưới nổi dùng độ sâu ước lượng từ kênh alpha, chỉ có mặt trước. Sau khi đổi ảnh Models, xem [cách cập nhật lưới](Effects.md). 16 Magic và 3 Nexus giữ cách hiện phẳng. Tệp Models/26RBS03-022.png chưa có mã tương ứng trong danh mục nên không được gán cho lá khác.

## Kiểm tra thủ công

Thử kéo thẻ ở 1920 × 1080 và 3840 × 2160, đổi giữa Fit và 1:1, rồi thử kéo một Spirit xuống sân, chọn, tấn công và đổi sang Flat. Các thao tác này cần kiểm tra trong Unity trên máy chơi.
