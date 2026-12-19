# Assets và Data trên Unity 6000.0.24f1

Đóng Unity trước khi cập nhật cả nhánh. Mở UnityProject, chọn Assets/Scenes/Boot.unity. Đừng chép chồng thư mục Assets cũ vì sẽ có hai bản script và trùng GUID.

## Tài nguyên trong Assets

Mỗi nhóm dùng thư mục Resources/BSC riêng để giữ nguyên khóa nạp. Ví dụ BSC/CardView trỏ đến Prefabs/Resources/BSC/CardView.prefab. Không đặt cùng một khóa trong hai nhóm.

| Nhóm | Nội dung |
|---|---|
| Prefabs | MainMenu, CardView và các màn hình UI |
| Texture | Cards, Models, Actors, Hero và Skins |
| Animation | Figurines.txt và Reliefs.json cho Spirit |
| Materials và Shaders | PlaymatBase dùng LivePlaymat. Enamel dùng cho Spirit |
| Resources | Catalog, CardSignatures, DuelEffects và Sfx |
| Scenes và Scripts | Boot, runtime và editor. Hai nhánh script dùng chung assembly qua asmref |
| AssetBundles | Cấu hình hiệu ứng có tham chiếu trực tiếp |
| Addressables và StreamingAssets | ResourceKeys.json để tra cứu và BSC/Content.json để kiểm kê bản phát hành |
| Fonts | Có thể thêm Fonts/Resources/BSC/InterfaceFont.ttf. Mặc định dùng LegacyRuntime |
| Tools | Hướng dẫn chạy công cụ kiểm kê ở Tools/RuntimeData |
| AddressableAssetsData, Spine, SpineWallpaper | [Nhóm Addressables và hai rig Spine](../Assets/AddressableAssetsData/README.md). Plugins dành cho thư viện native |

## Dữ liệu chỉnh được trong Data

- cards_Alt.json chứa code và art. Để đổi ảnh riêng cho một lá, đặt art thành ScudAlt rồi thêm Picture/DIY/ScudAlt.png cạnh thư mục Data trên máy chơi. Nếu thiếu ảnh, game tìm lại ảnh gốc. Ảnh DIY cá nhân không tự đóng gói.
- DuelLinks_NPC_NAME.json thay name hiển thị. Giữ nguyên id để tìm ảnh và giọng nói.
- DuelLinks_Profile.json chọn deck của đối thủ trong Free Battle theo số 1 CrimsonWings, 2 DarkPurple, 3 GreenAbyss, 4 ExAid. Giọng nói lấy theo id trong Sound/Voice.
- config.conf, Windbot, locales và pack được mô tả trong [hướng dẫn dữ liệu](ThuMuc.md). Build Windows tự chép ba JSON tùy chỉnh ở trên. Sao lưu chỉnh sửa trước khi build đè.

## Tệp do công cụ tạo

Từ UnityProject chạy python Tools/RuntimeData/indexes.py sau khi cập nhật Catalog hoặc tài nguyên. Thêm --check để kiểm tra mà không ghi. Chạy thêm python Tools/RuntimeData/verify.py để đối chiếu Data/pack và deck.

cards_Lite.json và items.txt giúp tra cứu nhanh. SpecialCards.json liệt kê hiệu ứng Club. script.zip chứa JSON theo mã thẻ để tra cứu. Luật vẫn chạy bằng C# và Catalog tích hợp. FileGroups.json và Settings.json mô tả cấu trúc và giới hạn hiện hành. Các tệp tra cứu này không thay đổi luật khi chỉnh tay. Bản offline không dùng máy chủ, ứng dụng MyCard hay danh sách cấm của trò chơi khác.
