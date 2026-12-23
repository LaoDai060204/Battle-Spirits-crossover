# Round 9 · Windows visual review

Close Unity 6000.0.24f1. From UnityProject run the following in PowerShell.

```powershell
.\PlayCheck.ps1 -VisualReview
python -m pip install "Pillow>=9.1"
python Tools/Tests/visual_parity.py
```

The script writes VisualParity.jpg in the latest Logs/Visual-* run. Pass a specific run directory as the first argument to compare an older capture. The left column shows Game Interface originals. The right column shows the Windows build. Use the sheet for layout and the original PNGs at 100% for text, detail and clipping.

For a separate 4K run on a UHD display, use the executable printed by PlayCheck and an empty folder.

```powershell
$shots = New-Item -ItemType Directory -Path ("Logs/Visual-" + (Get-Date -Format yyyyMMdd-HHmmss) + "-4K")
$game = (Get-ChildItem Builds/Windows-*/Crossover.exe | Sort-Object LastWriteTime -Descending | Select-Object -First 1).FullName
Start-Process $game -Wait -ArgumentList ('-clubSmoke -clubVisuals "{0}" -screen-fullscreen 1 -screen-width 3840 -screen-height 2160 -logFile "{0}/Player.log"' -f $shots.FullName)
python Tools/Tests/visual_parity.py $shots.FullName
```

Confirm CLUB_SMOKE_PASS in the log and actual dimensions on the sheet before signing off. Mark both columns separately. A defeat uses the same layout as Victory. Glossary and Opening use the nearest corresponding reference.

| Capture | Reference | Check | 1080p | 4K |
|---|---|---|---|---|
| Menu.png | Main menu.png | Toya rim, vignette and footer mouse hints remain distinct | [ ] | [ ] |
| DeckList.png | Deck Select.png | Connectors clear the sleeve, key card, stats and actions | [ ] | [ ] |
| DeckEdit.png | Deck Builder.png | Full seal, name, rules and footer fit without overlap | [ ] | [ ] |
| DeckRails.png | Deck Edit.png | Both bands and centered quantity controls stay clear | [ ] | [ ] |
| Inspector.png | Card Template Framework.png | Full frame, sharp cost, level and serial, no clipped art | [ ] | [ ] |
| FreeBattle.png | Free Battle.png | Six distinct emblems, faces and difficulty rows align | [ ] | [ ] |
| Opening.png | Field Battle Spirits.png | Both player portraits, Life and Reserve fit at opening | [ ] | [ ] |
| Result.png | Victory Match Result.png | Banner contrast and complete reward totals | [ ] | [ ] |
| Customization.png | Customization.png | Consistent glass border, tab and Back alignment | [ ] | [ ] |
| Shop.png | Booster Pack Shop.png | Four foil seals with readable titles and different art | [ ] | [ ] |
| Pack.png | Pack Opening.png | Five faces, no overlapping rarity or refund tags | [ ] | [ ] |
| Field.png | Field Battle Spirits.png | Active side rim and upright Spirit stats | [ ] | [ ] |
| FieldInspector.png | In-Battle Card Inspection.png | Left print clear of field and command bar | [ ] | [ ] |
| FieldGlossary.png | Holy Angel Shaltiel Effect.png | Long text stays above glossary actions | [ ] | [ ] |

During interactive play also check wheel scrolling versus deck paging, hover both slider thumbs, switch Flash priority, zoom and close without playing a card, and block to check the trail stops at the defender. Check Story dialogue and the four Guide steps separately. Static frames cannot verify animation timing or hit targets.

## Round 9 interactive sign-off

Run these checks manually on the Windows executable without `-clubSmoke`. The smoke test invokes callbacks and Back directly. It cannot prove physical keyboard handling or audio continuity.

| Flow | Pass condition | 1080p | 4K |
|---|---|---|---|
| Story | Read a dialogue, advance once and skip another. The text and portrait clear before combat and only one match starts. | [ ] | [ ] |
| Guide | Open from Pause. Read 1 / 4 through 4 / 4, including the last line of each callout. Esc returns to Pause, then Battle. Repeat with right-click. | [ ] | [ ] |
| Deck Edit | Type a name. Press Ctrl+F and type a different ID. The entire name is replaced. Escape dismisses the filter, then any focused search, then the desk on separate presses. Try rapid wheel scrolling and Rails/Grid. | [ ] | [ ] |
| Inspector | Open Details and View Original Print. Esc returns to Details, then to the same deck. Reopen several times and confirm clicks still reach the deck. Check repeated 4K browsing for increasing texture counts in the Profiler. | [ ] | [ ] |
| Combat | Check EFFECT X / Y on simultaneous triggers. Pick a source, resolve nested decisions and check progress against remaining eligible triggers. Reopen Reaction Zoom twice without consuming Flash. Skip the turn pulse with a click. | [ ] | [ ] |
| TAG FINAL | Confirm Deck 1 vs Toya and Deck 2 vs Miyabi before choosing the partner. Win both in order. Retry with a loss. Confirm no previous portrait flash, trail or veil remains in the next match. | [ ] | [ ] |
| Media | Switch Menu, Story, League and Battle rapidly. Listen for smooth fades and test Pause mute, AI speed and all summon speeds. Skip a movie while loading, then rematch. | [ ] | [ ] |

### Font and movie preflight

```powershell
python -m pip install fonttools
python Tools/Tests/verify_card_glyphs.py
```

The check reads both catalogs, the printed families and every locale. Japanese `families` rule keys are reported separately. The display layer uses translated family labels. U+2605 falls back to an asterisk.

Test movie restoration in a disposable checkout under a path with spaces. Run `python Tools/Media/restore_movies.py` with an empty placeholder in Video/Art. Confirm the pinned checksum passes, a bad download leaves the placeholder untouched, and a nonempty custom file is reported and preserved while the remaining clips are checked. In a read-only deployment or when the optional directory is absent, check the smoke log for the missing-only probe. Test the actual fallback burst in a writable build using Full pace and movie presentation.
