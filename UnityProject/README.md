# Battle Spirits Crossover | Club edition

[Hướng dẫn bản Club và kiểm thử trên Windows](Docs/ClubSeason.md)

[33 mục cần kiểm tra](Docs/Checklist33.md) · [Báo cáo QA](Docs/QA_VALIDATION.json) · [Phim triệu hồi](Video/Art/README.md). Bản nâng cấp cần chạy lại `.\PlayCheck.ps1` trên Windows.

[Build và kiểm tra Windows](Docs/Windows.md) · [Âm thanh](Docs/Sound.md)

[Kỹ năng lá bài, cách chọn mục tiêu và luật Club+](Docs/CardRules.md)

[Thư mục hiệu ứng và hướng dẫn chỉnh trong Unity](Docs/Effects.md)

[Hướng dẫn giao diện 4K, tra mã và thay ảnh thẻ](Docs/Art4K.md)

[Nền thời gian thực và cách dọn tệp cũ](Docs/LivePlaymats.md) • Unity **6000.0.24f1**

Unity **6000.0.24f1**, desktop, offline, English. The project lives in `UnityProject` inside this branch. The game uses the supplied artwork and an independent C# rules engine.

## Club update • Unity 6000.0.24f1

Chọn **Customization → Playmats** để đổi sân. Nút **Background** chuyển giữa Lite, Full và Static. Không cần tạo tệp nền trước khi chơi.

* **Deck Builder → Edit Deck** — drag either row horizontally, use the wheel or click a side card to center it. Click the center to select it, then Add, Remove or Key Card. The lower row contains distinct cards sorted by cost. Undo restores counts and the key card. Back discards edits. Save requires 40–60 cards and at most three of each name.
* **Deck Builder → Bot Lab** — run 100 local tests of your saved deck against the four stock recipes. Results use fixed seeds and simplified rules. Close with Back. No rewards are issued.
* **Free Battle → CPU** — choose Standard or Tactical. Tactical estimates a follow-up play, considers available removal, BP, blockers and lethal damage. This is a local heuristic, independent of MDPro3. League uses Tactical.
* **Battle** — drag a hand card into the lower field to play or Flash. Swipe horizontally when holding more than eight cards. The field pulses at two Life or below. The music control on Home cycles between off and three levels.
* Four original synth loops are generated in memory after startup. Prism highlights, field lines, rotating seals and particles are drawn at runtime.

## Checks

The standalone C# simulation checks 3,200 standard matches, 3,200 mixed matches and 3,200 tactical mirrors. It checks legal deck size, card conservation, core balances, timeout and Soul ownership. It also renders and checks all four audio cues. Unity Editor and Play Mode were not available for testing.

## Open the project

1. Extract the whole archive. In Unity Hub choose Add project from disk and select **UnityProject**, the folder with Assets, Packages and ProjectSettings.
2. Let Unity restore its packages. Open **Assets/Scenes/Boot.unity**, choose 16:9 in Game View and press Play. See the [prefab map](Docs/PrefabUI.md) for screen layouts and runtime bindings.
3. For Windows, install the Windows x64 build module and use **Crossover > Build Windows x64**. The command checks the catalog before building to a new timestamped directory in Builds.

This is a separate project. It does not need MDPro3 or an existing installation of another game. It uses a new local save slot.

## Wide battlefield

- Select a card in hand, on either field, or on top of a trash pile to inspect it on the left. Zoom Art shows its illustration. Flip shows the sleeve. Glossary explains combat terms. Select again or use Zoom to inspect the print. Close the preview to resume automatic steps.
- Spirits occupy the front row. Nexus cards sit behind them. SPIRIT 3D is the default. Summoned Spirits remain visible above their cards, including while resting. SUMMON VIDEO plays a clip before landing on the 3D field. Select CARD ONLY to opt into flat cards.
- A moving teal or red arrow follows the current attack. Choosing a defender and pressing Confirm Block redirects it. A blue shield marks the block. Take Hit is unavailable when blocking is mandatory.
- The lower tray lists available blockers or Flash cards. Switch cycles through choices. View Field hides the tray. Options brings it back. Use Flash spends the displayed cost. Pass declines the Flash opportunity.

## First match

Select **Free Battle**, choose one of six opponents, cycle your deck name and start. The starting player draws but skips Core and Attack on turn one. Select a card then PLAY. Select an allied card to move cores. RECALL depletes a Spirit and sends it to Trash. The top of the field belongs to the opponent.

In Attack Step, select a ready Spirit and ATTACK. In Flash windows pick an eligible Magic or pass. Two consecutive passes end a window. The defender can choose a blocker or take damage. A declared block starts a second window. If the player has no legal Flash or blocker the game advances automatically. Right-click or Escape cancels selection or opens the battle menu. Select a card twice for the full printed face.

Story has three short chapters. Local League has six consecutive CPU opponents and saves round progress between wins. Customize changes sleeves, playmat color, avatar and AI speed. All cards are available from the outset. The shop offers five-card packs for 300 G, fixed sets and cosmetic upgrades. The starter recipes cover all 61 card codes. Foil progress is tracked separately.

## Decks and data

