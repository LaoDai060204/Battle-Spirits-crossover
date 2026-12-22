"""Install the optional pinned summon set into Video/Art without replacing custom files."""
import hashlib
import json
from pathlib import Path
import re
import subprocess
import urllib.request

root = Path(__file__).resolve().parents[2]
folder = root / 'Video/Art'
revision = '8a2b8d8271838d307964569314be9c4ab67984bf'


def fetch(name):
    path = 'UnityProject/Video/Art/' + name
    try:
        return subprocess.check_output(['git','show',revision+':'+path], cwd=root,
                                       stderr=subprocess.DEVNULL,timeout=30)
    except (OSError,subprocess.SubprocessError):
        url = 'https://raw.githubusercontent.com/LaoDai060204/Battle-Spirits-crossover/' + revision + '/' + path
        with urllib.request.urlopen(url,timeout=30) as response:
            return response.read(8*1024*1024)


def install(name,digest):
    if not re.fullmatch(r'[A-Za-z0-9-]+\.mp4',name):
        raise ValueError(name)
    path = folder / name
    if path.exists() and path.stat().st_size:
        if hashlib.sha256(path.read_bytes()).hexdigest()!=digest:
            raise ValueError('Keeping custom or damaged file ' + name)
        return
    data = fetch(name)
    if hashlib.sha256(data).hexdigest()!=digest:
        raise ValueError('Checksum mismatch for ' + name)
    # Replace only an empty placeholder, after verifying the download.
    if path.is_file() and not path.is_symlink() and path.stat().st_size == 0:
        path.unlink()
    with path.open('xb') as stream:
        stream.write(data)


if __name__=='__main__':
    movies=json.loads((folder/'manifest.json').read_text())
    cards=json.loads((root/'Data/pack/Catalog.json').read_text())['cards']
    if set(movies)!={c['code']+'.mp4' for c in cards if c['model']}:
        raise SystemExit('Video manifest does not match catalog')
    for filename,digest in movies.items():
        install(filename,digest)
    print('Verified',len(movies),'summon videos')
