# Round 15 · Windows release check

**Pending** · Unity 6000.0.24f1 with Windows Build Support · code `99b2ae097be1f9448bcfbf126a26c213304c3a7d` · base `f51eae2`

Close Unity. In PowerShell from UnityProject, use Python 3 and a desktop GPU. Stop on errors.

```powershell
python -m pip install "Pillow>=9.1"
.\PlayCheck.ps1 -VisualReview
python Tools/Tests/visual_parity.py
$game = (Get-ChildItem Builds/Windows-*/Crossover.exe | Sort-Object LastWriteTime -Descending | Select-Object -First 1).FullName
$shots = New-Item -ItemType Directory -Path ("Logs/Visual-" + (Get-Date -Format yyyyMMdd-HHmmss) + "-4K")
Start-Process $game -Wait -ArgumentList ('-clubSmoke -clubVisuals "{0}" -screen-fullscreen 1 -screen-width 3840 -screen-height 2160 -logFile "{0}/Player.log"' -f $shots.FullName)
python Tools/Tests/visual_parity.py $shots.FullName
```

Require clean Play and Player logs with BSC_SMOKE_LIVE_READER_PASS, BSC_SMOKE_CROSSFADE_PASS, BSC_SMOKE_PARITY_PASS and CLUB_SMOKE_PASS. Verify actual resolution, 25 fresh frames per run and all [26 reference comparisons](VisualParity.md). Open the same executable normally with a disposable profile. Repeat every row at both resolutions.

| # | Interactive check | 1080p | 4K |
|---|---|---|---|
| 1 | Rapid Menu, Story, Shop and Back. Check fades, hover, Rank and balances. Esc dismisses one layer. | [ ] | [ ] |
| 2 | Deck search, Ctrl+F, Esc, wheel, arrows, rail/grid swap, all Bot Lab bars and invalid paste recovery. | [ ] | [ ] |
| 3 | Inspect all 61 prints for clean text, KEY edges and border-only foil. Pan, wheel and double-click fit. Close during load 100 times and compare warmed texture memory. | [ ] | [ ] |
| 4 | Sweep hands of 1–10 cards. Cancel a drag with Esc, focus loss and turn change. No reorder, stuck lift or unintended play. | [ ] | [ ] |
| 5 | Keep Action Log or Zoom open across both bot speeds. Respond to a pending block, Flash or choice. Check BP, payment cancel, effect order and replay. | [ ] | [ ] |
| 6 | Across seven mats, summon, guard, break Life, skip and rematch. Verify no movie popup or lingering recoil. Check optional figures and pressure lighting. | [ ] | [ ] |
| 7 | Switch tracks rapidly, mute during Life Break and resume. Check duck recovery, voice clarity, hover and Core bursts. | [ ] | [ ] |
| 8 | Use Space, Auto, Log and Skip. Check Guide 1–4, quiz reset, both TAG FINAL legs and the distinct result actions. | [ ] | [ ] |
| 9 | Exit opening early, reload and verify exactly one grant and duplicate refund. Equip a sleeve and mat. Confirm display rollback. | [ ] | [ ] |
| 10 | Profile 20+ warmed turns outside capture. Log CPU/GPU ms, GC Alloc, RAM and VRAM during idle, hand sweeps and combat. Target 16.67 ms at 1080p. | [ ] | [ ] |

Attach GPU, settings, logs and exceptions before sign-off. [Offline evidence](QA_VALIDATION.json) · [Rules limitations](CardRules.md) · [Engineering notes](SteamParityRoadmap.md)
