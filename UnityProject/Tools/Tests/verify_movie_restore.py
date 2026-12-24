"""Offline regression tests for the optional Windows movie upgrade."""
import hashlib
from pathlib import Path
import sys
import tempfile
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'Media'))
import restore_movies as movies


def digest(data):
    return hashlib.sha256(data).hexdigest()


def run():
    with tempfile.TemporaryDirectory(prefix='Unity Project ') as temp, \
            patch.object(movies, 'folder', Path(temp)), \
            patch.object(movies, 'fetch', return_value=b'new') as fetch:
        clip = Path(temp) / '26RSD09-001.mp4'

        def install():
            return movies.install(clip.name, digest(b'new'), digest(b'legacy'))

        for before in (None, b'', b'legacy'):
            if before is not None:
                clip.write_bytes(before)
            assert install() == 'updated' and clip.read_bytes() == b'new'
            assert install() == 'verified'
        clip.write_bytes(b'custom')
        assert install() == 'custom' and clip.read_bytes() == b'custom'
        assert fetch.call_count == 3
        clip.write_bytes(b'legacy')
        fetch.return_value = b'corrupt'
        try:
            install()
        except ValueError as error:
            assert 'Checksum mismatch' in str(error)
        else:
            raise AssertionError('Accepted a bad download')
        assert clip.read_bytes() == b'legacy' and not list(Path(temp).glob('*.part'))
    print('Movie installation and recovery checks passed')


if __name__ == '__main__':
    run()
