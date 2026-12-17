# Motion HD • Unity 6000.0.24f1

## Cài đặt trên máy

1. Giải nén bản tải từ GitHub. Trong Unity Hub, mở thư mục **UnityProject** bằng **6000.0.24f1**. Mở **Assets/Scenes/Boot.unity**.
2. Bạn có thể bấm Play ngay với nền tĩnh. Để tạo đủ 12 nền động, dừng Play, chừa thêm 22 GB trống và chọn **Crossover > Motion HD > Render missing backgrounds**. Các tệp được tạo trong **UnityProject/MotionHD**. Bản ZIP mã nguồn không chứa sẵn 20,16 GB này.
3. Bấm Play, vào **Customization > Playmats**, chọn nền và bật HD. Nếu ổ đĩa chậm, tắt HD để dùng nền tĩnh.
4. Khi chuyển bản Windows sang máy khác, chép thư mục **MotionHD** cạnh **Crossover.exe**.

Ảnh dưới đây là khung đầu của từng nền, theo thứ tự 01–12 từ trái sang phải.

![Motion HD](MotionPreview.jpg)

## Runtime

The game includes an offline renderer and a streaming player. The base game works without the HD pack. Source archives from GitHub do not include generated motion files.

## Set up

Use **Unity 6000.0.24f1**, revision 11fa355cd605. Open UnityProject, then Assets/Scenes/Boot.unity. The build check rejects other Editor versions. The renderer writes the .bsc files to **UnityProject/MotionHD**. Keep them outside Assets. For a built Windows player put MotionHD beside Crossover.exe. The game also works when only one pack is installed.

To create the files locally, choose **Crossover > Motion HD > Render missing backgrounds** in the Editor outside Play mode. Alternatively run Render-HD.cmd with the .NET 8 SDK installed, or run the following command from UnityProject:

```sh
dotnet run -c Release --project Tools/Atelier/Atelier.csproj -- all MotionHD
```

Replace all with a number from 1 to 12 for a single pack. The renderer skips existing files with valid headers and lengths. If a file is damaged, move it outside MotionHD before regenerating. The Editor can be busy while rendering. Cancelling removes the unfinished file only. Allow 22 GB free for the pack, in addition to the project, Unity import cache and any builds.

## Choose a background

In **Customization > Playmats** choose a number. HD indicates the file is installed, LITE uses the game's built-in static fallback. The HD toggle applies to the menus and battlefield. Start Play mode again after copying new files. The player reads one frame at a time and skips late frames. Use a local SSD capable of sustained 187 MB/s for 30 fps. If frame pacing suffers switch off HD.

| File | Theme | Also used in |
| --- | --- | --- |
| Club-01.bsc | Solar Forge | Default battlefield |
| Club-02.bsc | Tidal Engine | Free battle |
| Club-03.bsc | Violet Sanctum | Home |
| Club-04.bsc | Jade Horizon | Playmats |
| Club-05.bsc | Dragon Circuit | Booster shop |
| Club-06.bsc | Glacial Gate | Deck builder |
| Club-07.bsc | Eclipse Choir | League |
| Club-08.bsc | Verdant Canopy | Playmats |
| Club-09.bsc | Ember Crown | Results |
| Club-10.bsc | Astral Tides | Playmats |
| Club-11.bsc | Amethyst Depths | Playmats |
| Club-12.bsc | Northern Lights | Story |

Each .bsc file contains a 32-byte little-endian header and 270 full-resolution RGB24 frames with the bottom row first. A frame is 6,220,800 bytes (1920 × 1080 × 3). Each nine-second loop is 1,679,616,032 bytes. All twelve together are **20,155,392,384 bytes** (20.16 GB or 18.77 GiB). This is uncompressed animation data. The size does not reflect the number of cards, rules or story chapters. The game streams one pack at a time.

## Validation

The .NET 8 renderer produced all twelve files sequentially. Each passed a SHA-256 readback, exact length check and a check for 270 distinct frames within the loop. [Reference hashes](Render-SHA256.txt) document that run. CPU and math runtime differences can affect local renders. For future integrity checks keep the .sha256 files generated locally by the CLI. Header checks alone cannot detect damaged pixels.

The independent rules simulation completed 3,200 matches. This test did not exercise Unity rendering, controls or Windows builds.
