# RC1 · Windows visual review

Start with the [Windows sign-off summary](QA.md). All player checkboxes remain open for Round 12 on `c535cb9`.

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

The check reads both catalogs, the printed families and every locale. Japanese `families` rule keys are reported separately. The display layer uses translated family labels. CardFace lacks U+2605. KEY uses a procedural gold star. Check the icon at all four scales and verify it disappears on reuse. A missing glyph in translated text still fails preflight.

Test movie restoration in a disposable checkout under a path with spaces. Run `python Tools/Media/restore_movies.py` with an empty placeholder in Video/Art. Confirm the pinned checksum passes, a bad download leaves the placeholder untouched, and a nonempty custom file is reported and preserved while the remaining clips are checked. In a read-only deployment or when the optional directory is absent, check the smoke log for the missing-only probe. Test the actual fallback burst in a writable build using Full pace and movie presentation.

## Round 11 visual craft review

From UnityProject, run the read-only preflight before collecting Windows captures.

```powershell
python Tools/Tests/verify_card_layers.py
python Tools/Tests/verify_movie_restore.py
python Tools/Tests/verify_round11.py
```

The third check inspects Prism bindings, utility control bounds at canvas scales 1, 1.2, 1.6 and 2.4, and the correspondence between smoke labels and the 14 rows above. Windows smoke also switches a hidden card from foil to normal and checks the live Collection header, filter and glow. A sheet built with reference stand-ins checks only the image assembly process. All visual and timing checks below await real player runs.

Inspect the PNGs at native size. Use live mouse input for motion, cancellation and hit testing. For each resolution record the build, graphics device, settings and capture folder.

| Scene and reference | Live check | 1080p | 4K |
|---|---|---|---|
| Foil/Hologram · Card Template Framework | Compare normal, M, X and KEY cards. Move the cursor across the print. Check that shine stays off rules and BP. Scroll away and back, then switch finish and confirm no stale rim. | [ ] | [ ] |
| 3D Spirit contact shadow & idle · Field Battle Spirits | Compare a grounded and a flying figure through idle, attack, exhaustion and recovery. Watch the contact point, shadow width, edge light and legibility of both BP pills. | [ ] | [ ] |
| HandFan parting · Deck Edit and Field Battle Spirits | Sweep across a full hand in both directions. Check that neighbours make room and release outside the field restores the fan without a stuck highlight. | [ ] | [ ] |
| LivePlaymat attribute recipes · Field Battle Spirits | Cycle Club teal, Red ember, Purple amethyst, Green emerald, White frost, Yellow gold and Blue sapphire. Cross the two-Life threshold and check gold actions, Life and Soul against each surface. | [ ] | [ ] |
| Story/VS mood lighting · Story Mode and Free Battle | Compare dialogue and versus portraits, eyes and subtitle contrast. Skip during the transition and check for a lingering veil or light. | [ ] | [ ] |
| Result celebration · Victory Match Result | Finish a win and a defeat. Verify that the reward totals and next actions remain readable through the burst and after rematch. | [ ] | [ ] |
| Utilities · Main menu and In-Battle Card Inspection | Complete Bot Lab and inspect all four bars, counters, core curve and longest title. Preview general effects. Switch Collection filters and finishes, replay and return with BACK. Verify the header clears both filters and quantity. | [ ] | [ ] |

Repeat the field at 1600×900 and 2560×1440. Exercise Lite, Balanced, Full and a static backdrop, including a run without optional movies. In the Profiler compare warmed-up idle, hand sweep and attack sequences at 1080p against the 16.67 ms frame budget. Inspect GC Alloc for each Update and compare live materials and textures after repeated gallery and inspector exits. Attach timings and exceptions before marking a pass.
