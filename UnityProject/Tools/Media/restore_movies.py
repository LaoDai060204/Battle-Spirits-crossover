"""Install the optional pinned summon set into Video/Art without replacing custom files."""
import hashlib
import json
from pathlib import Path
import re
import tempfile
import subprocess
import urllib.request

root = Path(__file__).resolve().parents[2]
folder = root / 'Video/Art'
revision = '750e9b48654e370daa3b7722ab57afe4f9c4c948'


def fetch(name):
    path = 'UnityProject/Video/Art/' + name
    try:
        return subprocess.check_output(['git','show',revision+':'+path], cwd=root,
                                       stderr=subprocess.DEVNULL,timeout=30)
    except (OSError,subprocess.SubprocessError):
        url = 'https://raw.githubusercontent.com/LaoDai060204/Battle-Spirits-crossover/' + revision + '/' + path
        with urllib.request.urlopen(url,timeout=30) as response:
            return response.read(8*1024*1024)


def install(name, digest, legacy=None):
    if not re.fullmatch(r'[A-Za-z0-9-]+\.mp4', name):
        raise ValueError(name)
    path = folder / name
    if path.is_symlink():
        return 'custom'
    old = None
    if path.exists():
        if not path.is_file() or path.stat().st_size > 8*1024*1024:
            return 'custom'
        old = path.read_bytes()
        checksum = hashlib.sha256(old).hexdigest()
        if checksum == digest:
            return 'verified'
        if old and checksum != legacy:
            return 'custom'
    data = fetch(name)
    if hashlib.sha256(data).hexdigest() != digest:
        raise ValueError('Checksum mismatch for ' + name)
    # Same directory keeps replacement atomic on Windows. Leave the original
    # intact on download errors, failed writes or a locked VideoPlayer file.
    with tempfile.NamedTemporaryFile(dir=folder, delete=False, suffix='.part') as out:
        tmp = Path(out.name)
    try:
        tmp.write_bytes(data)
        if path.is_symlink() or (path.read_bytes() if path.exists() else None) != old:
            raise RuntimeError('File changed while downloading ' + name)
        tmp.replace(path)
    finally:
        tmp.unlink(missing_ok=True)
    return 'updated'


if __name__ == '__main__':
    movies = json.loads((folder/'manifest.json').read_text())
    previous = json.loads((folder/'legacy-manifest.json').read_text())
    cards = json.loads((root/'Data/pack/Catalog.json').read_text())['cards']
    if set(movies) != {c['code']+'.mp4' for c in cards if c['model']}:
        raise SystemExit('Video manifest does not match catalog')
    updated = custom = 0
    for filename, digest in movies.items():
        status = install(filename, digest, previous.get(filename))
        if status == 'updated':
            updated += 1
        elif status == 'custom':
            custom += 1
            print('Kept custom or unrecognized movie:', filename)
    print('Verified', len(movies)-custom, 'summon videos | Updated', updated, '| Preserved', custom)
