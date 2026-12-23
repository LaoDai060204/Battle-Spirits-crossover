# Round 15 · Windows release candidate

Base `f51eae2` · tested source `99b2ae097be1f9448bcfbf126a26c213304c3a7d` · Windows sign-off pending. The following documentation commit records these measurements. Use [QA](QA.md) for release checks and [VisualParity](VisualParity.md) for the 26 reference layouts.

| Area | Changes and handoff |
|---|---|
| Shell | Interruptible 180–210 ms page fades, outgoing raycasts disabled, independent modal shading and drag-first Esc handling. |
| Cards | Satin bevel, metallic glint and cursor-driven border foil. Procedural KEY geometry, damped print pan and owned 4K request cleanup. |
| Combat | Brief field pulse, BP and rarity impact scaling, pooled bursts, pressure lighting and recoil cancellation. |
| Controls | Drag cancellation, fan springs, wheel steps, action prompts and single-scheduled bot handoffs. |
| Story and shop | Space advances dialogue, distinct result beats, grants saved before reveal and animated refund feedback. |
| Audio and rules | Two-channel equal-power blend, bounded cue playback, timing estimates from available actions and reduced replay allocations. |
| QA | Screen, mute, KEY, result and fan checks. Verify physical input, playback, long sessions and GPU timing on Windows. |

## Changed files by owner

Scripts are under Assets/Scripts/BattleSpiritsCrossover, defaulting to UI. All 45 C# files were compiled in the reference check. No prefab YAML or media was replaced.

1. Arena.cs, Pages.cs, GlassUI.cs, StudioChrome.cs, PageMotion.cs, MetalButton.cs, Pulse.cs. Esc calls HandDrag.CancelActive before Back. Smoke motion is opt-in.
2. CardLayers.cs, CardView.cs, CleanArtwork.cs, PrintReader.cs, RestoredZoom.cs, Prism.cs. One Prism.Configure caller supplies the finish parameters.
3. LivePlaymat.cs, PlaymatDust.cs, AttackPath.cs and Effect/{BattleCinema, CardSignatureDirector, CardSignatureLayer, DuelEffectLayer, EffectDirector}.cs. Impact uses the captured attack power and rarity.
4. BattleView.cs, BattleControls.cs, WideField.cs, CorePayment.cs, HandDrag.cs, DeckDesk.cs, CardRail.cs. PaceNext calls ClubBot.DecisionDelay once per scheduled bot handoff.
5. ClubSeason.cs, ClubStudio.cs, Training.cs, GateSequence.cs, PortraitBlend.cs. Internal REMATCH binding survives the RETRY label.
6. Music.cs, Audio/ClubAudio.cs, AI/ClubBot.cs and Battle/{Duel, CardEffects, ReplayFrame, Triggers, WindBot}.cs. The smoke mute flag bypasses user preferences only in the test. Bot cadence estimates available plays, with a separate second-leg beat.
7. WindowsSmoke.cs, PrefabViews.cs, TrialRoom.cs, Editor/DuelChecks.cs and Docs/{QA.md, QA_VALIDATION.json, SteamParityRoadmap.md, VisualParity.md}. Confirm BSC_SMOKE_CROSSFADE_PASS on hardware.

## What automation covers

Smoke tests malformed import without touching the clipboard, scripted fan events, skip during ducking, mix recovery and synthetic DISPLAY close/expiry. Phase 55 logs `BSC_SMOKE_TEXTURES` after 5 and 55 same-card cycles. It compares surviving textures observed on panel RawImages. Global counts are diagnostic. Check actual 4K decoding, GPU memory, playback, physical input and window changes separately.

See [QA_VALIDATION.json](QA_VALIDATION.json) for offline evidence and [CardRules.md](CardRules.md) for rules limitations. Historical laptop results predate this candidate.


## Offline priority audit

Roslyn C# 9 reference compilation with warnings as errors and 9,600 standalone matches passed. The additional LivePriority run completed 576 matches, with at most 85 actions. The six profiles played both seats against the default bot on 16 starter deck pairings. Wins per 96 were Aggro 47, Guard 33, Control 43, Ramp 46, Tempo 49 and Tactical 50. Guard merits further balance testing. No priority or payment assertion failed.

