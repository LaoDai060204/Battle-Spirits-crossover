# Round 10 | Offline Windows release checklist

Target Unity 6000.0.24f1. The following contracts are implemented. Windows sign-off is still open.

| Area | Runtime integration | Evidence or follow-up |
|---|---|---|
| Deck and catalog | Arena calls `LoadExpansions()` after base validation and before localization. `ResolvePrintAsset` handles illustration-only 26RBS03-022. `BindDeckLibrary`, `EncodeExchange` and `DecodeExchange` connect management, health advice and clipboard recipes. | [Manifest guide](CardExpansionGuide.md). Preserve indices. Existing skill vocabulary and four playable sides apply. Delete restores the starter slot. |
| Battle presentation | `StampAt` dispatches six motifs to 12 reusable slots. Guard and Soul contribute white and gold. `ResetImpulse` and `SkipCinematics` retire the field push and bursts. | Test all six in the gallery. Check BP-scaled clashes, missing-film bursts and immediate rematches. |
| Combat and replay | `ToggleTimeline` opens the event drawer. `CloseTimeline` follows the reader in Back order. `PreviewPower` and `PreviewDefense` feed hover comparisons. `ReplayMarkers` indexes Life drops and additional X-Rare field copies. | Log lookup uses the longest matching card title in each message. Check both TAG recordings and cases with two copies. |
| Story and rivals | `StoryConversation`, `CloseStoryLog`, `ExpressionFor`, `UpdateExpression` and `MatchSplash(ref bool)` connect chapter dialogue, VS and result portraits. Recap displays `PlayerFlashCount`, `TotalDamage` and `TacticalTip`. | [Script sheet and expression slots](StoryDialoguePack.md). Confirm a single opening voice and test skip during transition. |
| Audio and packs | `SpeakPack`, `MatchFanfare`, positional `PlayCue` and `SoundTest` connect custom audio, nine SFX previews, Jukebox and pack reveal timing. | [Audio contract](../Sound/README.md). Test empty, malformed and missing optional files with built-in audio. |
| Tactical play | `ApplyDailyMatch`, `AnalyzeFinish`, `MilestoneHome` and `ClaimMedals` link UTC-seeded practice, recap and 15 local rewards. | [Progression and 1,920 profile matches](AchievementsAndProgression.md). Confirm claimed rewards survive restart. |
| Display and lifecycle | DISPLAY in Customization and Pause previews supported resolutions and three modes with a 12-second rollback. KEEP saves display settings, VSync, cap and VFX tier. `WarmImages` budgets inactive art. | VSync takes precedence over cap. Editor cannot change the player window. Smoke uses a synthetic supported mode and isolated reward counters. |

## Memory and verification

- Run `python Tools/Tests/verify_round10.py`, `python Tools/Tests/verify_restored.py`, `python Tools/Tests/verify_card_layers.py` and `python Tools/Tests/verify_card_glyphs.py` from UnityProject. The preflight checks all 61 source PNG headers and wiring. Smoke samples live print resolution per suit.
- The 61 print sources represent about 366 MiB as uncompressed base-level RGBA32. A single 3840 × 2730 image represents about 40 MiB. These estimates exclude mipmaps, GPU copies and decoder transients. They are not measured working-set figures.
- Each active zoom owns one request and texture. Rebinding or disabling aborts the request and destroys the owned texture. At cache changes and page boundaries, Arena samples visible images and retains up to 12 recently visible smaller standby images. Large inactive decoded art has no warm allowance. Models, live artwork and procedural UI have separate owners. Imported assets are released by reference, with an asynchronous unused-assets sweep after large page exits.
- PrefabViews releases template references on teardown. The runtime Canvas and its listeners are destroyed together. The dynamic TMP font owns its atlas and material. Arena destroys the separate numeric material and generated resources.
- Roslyn with Unity reference and package contracts passed with warnings treated as errors. Standalone simulation passed 9,600 matches, 384 profile matches, 128 interactive matches, 320 isolated effects and 1,854 replay frames. Additional standalone probes exercised pools of 62, 200 and 512 with 16 deck round trips and matches per pool. Verify the real Unity JSON loader separately.

## Windows acceptance

Close the Editor. Run `.\\PlayCheck.ps1 -VisualReview` in PowerShell and follow [VisualParity](VisualParity.md). Use a disposable save for reward and installation tests. Mark each resolution after a real player session.

| Scenario | 1080p | 4K |
|---|---|---|
| Windowed, borderless, supported exclusive modes, 12-second timeout, Esc rollback, KEEP after restart, cap with VSync off | [ ] | [ ] |
| Clone, rename, reset, invalid and valid JSON paste, Ctrl+F, rail and grid scroll, load example expansion offline | [ ] | [ ] |
| Open all 61 illustrations twice. Compare Profiler texture and native memory snapshots at menu after each pass. Inspect GC allocation during rapid FX and scrolling. | [ ] | [ ] |
| Hover block prediction, inspect log entry, Back twice, Core cancel, Flash, step replay and seek both marker types | [ ] | [ ] |
| Story AUTO, LOG, SKIP, five expression slots, TAG transition, result stats, replay and immediate rematch | [ ] | [ ] |
| Nine cues, custom voices, Jukebox pause and rapid track changes, two-Life climax, pack tear and refund without duplicate grants | [ ] | [ ] |
| Claim twice, restart, repeat UTC challenge, check subsequent normal duel and missing optional media | [ ] | [ ] |

## Asset wishlist

Prioritize licensed original rival voice recordings, gapless OST loops, matching transparent expression sheets, and verified print data for illustration-only cards. Retain built-in fallbacks in every installation.
