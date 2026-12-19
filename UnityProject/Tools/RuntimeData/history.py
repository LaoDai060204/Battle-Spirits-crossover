"""Print the latest match log or pass a specific JSON path."""
from pathlib import Path
import json,sys
p=Path(sys.argv[1]) if len(sys.argv)>1 else max((Path(__file__).resolve().parents[2]/'replay').glob('*.json'),default=None)
if not p:raise SystemExit('No completed matches')
log=json.loads(p.read_text(encoding='utf-8-sig'))
print(log['mode'],log['result'],log['turn'],'turns')
print(*log['events'],sep='\n')
