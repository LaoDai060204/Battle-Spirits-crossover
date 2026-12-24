"""Build or verify the club sound bank. Python 3, numpy, scipy, ffmpeg."""
import argparse
from pathlib import Path
import subprocess
import numpy as np
from scipy.signal import butter, sosfilt

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'Assets/Resources/BSC/Sfx/Club'
RATE = 48000
NAMES = 'Hover Click Draw Place Core Flash Clash SpiritBreak LifeBreak'.split()


def read(path):
    data = subprocess.check_output(['ffmpeg','-v','error','-xerror','-i',str(path),
                                    '-ar',str(RATE),'-ac','1','-f','f32le','-'])
    return np.frombuffer(data, '<f4')


def build():
    OUT.mkdir(parents=True, exist_ok=True)
    rng = np.random.default_rng(731)
    t = np.arange(2*RATE)/RATE

    def bell(freq, decay, sweep=0, attack=.001):
        phase = freq*t + sweep*.024*(1-np.exp(-t/.024))
        return np.sin(2*np.pi*phase)*np.exp(-t/decay)*(1-np.exp(-t/attack))

    def rush(lo, hi, decay, attack):
        filt = butter(3,[lo,hi],fs=RATE,btype='bandpass',output='sos')
        noise = sosfilt(filt,rng.normal(size=t.size))
        return noise/noise.std()*np.exp(-t/decay)*(1-np.exp(-t/attack))

    def delay(x, seconds):
        pos = int(RATE*seconds)
        return np.pad(x[:len(t)-pos],(pos,max(0,len(t)-pos-len(x))))

    def take(name):
        x = read(ROOT/'Sound/SFX'/(name+'.ogg'))
        x = x[np.flatnonzero(abs(x)>.012)[0]:]
        return delay(x/np.max(abs(x)),0)

    def write(name, duration, x):
        x = x[:int(RATE*duration)].copy()
        x -= x.mean()
        x[:60] *= np.linspace(0,1,60)
        x[-1440:] *= np.linspace(1,0,1440)**2
        x = np.tanh(x*.21/np.std(x))
        x *= .64/np.max(abs(x))
        subprocess.run(['ffmpeg','-v','error','-y','-f','f32le','-ar',str(RATE),
                        '-ac','1','-i','-','-fflags','+bitexact','-flags:a','+bitexact',
                        '-c:a','libvorbis','-q:a','6',str(OUT/(name+'.ogg'))],
                       input=x.astype('<f4').tobytes(),check=True)

    write('Hover',.115,bell(1175,.019,-350)+.24*bell(2350,.016))
    write('Click',.18,take('chipLay1')+.37*bell(740,.035,320)+delay(.23*bell(1109,.031),.021))
    write('Draw',.34,take('cardSlide1')+.35*rush(2400,9100,.067,.018)+delay(.27*take('cardFan1'),.036))
    write('Place',.31,take('cardPlace1')+.51*bell(135,.045,135)+.25*rush(350,2900,.03,.001))
    write('Core',.38,.43*take('chipsHandle2')+bell(988,.072,110)+.39*bell(2460,.055)+delay(.25*bell(1480,.079),.026))
    shimmer = sum(delay(bell(f,.125,54),i*.034) for i,f in enumerate([880,1319,1760,2637]))
    write('Flash',.65,.54*shimmer+rush(3200,12000,.115,.049)+.5*bell(590,.072,-400))
    write('Clash',.58,take('chipsCollide1')+bell(84,.087,298)+.52*rush(185,5500,.066,.001)+.28*bell(1640,.091,-86))
    debris = sum(delay(bell(rng.uniform(1350,6300),rng.uniform(.022,.091),100)
                       *rng.uniform(.08,.34),rng.uniform(.01,.375)) for _ in range(31))
    write('SpiritBreak',.82,debris+.54*rush(2600,12600,.085,.001)+bell(172,.069,231))
    write('LifeBreak',1.05,bell(65,.21,214)+.45*rush(85,1150,.17,.002)
          +delay(.8*bell(98,.159,52)+.32*bell(392,.19),.148)+.35*bell(523,.15))


def verify():
    assert {p.stem for p in OUT.glob('*.ogg')} == set(NAMES)
    signatures = []
    for name in NAMES:
        path = OUT/(name+'.ogg')
        info = subprocess.check_output(['ffprobe','-v','error','-show_entries',
            'stream=codec_name,sample_rate,channels','-of','csv=p=0',str(path)])
        assert info.strip()==b'vorbis,48000,1', info
        x = read(path)
        peak, rms = np.max(abs(x)),np.sqrt(np.mean(x*x))
        assert .08<len(x)/RATE<1.2 and .3<peak<.98 and .04<rms<.34, name
        assert max(abs(x[-128:]))<.02, name
        spec = np.abs(np.fft.rfft(x,2*RATE))
        spec = spec/np.linalg.norm(spec)
        assert all(spec @ other < .93 for other in signatures), name
        signatures.append(spec)
        print(f'{name:12} {len(x)/RATE:.3f}s  peak {peak:.3f}  RMS {rms:.3f}')


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('--build',action='store_true')
    if parser.parse_args().build:
        build()
    verify()
