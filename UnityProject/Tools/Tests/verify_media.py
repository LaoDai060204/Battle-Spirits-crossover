"""Decode all character lines. Check archived movies only on explicit request."""
from pathlib import Path
import subprocess,json,hashlib,argparse
root=Path(__file__).resolve().parents[2]
hashes=set()
def check_windows_movie(p, data):
    probe = json.loads(subprocess.check_output([
        'ffprobe', '-v', 'error', '-show_streams', '-show_packets',
        '-show_entries', 'packet=pts,dts,duration:stream=codec_name,profile,has_b_frames,width,height,pix_fmt,avg_frame_rate,time_base,color_primaries,color_transfer,color_space,color_range',
        '-of', 'json', str(p)]))
    # Probe the elementary stream too. Container tags can hide an untagged SPS.
    elementary = subprocess.check_output([
        'ffmpeg','-v','error','-i',str(p),'-c:v','copy','-frames:v','1','-f','h264','-'])
    vui = json.loads(subprocess.check_output([
        'ffprobe','-v','error','-f','h264','-show_entries',
        'stream=color_primaries,color_transfer,color_space,color_range','-of','json','-'],
        input=elementary))['streams'][0]
    stream, = probe['streams']
    expected = dict(codec_name='h264', width=480, height=480, has_b_frames=0,
                    pix_fmt='yuv420p', avg_frame_rate='24/1', color_range='tv',
                    color_primaries='bt709', color_transfer='bt709', color_space='bt709')
    assert stream['profile'] in ('Baseline', 'Constrained Baseline'), p
    for key, value in expected.items():
        assert stream.get(key) == value, (p,key,stream.get(key))
        if key.startswith('color_'):
            assert vui.get(key) == value, (p,'H264',key,vui.get(key))
    # BT.709 primaries, transfer, matrix and limited range in the MP4 container.
    assert bytes.fromhex('636f6c726e636c7800010001000100') in data, p
    assert data.index(b'moov') < data.index(b'mdat'), p
    num, den = map(int, stream['time_base'].split('/'))
    assert len(probe['packets']) == 40, p
    for i, packet in enumerate(probe['packets']):
        assert packet['pts'] == packet['dts'], (p,i)
        assert packet['pts']*num*24 == i*den and packet['duration']*num*24 == den, (p,i)


def check(p,video):
    data=p.read_bytes()
    assert hashlib.sha256(data).digest() not in hashes,p
    hashes.add(hashlib.sha256(data).digest())
    if video: check_windows_movie(p,data)
    args=['-vf','scale=16:16','-pix_fmt','gray','-f','rawvideo'] if video else ['-ac','1','-ar','8000','-f','s16le']
    raw=subprocess.check_output(['ffmpeg','-v','error','-xerror','-threads','1','-i',str(p),*args,'-'])
    if video:
        assert len(raw)==256*40 and len(set(raw[i:i+256] for i in range(0,len(raw),256)))>=30,p
    else:assert len(raw)>4000 and len(set(raw))>64,p
movies=root/'Video/Art'
parser=argparse.ArgumentParser(description=__doc__)
parser.add_argument('--require-movies',action='store_true')
parser.add_argument('--movie-dir',type=Path,help='Check an extracted optional pack against the project manifest')
args=parser.parse_args()
if args.movie_dir is not None:
    movies=args.movie_dir
if args.require_movies or args.movie_dir is not None:
    manifest=json.loads((root/'Video/Art/manifest.json').read_text())
    cards=json.loads((root/'Data/pack/Catalog.json').read_text())['cards']
    assert set(manifest)=={c['code']+'.mp4' for c in cards if c['model']}
    for name,digest in manifest.items():
        assert hashlib.sha256((movies/name).read_bytes()).hexdigest()==digest,name
        check(movies/name,True)
else:
    print('Checking voices only. Use --require-movies for the archived pack.')
for name in ['Akuto','Hime','Miyabi','Rei','Shion','Toya']:
    folder=root/'Sound/Voice'/name
    captions=json.loads((folder/'lines.json').read_text())
    for cue in ('start','summon','attack','guard','win','loss'):
        assert captions[cue]
        check(folder/(cue+'.ogg'),False)
print('Decoded',len(hashes),'unique media assets')
