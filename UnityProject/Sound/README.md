# Offline sound packs

Copy files under the game's external Sound directory and restart. Keep externalSound=1 in Data/config.conf. No network, mixer plug-in or asset bundle is required. Use recordings and music you have permission to distribute.

| Folder | Basenames | Duration and size per file |
|---|---|---|
| BGM | menu, battle_normal, battle_climax, victory, story, league_boss, defeat, shop | 1–600 seconds, up to 96 MiB |
| SFX | Hover, Click, Draw, Place, Core, Flash, Clash, SpiritBreak, LifeBreak | 0.04–5 seconds, up to 6 MiB |
| CustomVoice or Voice, then the character name | start, summon, attack, guard, win, loss | 0.04–30 seconds, up to 6 MiB |

Use PCM WAV or Vorbis OGG. WAV takes precedence over OGG in a folder. Prefer mono effects for positional panning and gapless stereo loops for music. For example, use BGM/battle_climax.ogg, SFX/Place.wav and CustomVoice/Toya/win.wav. Keep voices under Hime, Rei, Shion, Akuto, Toya or Miyabi. Keep existing caption keys in Voice/Name/lines.json. CustomVoice is tried first. The old SFX/Club OGG bank remains available behind the new SFX overrides.

The score uses two looping sources and a 450 ms crossfade. At two Life or less, climax takes priority over league boss music. Missing or rejected tracks use ClubScore compositions. The shop shares the menu composition and defeat shares the story composition unless overridden. Invalid codecs may still produce a platform decoder diagnostic. The automated smoke flow deliberately bypasses external music and cues.

## Listening check

1. Use JUKEBOX in the main footer or SOUND TEST in Customization. Raise the footer level with the right arrow if muted. Audition each track, pause, resume, switch quickly, then close with Back. Verify automatic music returns. Check all four sliders, nine cue buttons and all six characters.
2. Rename one external loop while the game is closed. Relaunch and verify the synthesized fallback. Repeat with an empty WAV and a valid OGG of the same name. Check a path containing spaces.
3. Test stereo on headphones. Compare left and right placements, a blocked attack and a Life break. In the shop, try individual flips, reveal all and instant dismissal. All rewards are credited before the animation.
