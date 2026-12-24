"""Export a fresh English card text template without replacing existing translations."""
from pathlib import Path
import json
root=Path(__file__).resolve().parents[2]
cards=json.loads((root/'Data/pack/Catalog.json').read_text(encoding='utf8'))['cards']
out=Path(__file__).with_name('template.json')
with out.open('x',encoding='utf8') as f:
    json.dump(dict(cards=[{k:c.get(k,'') for k in ('code','effect','clubText')} for c in cards]),f,indent=2)
print(out)
