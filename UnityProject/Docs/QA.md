# Stability gate · 2026-12-19

[Checklist33.md](Checklist33.md) records the new scope. The previous laptop run predates these changes. Repeat [Windows.md](Windows.md) before declaring the updated player verified.

## Fault checks on a disposable copy

- Move a sculpt and its meta out of Assets before Play Mode. The affected Spirit must show a playable 2D card. Restore both files before building.
- In SUMMON VIDEO mode with full effects at normal speed, test an absent and a damaged movie. Check that the summon continues and the stand reappears. Restore the originals.
- Break only the packaged Catalog.json in a test project. Check startup via Data/pack/Catalog.json. With both invalid, expect a visible startup error and no duel.
- These tests are separate from the full-content smoke check, which intentionally fails on missing rigs or a broken backup.

## Historical checks



## Checked outside Unity

* Source revision 15920e5b39e47b421f39b795745543342a80e2d1. Compared each of 140 original file hashes with the Git tree. The runtime copies selected assets without changing their bytes.
* Compiled runtime C# with Roslyn C# 9 against Unity 2021.3 reference assemblies and a locally adapted uGUI reference build. This exercised the legacy input path. It does not verify the Input System path, Unity Editor scripts, import, layout, audio or rendering in Unity 6000.0.24f1.
* Executed Tests/Simulation.cs on .NET 8. All 3,200 seeded games ended. Each of 16 ordered starter-deck pairings played 200 games. Wins by deck were 747 Crimson Wings, 831 Dark Purple, 762 Green Abyss and 860 EX-AID. The bots used Flash 1,723 times. These counts test termination and state integrity, not competitive balance.
* Explicit checks cover opening resources, deck exhaustion at Start, 39/60/61 cards, copy limits, defender priority and equal BP. During simulations the tests check card conservation, core bounds and Soul Core location.
* Fixed the previous build's draw-time deck loss, hand cap, fixed opening Life overrides, five-card board limit and two-deck assumptions.

## Implementation scope

The supplied PDF is broader than this offline ruleset. Selected skills now offer a first target picker. Other targets and timing remain simplified. See CardRules.md. Printed card text is preserved in the images. The simulator does not reproduce every printed condition, optional choice, cost substitution, protection, ordering or once-per-turn interaction. Soul payment, EX/Succession, summoning from Trash, level conditions and family checks are simplified. Some advanced effects including F Change and several optional activated effects are not implemented. Burst, Mirage, Brave fusion, Contract, Kourin, Tensei, Ultimate and ranked restrictions are not implemented. There is no network competition, paid shop or fully rigged character animation.

## Unity acceptance checklist

1. Open Boot, confirm all menu buttons respond and try both 16:9 and ultrawide Game views.
2. Cycle all six portraits. Open all four starter decks. Inspect a Spirit and a Magic, view their art, then flip the sleeve.
3. Edit a deck, save, reload, import and verify the cost curve. Check that Back discards the draft.
4. Play a match. Check first-turn skip, core depletion confirmation, Flash passes, blocking, equal BP, concede and result rewards.
5. Buy a pack and verify the BC balance falls by 300 once. Check foil highlights and persistence after restarting.
6. Validate the project and build Windows x64 using the Crossover menu. Record the Editor log and any failing interaction.

## Checklist follow-up

See [Checklist33.md](Checklist33.md) for each interaction and [QA_VALIDATION.json](QA_VALIDATION.json) for current results. Earlier Windows logs predate this patch. The updated smoke path exercises deck style, signature replay, all sound-test buttons, collection finish and league profiles. It cannot judge rendered quality, volume or timing.

Run `python Tools/Tests/verify_media.py --require-movies` after restoring movies, or pass `--movie-dir PATH` for a separate folder containing the 42 MP4 files. The verifier uses the project's manifest. Run `python Tools/Media/club_sfx.py` for the nine SFX. The simulation includes a synthetic three-level Spirit. The supplied two-level cards are unchanged.