To repeat, compile `Tools/Tests/LivePriority.cs` as a .NET 8 console entry point with the runtime sources listed in `Tests/Simulation.csproj` (Battle, ClubBot, DeckFile and ClubScore). Pass the UnityProject directory as the only argument.


## Historical notes through Round 12


Round 11 (`c535cb9`) covers layered finishes on 61 prints, 42 Spirit rigs, seven playmat recipes, utility layouts and 14 smoke capture pairs. Round 12 hardens their runtime paths. See the [Windows sign-off summary](QA.md) and [offline evidence](QA_VALIDATION.json).

## RC1 changes by owner

Paths below start in `Assets/Scripts/BattleSpiritsCrossover/UI` unless qualified. Script names include an implicit `.cs`. Roslyn checks all script groups. Runtime and visual checks remain pending.

| Owner | Changed files | Change and verification |
|---|---|---|
| 1 · Cards | CardLayers, CardView, PrintFocus, PrintReader, Prism, RestoredZoom | Procedural KEY badge, print spacing, sheen gating and cancellation cleanup. Layer and glyph checks cover content. Inspect 4K lifetimes on Windows. |
| 2 · Combat | AttackPath, BattleControls, BattleView, ChooseEffect, CorePayment, HandDrag, WideField | Cache decision state, suppress redundant path rebuilds and clear interrupted drag and hover state. Exercise fan and payment smoke plus physical input. |
| 3 · Effects | LivePlaymat, PlaymatDust, SpiritStand, Effect/BattleCinema, Effect/CardSignatureLayer, Effect/DuelEffectLayer, Effect/SpiritFigure | Clear combat projections on cancellation, reset pools, cache shader property and stagger miniature updates. Verify the inline print pulse, shadows and GPU cost. |
| 4 · Screens | ClubSeason, ClubStudio, DeckDesk, DeckQuantity, Training | Reject stale actions and malformed imports, release tally input. Test rapid navigation, grants and early exits. |
| 5 · Shell | Arena, Music, Pages, Pulse, StudioChrome, StudioSettings | Recover music and preview settings on interruptions, skip idle pulse work. Confirm output and real display rollback in player. |
| 6 · Rules and data | AI/ClubBot, Battle/Duel, Battle/ReplayFrame, Battle/WindBot, PrefabViews, TrialRoom | Validate catalog and replay state, reuse legal targets, bound reward data and reset prefab text. Run simulation and stress, then try damaged saves in Unity. |
| 7 · QA | WindowsSmoke, Tools/Tests/verify_card_glyphs.py, Docs/SteamParityRoadmap.md, Docs/VisualParity.md, Docs/QA.md, Docs/QA_VALIDATION.json | Exercise repeated panel closure, fan cancellation, duck recovery, bad import and rollback. Validate badge wiring and capture labels. Windows smoke remains open. |

## Integrated scope

Target Unity 6000.0.24f1. The following contracts are implemented. Windows sign-off is still open.

| Area | Runtime integration | Evidence or follow-up |
|---|---|---|
| Deck and catalog | Arena calls `LoadExpansions()` after base validation and before localization. `ResolvePrintAsset` handles illustration-only 26RBS03-022. `BindDeckLibrary`, `EncodeExchange` and `DecodeExchange` connect management, health advice and clipboard recipes. | [Manifest guide](CardExpansionGuide.md). Preserve indices. Existing skill vocabulary and four playable sides apply. Delete restores the starter slot. |
| Battle presentation | `StampAt` dispatches six motifs to 12 reusable slots. Guard and Soul contribute white and gold. `ResetImpulse` and `SkipCinematics` retire the field push and bursts. | Test all six in the gallery. Check BP-scaled clashes, nonblocking summons and immediate rematches. |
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
- Historical pre-RC evidence only. Roslyn with Unity reference and package contracts passed with warnings treated as errors. Standalone simulation passed 9,600 matches, 384 profile matches, 128 interactive matches, 320 isolated effects and 1,854 replay frames. Additional standalone probes exercised pools of 62, 200 and 512 with 16 deck round trips and matches per pool. Verify the real Unity JSON loader separately.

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
