"""Cook only game balance attributes and stylised, short effects. Run after ReadKits67."""
from pathlib import Path
import numpy as np, json, hashlib, sys, struct, math
from scipy import signal
from scipy.io import wavfile
root=Path(__file__).resolve().parents[1]
src=Path(sys.argv[1]) if len(sys.argv)>1 else Path('C:/ACG Blender/Blender预览/茜特拉莉-夏日 枪械适配/音效与参数')
game=root/'Assets'/'Resources'/'Tide'
def read(filename):return json.loads((src/filename).read_text(encoding="utf-8-sig"))
def limit(a,b,value):return round(float(np.clip(value,a,b)),4)
from ast import literal_eval
names=literal_eval((root/'Art'/'ReadKits67.py').read_text(encoding='utf-8-sig').split('names=',1)[1].splitlines()[0])
bank={d['model']:d for d in read("枪械参数.json")['weapons'].values()}
sampleList=list(read('音效索引.json')['samples'].values())+list(read('加特林_音效索引.json')['samples'].values())
pool=[s for s in sampleList if not s['silent'] and s['frames']>2800]
order=[0,5,1,6,7,2,3,4,8,9,10,11]
family={8:2,9:1,10:4,11:3}
slots=[]
for k,raw in enumerate(order):
    use=family.get(raw,raw)
    d=bank[names[use]]
    stats=d['stats']
    rate=float(stats['rate_of_fire'])
    hit=float(stats['damage'])
    frames=float(d['first_person_reload_clips']['reloadempty']['frames'])
    clip=round(float(stats['magazine']))
    # Translate authored game data to a 100-point game. Optional variants share an archetype.
    power=limit(15,94,hit*.94 if hit>=1 else hit*94)
    if k==6:power=limit(47,74,power*2.7)
    delay=limit(.073,1.08,60/rate)
    refresh=limit(1.05,3.8,frames/60)
    if k in [8,9,10,11]:
        f,g,v,h={8:(1.11,1.09,-7,.88),9:(.93,.89,2,.97),10:(.86,.8,4,1.05),11:(1.15,1.38,-1,1.13)}[k]
        power=limit(15,92,power*f);delay=limit(.065,1.1,delay*g)
        clip=max(4,clip+v);refresh=limit(1.01,3.8,refresh*h)
    assert 1<=clip<=220 and math.isfinite(delay+power+refresh)
    slots.append(dict(power=power,delay=delay,refresh=refresh,clip=clip,variant=raw!=use,voice=order.index(use)))
(game/'Speeds.json').write_text(json.dumps({'slots':slots},separators=(',',':')),encoding='utf8')
outRate=22050
def voice(label):
    files=[m for m in pool if m['file'].split('/')[1]==label and '/射击音层/' in m['file']]
    assert files,'No matching sound layer'
    def pick(pattern,optional=True):
        candidates=[m for m in files if pattern in m['file'].lower()]
        if not candidates and optional:return None
        return sorted(candidates or files,key=lambda m:m['file'])[0]
    def layer(desc):
        raw=src/desc['file']
        assert hashlib.sha256(raw.read_bytes()).hexdigest().lower()==desc['sha256'].lower()
        rate,data=wavfile.read(raw)
        x=data.astype('float64')
        if x.ndim==2:x=x.mean(axis=1)
        x=x[:rate];x-=x.mean()
        x=signal.resample_poly(x,outRate,rate)
        x/=max(1e-8,np.abs(x).max())
        onset=max(0,np.argmax(np.abs(x)>.06)-72)
        return x[onset:]
    tone=layer(pick('add-close',False))
    echo=pick('hifi-forward') or pick('hifi') or pick('corebass-close')
    n=round(outRate*.591);v=np.zeros(n)
    v[:min(len(tone),n)]=tone[:n]
    if echo:
        z=layer(echo);l=min(len(z),n-49);v[49:49+l]+=z[:l]*.49
    v=signal.sosfilt(signal.butter(2,(85,8350),fs=outRate,btype='bandpass',output='sos'),v)
    v=v/(1e-6+np.max(np.abs(v)))
    t=np.arange(n)/outRate
    # Short, warm miniature attack plus a short room reflection from the mixed sample.
    v=v*np.exp(-3.31*t)+.18*np.sin((1030-6800*t)*t)*np.exp(-45*t)
    v[880:]+=.206*v[:-880]
    v=np.tanh(v*2.18)*np.minimum(1,t*710)*np.minimum(1,(t[-1]-t)*18)
    peak=np.max(np.abs(v));assert peak>.1
    return (v/peak*29535).astype('<i2').tobytes()
with (game/'Voices.bytes').open('wb') as stream:
    for label in [names[k] for k in order[:8]]+[names[12]]:
        a=voice(label)
        stream.write(struct.pack('<i',len(a)//2))
        stream.write(a)
print('S67_TUNED',len(slots),'slots',len(bank),'authored game presets',9,'mixed voices')
