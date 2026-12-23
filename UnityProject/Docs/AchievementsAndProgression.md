# Club progression and tactics

Main menu → Daily / Medals. The daily seed is UTC YYYYMMDD. All four variants use Standard rules after setup. The day selects an extra starting Core each, four rival Life, one extra draw each, or a starter mirror. Replaying uses today's seed and the selected list except for the mirror. Save mode is daily-YYYYMMDD. No network or machine identifier is used.

Each medal pays 300 G and 20 BC once. Claim All writes both balances and the receipt mask in one PlayerPrefs save. Bits in club1.medals.unlocked and club1.medals.claimed are permanent. Smoke runs use separate in-memory values.

| Bit | Requirement |
|---|---|
|0|Win a match|
|1|Win Story chapter one|
|2|Win Story chapter three|
|3|Win both Tag legs|
|4|All twelve puzzles|
|5|All four lessons|
|6|Win at five Life|
|7|Win at one Life|
|8|Earn an X-Rare foil|
|9|Own all 61 base prints|
|10|Save a legal deck|
|11|Win by turn five|
|12|Win a League round|
|13|Win with two Flash spells|
|14|Win a daily|

AnalyzeFinish runs before SaveMatch. TacticalTip selects an expensive-hand warning or the first largest opposing Life drop across replay snapshots. Without recording it uses net Life and committed Flash counts. Optional choices roll back the counter with the rest of the action.

## Standalone profile audit

Each profile took the rival seat for 320 seeds 48000 through 48319 against the unprofiled ClubBot. Game i uses starter i % 4 against (i / 4) % 4 with integer division. Same pairings for every row. Cost samples the last field card when the rival field grew after its action. It is a curve proxy, including effect summons. Results are descriptive, not a difficulty ranking.

| Profile | Wins | Total turns | Attack entries | Flash plays | Mean cost |
|---|---:|---:|---:|---:|---:|
|Aggro|150|1850|1400|73|3.344|
|Mid Guard|113|1885|1289|65|3.493|
|Removal|122|1882|1316|96|3.541|
|Soul Ramp|145|1835|1367|68|3.719|
|Tempo|146|1844|1378|61|3.650|
|Tactical|137|1867|1340|50|3.592|

Verify on Windows by claiming twice across a restart, comparing two same-day openings with identical decks, and checking that a subsequent normal match has no setup modifier. Verify a cancelled targeting prompt leaves Flash count unchanged.
