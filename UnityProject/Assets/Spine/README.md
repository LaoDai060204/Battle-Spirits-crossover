# Vòng sáng triệu hồi

Orbit.txt là dữ liệu Spine JSON 4.2, dùng phần mở rộng txt để Unity nhập dưới dạng TextAsset. Rig có một xương gốc và tám điểm sáng. PresentationAssets.cs đọc bằng Spine C# và đặt UI theo các xương. Ảnh ở giữa lấy từ CardImage theo mã thẻ. Không cần atlas hay texture nhân vật cho hiệu ứng này.

Hai runtime Spine do UPM quản lý trong Packages. Không nhập thêm unitypackage trùng assembly. Xem điều kiện sử dụng ở https://esotericsoftware.com/spine-runtimes-license