The four starter recipes are original 40-card builds. Deck Builder accepts 40–60 cards and a maximum of three copies per name. Switch the filter to mix colors. Copy and import use a clipboard string of 61 digits in catalog order. Save explicitly. Back discards draft edits.

* Assets/Resources/BSC/Catalog.json holds names, costs, reductions, BP, level thresholds and effect keys. Keep its order stable for existing deck codes.
* Cards contains the 61 full English card faces. Models contains the supplied transparent art. The game uses matching filenames for 42 cards and displays the original card for the other 19. There is no face for model 26RBS03-022.
* Actors contains the six individual portraits. The bundled Hero and Skins files come from Game Interface. The other mockups are design references, not clickable screenshots.
* Docs/Rules.pdf is the supplied guide. See Docs/QA.md for differences from printed card rules.

## Run checks

In Unity choose **Crossover > Validate assets and simulate 320 matches**. To test the rules without Unity, install the .NET 8 SDK and run from UnityProject:

```sh
dotnet run --project Tests/Simulation.csproj -- Assets/Resources/BSC/Catalog.json
```

This build contains no online matchmaking or account backend. It has not been tested in Unity Play Mode or packaged as a Windows executable.

## Spirit miniatures • Unity 6000.0.24f1

With **SPIRIT 3D** selected, open **Menu → Effects → Card Effects** during a duel. A Spirit summons and then idles on a rotating stand. Use Previous and Next to change cards. General FX → Attack or Guard previews the selected Spirit. A non-Spirit has no skeleton.

Each Spirit has a closed mesh with a UV-mapped illustrated front, a rounded back and blended bone weights. The main view faces the illustration. Back colours and volumes are inferred from the visible material. Hidden anatomy and cropped parts cannot be recovered from one image. The original geometric models are retained as fallbacks.

Run **Crossover → Export 42 editable Spirit rigs** in Unity Editor to generate a fresh SpiritExports folder under Assets. Each subfolder contains a mesh, prefab with Animation component, and four legacy clips. Drag a prefab into a lit or unlit scene and use the Animation window to inspect Summon, Idle, Attack and Guard. Repeated exports create separate folders. These editable copies are independent of live battle data.

The game loads prebuilt data. Regenerate the base skeletons with python Tools/Forge.py and then rebuild the illustrated meshes with python Tools/Sculpt.py. Keep the original catalog ordering or adjust the base designs. The generators are not needed during play.

## External project folders

[Hướng dẫn cấu trúc và thay dữ liệu Battle Spirits](Docs/ThuMuc.md)

## Replay and duel media

- [REPLAYS and demo](replay/README.md)
- [Character voices and captions](Sound/Voice/README.md)
- [Spirit summon movies](Video/Art/README.md)

The Win64 publisher includes the demo and default media. Custom voices and personal recordings stay local.

## Compile and check the Windows target

Close this project in Unity first. From UnityProject in PowerShell run
`powershell -NoProfile -File .\CheckCompilation.ps1`. For a custom installation
pass `-Editor "D:\Unity\6000.0.24f1\Editor\Unity.exe"`. The script starts Unity
6000.0.24f1 in batch mode, checks both assembly graphs, prefab bindings, shader
import, assets and 320 CPU simulations. Logs go to `Logs/Compilation-*.log`.
It does not enter Play Mode or create an executable. Use BuildCheck.ps1 for a player build.

In the Editor, **Crossover → Check script assemblies** checks ownership alone.
Outside Unity, `python Tools/Tests/verify_assemblies.py` checks the assembly
definitions, references and direct package requirements. Its `--runtime` and
`--editor` options list the two source sets for independent C# checks.

[Assets và Data trên Unity 6000.0.24f1](Docs/Layout.md)

## Unity packages and presentation

Open UnityProject with Unity 6000.0.24f1. The first import needs Git on PATH and network access to GitHub and Unity's package registry. UPM resolves Addressables 2.4.6 and both Spine 4.2 packages at the same pinned Git revision. Review the [Spine runtime terms](https://esotericsoftware.com/spine-runtimes-license) before use and distribution.

[Five local groups](Assets/AddressableAssetsData/README.md) are prepared after import. With Unity closed, run the following from UnityProject in Windows PowerShell for a batch verification with the Editor. This imports packages and builds local Addressables without entering Play Mode.

```powershell
.\Tools\Tests\VerifyUnity.ps1
```

### Spirit roster preview

[Front view](Docs/SpiritRoster.jpg) · [36 degree view](Docs/SpiritAngle.jpg)

These Blender previews show the baked meshes in catalog order. Unity uses a different camera and shader. The original art defines the visible extent of the character, including illustrations that end at the waist.

The sculpt generator uses NumPy, SciPy and Pillow. For each form in Tools/Sculpt.py, ANATOMY sets the body centre, face ellipse and limbs in percentages of canvas size. Update those anchors when replacing the illustration in Assets/Texture/Resources/BSC/Models. Rerun the sculpt generator, then python Tools/RuntimeData/indexes.py and python Tools/Tests/verify_sculpt.py. Keep each BSC/Sculpt file paired with the matching BSC/Models PNG. Re-export previously generated SpiritExports prefabs for independent use.
