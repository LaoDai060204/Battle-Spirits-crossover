# Dialogue and expression pack

The three scripts below are original English lines from `ClubSeason.cs`. They are captions. The opening voice uses the existing character's `start` cue and its own subtitle. Record new takes separately for the text below if desired. Matching voice takes are optional.

## Portrait slots

Add any of `Neutral.png`, `Confident.png`, `Pressed.png`, `Victory.png`, `Defeat.png` under `Assets/Resources/BSC/Actors/Expressions/<actor>/`. Actor folders are `Hime`, `Rei`, `Shion`, `Akuto`, `Toya`, `Miyabi` or the corresponding roster filename. Export expression sheets as one transparent Texture2D per pose, with the original portrait registration, padding and proportions. Keep the face centered within the HUD crop (28.5–71.5% across and 67–96% from the bottom). Slots resolve once per session, then fall back to Neutral and finally the current actor texture. Rebuild after changing Resources.

## Story

Click the scene or NEXT once to finish a line, then again to advance. AUTO waits 1.9 seconds after a line. LOG pauses playback and only shows revealed text. SKIP enters the encounter. The player uses the selected avatar, with Toya standing in when that avatar is the rival.

### 1. Shop Battle

- **Hime** I saved the window seat for you. See that little nick in the table?
- **Player** It looks like somebody dropped a Core.
- **Hime** That was me. My first match. I spent everything on one big Spirit.
- **Player** And your opponent had enough left over to block?
- **Hime** Enough to attack twice. This time, watch what I keep in reserve.

### 2. Club Qualifier

- **Rei** I promised Hime I would bring back the last qualifier ticket.
- **Player** Then why leave that Spirit standing? You could take a Life now.
- **Rei** Look at my reserve. What happens if you attack on your turn?
- **Player** A Flash. Or you want me to think you have one.
- **Rei** Good. Now decide how much you are willing to risk for that ticket.

### 3. Cross Grand Prix

- **Shion** The shop sent up our old table for the final. The nick is still there.
- **Player** The lights are brighter. And there are a few more people watching.
- **Shion** When the gate opens I only hear the sound of the first card.
- **Player** Then listen closely. This is the deck that got me here.
- **Shion** One last game at the window seat. Let us give them a finish to remember.

## Rival introductions

| Stage | Speaker | Line |
|---|---|---|
| Local League R1 | Hime | Save your best block. My second Spirit is the dangerous one. |
| Local League R2 | Rei | See this open lane? I left it for you. |
| Local League R3 | Shion | Pick a Spirit to protect. I know which one I want gone. |
| Local League R4 | Akuto | One more Core. Then you will see why I waited. |
| Local League R5 | Toya | Your move. The second you hesitate, I am through. |
| Local League R6 | Miyabi | I watched your last match. Show me a different ending. |
| Tag Final 1 | Toya | Beat my deck first. Miyabi has the second table ready. |
| Tag Final 2 | Miyabi | Toya gave you a workout. Now let us see what your other deck can do. |

## Windows verification

- At 1080p and 4K, read every line. Test AUTO, LOG, SKIP and Escape. Leave the modal with AUTO on and confirm it cannot launch a later encounter.
- Check a missing expression, a complete set, low Life, a Key play, victory and defeat. Verify no repeated resource lookups on an idle HUD.
- Skip the versus card during entry and exit. Let it finish at normal pace and check for exactly one opening voice. Repeat both legs of Tag Final and try Fast pace.
- Compare the result numbers to the final replay. Rematch a completed league round and confirm it enters practice without advancing standings. Edit from the partner result and verify that the lead deck opens.
