# Battle Spirits Crossover | Club edition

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

Story has three short chapters. Local League has six consecutive CPU opponents and saves round progress between wins. Customize changes sleeves, playmat color, avatar and AI speed. All cards are available from the outset. The shop awards cosmetic foil duplicates for local BC only.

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

The 42 stylized designs use manually specified colours and anatomy inspired by the supplied front art. Their backs and hidden features are interpretations. Each combines closed 3D parts in a SkinnedMeshRenderer with rigid one-bone weights per part. The models use vertex colours and a shared toon shader. They have no photo textures or facial rig. Parts can intersect in extreme poses. A shared camera isolates layer 30 in the built-in pipeline. Light VFX reduces render target resolution.

Run **Crossover → Export 42 editable Spirit rigs** in Unity Editor to generate a fresh SpiritExports folder under Assets. Each subfolder contains a mesh, prefab with Animation component, and four legacy clips. Drag a prefab into a lit or unlit scene and use the Animation window to inspect Summon, Idle, Attack and Guard. Repeated exports create separate folders. These editable copies are independent of live battle data.

The runtime uses the same recipes directly. To change them, edit Tools/Forge.py and run `python Tools/Forge.py` in UnityProject before reimport. This regenerates Resources/BSC/Figurines.txt (base64 gzip JSON, 13 rotation keys per bone per action). Keep the layout of the catalog or update the design order to match. No Blender, Python or network dependency at play time.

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

[Compare the 42 models in bind pose](Docs/SpiritRoster.jpg). This Blender contact sheet uses the mesh recipes in catalog order, six figures per row. Unity uses its own enamel shader, camera and animated poses.

In Tools/Forge.py, each form has two secondary colours, a summon flare and twist, wind-up and contact frames, pitch, travel arc and limb accent. The field uses the contact frame at the end of the charge and plays recovery during impact. A triangular panel (type 2000 in the packed data) uses three bind-space vertices and one joint. Keep the generator, Figurines.txt and SpiritFigure.cs together when updating. Run `python Tools/Tests/verify_figures.py` after regeneration. Re-export any previously generated SpiritExports prefabs to get updated geometry and tracks.
