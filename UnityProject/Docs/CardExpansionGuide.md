# Card pool and deck exchange

## Shipped baseline

The reviewed set includes 61 distinct codes in both catalogs, English locale and CardPresentation. Data/SpecialCards.json contains seven Club+ overrides matching the catalog exactly. Each of the 61 has a readable Cards PNG, Restored JPG and Restored4K JPG. Recheck with `python Tools/Tests/verify_card_prints.py`, `verify_restored.py` and `verify_card_layers.py` from UnityProject.

26RBS03-022 is a separate 1414×1113 RGBA illustration in BSC/Models. It has no catalog entry, English rules or printed face in this set. ResolvePrintAsset falls back from a print to restored art and then the exact model texture. MissingFace keeps the inspector readable without promoting an illustration to an original print. A card with no artwork uses the shared procedural background. Supply verified data if adding this code as an expansion.

## Installation and versioning

1. In a writable offline installation, copy [Cards.example.json](../expansions/Cards.example.json) to `expansions/Cards.json`. Restart and search for CLUB-001. The pool should now have 62 cards, with three owned Scout copies. Standard smoke runs deliberately isolate the base catalog.
2. Append entries without rearranging existing ones. Catalog order preserves the original 61 indices. Deck files and replay snapshots use codes, while foil, key and legacy preferences can use numeric positions. Keep your manifest with your saves, replay and media files. Back up before removing an entry. Set `expansions=0` in Data/config.conf to disable the overlay for troubleshooting.
3. Version 1 accepts 451 additions at most (512 total) within the content reader's 1 MiB limit. A duplicate or malformed row rejects the whole overlay with a warning. The shipped catalog and starter recipes are never written. The standalone catalog validator still checks the 61 base records only.

## Row contract

| Field | Accepted values |
|---|---|
| family, rarity, owned | Display family up to 90 characters, C/R/M/X and 0–3 starting copies. X must match the pack rule for -X or -CX in the code. |
| card.code, title | Unique uppercase letters/digits with a hyphen, at most 48 characters. Plain title of at most 110 characters. All prints sharing a title share a three-copy cap. |
| kind, side, cost, reduce | Spirit, Nexus or Magic. Side 0 red, 1 purple, 2 green or 3 blue. Cost 0–30. Reduction 0 through cost. The four playable side indices remain fixed. |
| bp, level, high | Spirit Lv1 BP, Lv2 core threshold and Lv2 BP. Optional lv3Cores must exceed level and include lv3BP. Magic uses zeroes. Nexus uses a positive Lv2 threshold and zero BP. |
| copies, families | Keep copies at 0 to exclude additions from starter recipes. Families uses the engine's exact family tokens separated by ・. |
| skill, effect | Use an existing same-kind skill from Data/pack/Catalog.json and supply its effect text. The template uses a vanilla Spirit. Standard flags such as exSymbol, inherit and soulMagic follow Card. New rule primitives and Club+ scripts are outside this data format. Text does not execute. |
| model | Set true for Spirits eligible for media and projection. Use false for other types. |

For localization add a matching code and effect to the cards array of `Data/locales/<locale>/cards.json`. The locale comes from Data/config.conf. The manifest effect remains the default. Preserve existing entries.

## Optional media slots

Each slot derives its filename from the code. No absolute paths or executable scripts are accepted in the manifest.

| Slot | Location relative to the installation |
|---|---|
| Original full print | Picture/DIY/CLUB-001.png |
| Clean illustration | Picture/Artwork/CLUB-001.png |
| Small illustration | Picture/Artwork/Preview/CLUB-001.png |
| Projection image | Platforms/StandaloneWindows64/MonsterCutin/CLUB-001.png or Picture/Closeup/CLUB-001.png |
| Summon film | Video/Art/CLUB-001.mp4 |
| 4K zoom | Assets/StreamingAssets/BSC/Restored4K/CLUB-001.jpg in the Unity project, with a matching imported BSC/Restored asset |

The player supports the existing projection format. A PNG does not create a skinned rig. New authored model assets must follow the existing Spirit pipeline. The official media restore tool checks the original 42 movies only.

## Deck tools and checks

Deck List → Manage renames the current slot, clones its list and key into another slot after confirmation, or restores the selected slot to its original starter. Cosmetics and ownership stay on the destination. Copy Recipe writes JSON with version 1, key code and an array named cards containing a code per physical copy. Import accepts that format or a legacy count string. It validates 40–60 cards, owned counts, title limits and key membership before opening an unsaved draft.

Verify on Windows by cloning into a spare slot and cancelling deletion first. Check pasted unknown codes, a fourth repeated title and a missing key. None should change the saved recipe. Confirm a valid import saves and reopens. Check the advice strip with zero Magic and with few early plays. Switch Rails/Grid while scrolling each row and ensure selected IDs, quantities, skins and independent positions remain correct. Profile CPU and allocations with a large manifest before certifying frame times.
