# Club sound bank

Open **Customization → Sound Test**. Play each of the nine clips separately. CORE cycles five pitches. Test master mute and SFX mute, then restore the levels. Music and Voice have their own faders. The clips below are original mixes of procedural sounds and the CC0 samples credited below. They are not nine new field recordings.

| Group | File in Assets/Resources/BSC/Sfx/Club | Event |
|---|---|---|
| 1 | Hover.ogg and Click.ogg | Pointer entry and button activation |
| 2 | Draw.ogg | Draw counter increases |
| 3 | Place.ogg | Play a card |
| 4 | Core.ogg | Change field cores, 80 ms spacing for multi-core changes |
| 5 | Flash.ogg | Resolve magic cut-in |
| 6 | Clash.ogg | Hit or guard, lower pitch on guard |
| 7 | SpiritBreak.ogg | Field card enters trash |
| 8 | LifeBreak.ogg | Life decreases |

Eight pooled sources reserve independent channels for Hover, Click and LifeBreak. The other five rotate. Repeated events within 35 ms are grouped, 75 ms for hover. The signature stingers, music and 36 voice cues remain separate. For desktop overrides with externalSound enabled, put short OGG files with matching names in Sound/SFX/Club. The bundled files load first. Smoke mode checks the bundled assets only.

Run `python Tools/Media/club_sfx.py` to decode and check all nine files, levels, tails and spectral separation. Add `--build` to regenerate the mixes. Requires NumPy, SciPy, FFmpeg with libvorbis and ffprobe. Unity validation checks imports. The smoke test opens Sound Test and triggers CORE. Listening and judging synchronization still require a device.

## Source recordings and legacy fallbacks

Six samples from Kenney Vleugels, Casino Audio, [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/). [Source files](https://github.com/pigdevstudio/assets/tree/65228c9234b16ae842597b239a6f284ad7ce6a4a/sandbox/audio/cassino_sfx) · [Pack license](https://github.com/BrunoFirme/kriegsspiel-table/blob/27a30fb915bc9495e1a1f7214606854f11e0ef6f/src/App/sounds/Kenney%20Casino%20Audio%20-%20License.txt).

| Event | Resources/BSC/Sfx |
| --- | --- |
| Click | chipLay1.ogg |
| Draw | cardSlide1.ogg |
| Place at cut-in | cardPlace1.ogg |
| Summon | cardFan1.ogg |
| Hit or guard | chipsCollide1.ogg |
| Life loss | chipsHandle2.ogg |
