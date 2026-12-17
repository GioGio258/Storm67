"""Cook the existing 12-slot game balance table; no audio files are imported."""
from pathlib import Path
import json, sys, math
root=Path(__file__).resolve().parents[1]
src=Path(sys.argv[1]) if len(sys.argv)>1 else Path('C:/ACG Blender/Blender预览/茜特拉莉-夏日 枪械适配/音效与参数')
game=root/'Assets'/'Resources'/'Tide'
def read(filename):return json.loads((src/filename).read_text(encoding="utf-8-sig"))
def limit(a,b,value):return round(max(a,min(b,float(value))),4)
from ast import literal_eval
names=literal_eval((root/'Art'/'ReadKits67.py').read_text(encoding='utf-8-sig').split('names=',1)[1].splitlines()[0])
bank={d['model']:d for d in read("枪械参数.json")['weapons'].values()}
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
print("S67_TUNED", len(slots), "slots", len(bank), "authored game presets")
