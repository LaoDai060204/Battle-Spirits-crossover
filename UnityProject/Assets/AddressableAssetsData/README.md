# Cấu hình cục bộ

Sau khi Unity 6000.0.24f1 hoàn tất nhập package, PresentationInstaller tạo AddressableAssetSettings, nhóm và schema bằng API của Addressables 2.4.6. Tên nhóm có tiền tố BSC. Các tệp cấu hình do Editor tạo lần đầu trên máy, chưa có sẵn trong bản Git.

Chạy Crossover → Addressables → Prepare local groups để đăng ký lại. Verify and build local content kiểm tra assembly, prefab, thẻ, shader, dữ liệu xương, mô phỏng 320 trận và build nội dung. Kết quả thành công có dòng BSC_CONTENT_OK 6000.0.24f1.

| Nhóm | Khóa | Nguồn |
|---|---|---|
| Icon | bsc/icon/prism | Addressables/Icon/Prism.txt |
| Sound | bsc/sound/chime | Addressables/Sound/Chime.ogg |
| Text | bsc/text/presentation | Addressables/Text/Presentation.json |
| Spine | bsc/spine/orbit | Spine/Orbit.txt |
| SpineWallpaper | bsc/wallpaper/orbit | SpineWallpaper/Orbit.txt |

ResourceKeys.json vẫn là bảng kiểm kê các tài nguyên Resources. Không đưa các ảnh đó vào bundle lần thứ hai.
