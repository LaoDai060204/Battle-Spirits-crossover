# Battle Spirits Crossover | Club edition

[Hướng dẫn tiếng Việt](Docs/MotionHD.md) • Unity **6000.0.24f1**

**Motion HD** • See [setup and size](Docs/MotionHD.md) for the 12 optional animated backgrounds. Use Crossover > Motion HD > Render missing backgrounds to generate them locally.
Unity **6000.0.24f1**, desktop, offline, English. The project lives in `UnityProject` inside this branch. The original folders remain intact. The game uses the supplied artwork and an independent C# rules engine.

## Open the project

1. Extract the whole archive. In Unity Hub choose Add project from disk and select **UnityProject**, the folder with Assets, Packages and ProjectSettings.
2. Let Unity restore its packages. Open **Assets/Scenes/Boot.unity**, choose 16:9 in Game View and press Play. Menus are generated at runtime.
3. For Windows, install the Windows x64 build module and use **Crossover > Build Windows x64**. The command checks the catalog before building to a new timestamped directory in Builds.

This is a separate project. It does not need MDPro3 or an existing installation of another game. It uses a new local save slot.

## First match

Select **Free Battle**, choose one of six opponents, cycle your deck name and start. The starting player draws but skips Core and Attack on turn one. Select a card then PLAY. Select an allied card to move cores. RECALL depletes a Spirit and sends it to Trash. The top of the field belongs to the opponent.

In Attack Step, select a ready Spirit and ATTACK. In Flash windows pick an eligible Magic or pass. Two consecutive passes end a window. The defender can choose a blocker or take damage. A declared block starts a second window. If the player has no legal Flash or blocker the game advances automatically. Right-click or Escape cancels selection or opens the battle menu. Select a card twice for the full printed face.

Story has three short chapters. Local League has six consecutive CPU opponents and saves round progress between wins. Customize changes sleeves, playmat color, avatar and AI speed. All cards are available from the outset. The shop awards cosmetic foil duplicates for local BC only.

## Decks and data

The four starter recipes are original 40-card builds. Deck Builder accepts 40–60 cards and a maximum of three copies per name. Switch the filter to mix colors. Copy and import use a clipboard string of 61 digits in catalog order. Save explicitly. Back discards draft edits.

* Assets/BattleSpiritsCrossover/Resources/BSC/Catalog.json holds names, costs, reductions, BP, level thresholds and effect keys. Keep its order stable for existing deck codes.
* Cards contains the 61 full English card faces. Models contains the supplied transparent art. The game uses matching filenames for 42 cards and displays the original card for the other 19. There is no face for model 26RBS03-022.
* Actors contains the six individual portraits. The bundled Hero and Skins files come from Game Interface. The other mockups are design references, not clickable screenshots.
* Docs/Rules.pdf is the supplied guide. See Docs/QA.md for differences from printed card rules.

## Run checks

In Unity choose **Crossover > Validate assets and simulate 320 matches**. To test the rules without Unity, install the .NET 8 SDK and run from UnityProject:

```sh
dotnet run --project Tests/Simulation.csproj -- Assets/BattleSpiritsCrossover/Resources/BSC/Catalog.json
```

This build contains no online matchmaking or account backend. It has not been tested in Unity Play Mode or packaged as a Windows executable.
