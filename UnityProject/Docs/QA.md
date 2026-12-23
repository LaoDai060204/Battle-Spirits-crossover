# Round 13 Windows Test & Sign-Off Summary

Live inspection after `a89a183` · 2026-12-23 · **Pending Windows verification**

Close the Editor. Use a Windows desktop with a GPU, licensed Unity 6000.0.24f1, Windows Build Support, Python and the repository’s Game Interface references. Run these three commands from UnityProject in PowerShell.

```powershell
python -m pip install "Pillow>=9.1"
.\PlayCheck.ps1 -VisualReview
python Tools/Tests/visual_parity.py
```

Require exit code 0, `CLUB_SMOKE_PASS` in both Play and Smoke logs and 14 fresh PNGs from that run. Check actual dimensions in `BSC_VISUAL`. Review VisualParity.jpg and original pixels. Repeat at UHD using [VisualParity](VisualParity.md). Launch the same player normally with a disposable profile for real input, audio, persistence and display changes.

## Independent duel flow

- [ ] Require `BSC_SMOKE_LIVE_READER_PASS` before the final pass in both logs. Phases 56–57 verify Pause, then keep Action Log and a zoomed print open while the bot summons that card from hand, attacks and hands over Block. The test clicks the alert and confirms a block. It accelerates ticks and invokes button listeners directly.
- [ ] At both AI speeds inspect a Spirit that leaves the field. Pan, zoom and open Glossary. Confirm the print survives, audio continues and Flash or Choose stays pending. Check Esc, right click, outside click and direct response without click-through. Check Pause still stops play.
- [ ] Profile 20+ turns on the target laptop, including simultaneous triggers, pause, rematch and both Tag legs. Record GC allocations and verify no stale input or attack markers.

## Ten live checks

1. [ ] Read all 61 prints at native size. Long titles, SuitName, rules, levels and BP fit. The gold KEY star is intact. C/R/M/X finishes clear on reuse and Lite/Static stop animated sheen.
2. [ ] Alternate Inspector, original print and Collection 50+ times at 4K. Zoom, close during load and reopen. Compare warmed texture, material and native memory snapshots after deferred cleanup.
3. [ ] In Deck Desk try Ctrl+F, nested Esc, chips, rails/grid, Test Hand and JSON round trip. A truncated paste shows a coral error and preserves the draft.
4. [ ] Sweep hands of 1, 2, 4 and 8+ cards. Exit rapidly and cancel mid-drag. Check tilt, padding, order, highlights and paging controls.
5. [ ] Reopen Reaction Zoom twice, cancel payment, skip choices, then inspect Timeline and replay markers. Verify BP pills, target lines and input clear without losing priority.
6. [ ] Compare seven playmats, six motifs and grounded/flying shadows at 900p, 1080p, 1440p and UHD. Cycle Static, Lite, Balanced and Full. Summon 26RCB01-043 in both field modes. Inspect immediately, test a nested summon and confirm no modal, skip hint, center figure or input delay. Check idle effect pools.
7. [ ] Switch Story AUTO/LOG/SKIP, League and TAG FINAL rapidly. Double-click starts, advance to leg two and rematch. Check portraits, controls and the restored lead deck.
8. [ ] Exit pack opening early, restart and verify exactly one charge and grant. Check duplicate refund, readable reward totals and clickable Result actions during bursts. Test damaged saves on a disposable copy.
9. [ ] Switch tracks and pages during Life break, skip and resume. Listen for a smooth recovery to one music track. Check sound test and missing OST fallback.
10. [ ] Exercise supported window modes, VSync and frame caps. Let DISPLAY expire after 12 seconds, then repeat with Esc, tab change and Pause closure. Verify rollback and KEEP persistence after restart.

Record build, hardware, resolution, settings, exceptions and logs. Profile warmed gameplay separately from smoke and capture. Check CPU/GPU frame times against 16.67 ms at 1080p and inspect GC Alloc in idle, sweep and combat. Smoke FPS includes loading and instrumentation. Only mark sign-off after attaching player evidence.

## What automation covers

Smoke tests malformed import without touching the clipboard, scripted fan events, skip during ducking, mix recovery and synthetic DISPLAY close/expiry. Phase 55 logs `BSC_SMOKE_TEXTURES` after 5 and 55 same-card cycles. It compares surviving textures observed on panel RawImages. Global counts are diagnostic. Check actual 4K decoding, GPU memory, playback, physical input and window changes separately.

See [QA_VALIDATION.json](QA_VALIDATION.json) for offline evidence and [CardRules.md](CardRules.md) for rules limitations. Historical laptop results predate this candidate.


## Offline priority audit

Roslyn C# 9 reference compilation with warnings as errors and 9,600 standalone matches passed. The additional LivePriority run completed 576 matches, with at most 85 actions. The six profiles played both seats against the default bot on 16 starter deck pairings. Wins per 96 were Aggro 47, Guard 33, Control 43, Ramp 46, Tempo 49 and Tactical 50. Guard merits further balance testing. No priority or payment assertion failed.

To repeat, compile `Tools/Tests/LivePriority.cs` as a .NET 8 console entry point with the runtime sources listed in `Tests/Simulation.csproj` (Battle, ClubBot, DeckFile and ClubScore). Pass the UnityProject directory as the only argument.
