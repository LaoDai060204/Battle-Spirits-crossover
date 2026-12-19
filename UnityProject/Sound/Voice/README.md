# Character dialogue

VOICE ON ở menu chính bật thoại và phụ đề. Tốc độ AI FAST bỏ qua lời thoại. Sáu bộ câu tiếng Anh tổng hợp bằng FFmpeg Flite, không phải giọng diễn viên. Bốn giọng nền với cao độ và câu nói riêng cho từng nhân vật.

Để thay giọng mà vẫn giữ bản gốc, đặt file OGG Vorbis tại Sound/CustomVoice/Toya/summon.ogg hoặc đường dẫn tương ứng theo tên nhân vật và sự kiện. Sửa phụ đề trong lines.json thuộc thư mục nhân vật ở Sound/Voice. Nếu không có âm thanh, phụ đề vẫn dùng được. Lời thoại mới ngắt câu cũ.

Tools/Media/voice.py chứa kịch bản và cách tạo lại âm thanh mặc định. Chạy công cụ sẽ ghi đè 36 tệp và 6 bộ phụ đề.
