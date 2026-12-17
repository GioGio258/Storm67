"""Bake only the sounds used by Storm67's firearms and vehicles from supplied WAV indexes."""
from pathlib import Path
from hashlib import sha256
from functools import lru_cache
import argparse, csv, io, json, math, struct, wave
import numpy as np
from scipy.signal import resample_poly

RATE = 24000
# Loadout order. For guns without a dedicated recording, use the closest action
# and the matching weapon class. The names here never change the game loadout.
GUNS = [
    ('g36','ar','g36'), ('m250','lmg','m250'), ('m4a1','ar','m4a1'),
    ('mrad','sniper','mrad'), ('raginghunter','hmg','raginghunter'),
    ('p90','smg','p90'), ('185ksk','shotgun','185ksk'), ('svch','sniper','svch'),
    ('mpx','smg','p90'), ('m4a2','ar','m4a1'), ('g36','ar','g36'),
    ('mossberg','shotgun','185ksk')
]
MOUNTS = [
    ('tankShot','hifi_autocannon-120mm','corebass_cannon-120mm-close','corebass_cannon-120mm-distant'),
    ('heavy','hifi_autocannon-30mm','corebass_autocannon-30mm-close','corebass_autocannon-30mm-distant'),
    ('boatGun','hifi_autocannon-40mm','corebass_autocannon-40mm-close','corebass_autocannon-40mm-far'),
    ('rotaryFire','hifi_autocannon-heli-30mm','corebass_autocannon-30mm-close','corebass_autocannon-30mm-distant'),
    ('wingFire','m61-vulcan_noise-close','minigun_hifi_startloopstop','m61-vulcan_noise-distant'),
    ('beltFire','coaxial-mg_add-close','shared_corebass_hmg-close','coaxial-mg_add-distant'),
    ('podLaunch','littlebird-rocketpods_close','corebass_rocketpod-close','corebass_rocketpod-distant'),
    ('towLaunch','bgm71ftow_hifi','bgm71ftow_corebass-close','bgm71ftow_corebass-distant'),
    ('rocketLaunch','hifi_missile-jet','heatseekingmissile_close','heatseekingmissile_distant'),
    ('mortarFire','hifi_mortar-120mm','corebass_cannon-120mm-close','corebass_cannon-120mm-far')
]
MOTORS = [
    ('tracks','abrams-idle','abrams-drive-exterior-accel','abrams-startup'),
    ('engine','jltv-idle','jltv-drive-exterior-accel','jltv-startup'),
    ('marine','cb90-idle','cb90-drive-accel','cb90-startup'),
    ('turbine','f16-idle','f16-exteriorexhaust','f16-startup-exterior'),
    ('rotor','ah64e-rotor-close','ah64e-engine-close','ah64e-start')
]

def index(guns, vehicles):
    rows = {}
    for name in ('音效索引.json','加特林_音效索引.json'):
        data = json.loads((guns / name).read_text(encoding='utf-8-sig'))
        for item in data['samples'].values():
            rows['G/'+item['file'][4:]] = (guns / item['file'], item['sha256'])
    with (vehicles / '索引' / '全部音频.csv').open(encoding='utf-8-sig', newline='') as src:
        for item in csv.DictReader(src):
            rel = item['相对路径']
            if not rel[4:].startswith('15 '):
                rows['V/'+rel[4:]] = (vehicles / rel, item['WAV_SHA256'])
    return sorted(rows.items())

@lru_cache(maxsize=64)
def sample(file, digest):
    raw = file.read_bytes()
    if sha256(raw).hexdigest() != digest.lower():
        raise ValueError('Source changed: '+file.name)
    with wave.open(io.BytesIO(raw)) as w:
        if w.getsampwidth() != 2:
            raise ValueError(file.name)
        rate = w.getframerate()
        x = np.frombuffer(w.readframes(w.getnframes()),'<i2').astype(np.float32)
        if w.getnchannels() > 1:
            x = x.reshape(-1,w.getnchannels()).mean(axis=1)
    if rate != RATE:
        g = math.gcd(rate, RATE)
        x = resample_poly(x, RATE//g, rate//g)
    return x

def bake(rows):
    cues, used = {}, set()
    def mix(key, variant, length, *tokens, loop=False):
        layers = []
        for i, token in enumerate(tokens):
            options = [(name,info) for name,info in rows if token in name]
            if loop:
                options = [(n,v) for n,v in options if '循环' in n or '_loop_' in n] or options
            for j in range(len(options)):
                name, info = options[(variant+i*7+j)%len(options)]
                pcm = sample(*info)
                if len(pcm) < 360 or np.abs(pcm).max() < 180:
                    continue
                # Keep the attack even when the original recording has a long lead-in.
                if not loop:
                    first = np.argmax(np.abs(pcm) > np.abs(pcm).max()*.024)
                    pcm = pcm[max(0,first-96):]
                pcm = pcm[:length]
                gain = (1,.68,.45)[i] * min(4,25000/np.abs(pcm).max())
                layers.append(pcm*gain)
                used.add(info[1])
                break
        if not layers:
            return False
        out = np.zeros(max(map(len,layers)), np.float32)
        for layer in layers:
            out[:len(layer)] += layer
        fade = min(len(out)//6,1920 if loop else 840)
        if loop:
            out[-fade:] += (out[:fade]-out[-fade:])*np.linspace(0,1,fade)
            out = out[fade:]
        else:
            out[-fade:] *= np.linspace(1,0,fade)
        out *= (0.56 if loop else 0.87)*32767/max(4915,np.abs(out).max())
        if key in cues or np.abs(out).max() < 10:
            raise ValueError(key)
        cues[key] = np.rint(out).astype('<i2').tobytes()
        return True

    for k,(bank,body,action) in enumerate(GUNS):
        bass = 'shared_corebass_'+body
        close = ('m4a2' if k == 2 else bank)+'_add-close'
        direct = bank+'_hifi-forward'
        if not any(direct in name for name,_ in rows):
            direct = bank+'_hifi'
        key = 'fire'+str(k)
        for index, suffix in enumerate(('', '.b')):
            mix(key+suffix,k+index,26000,direct,close,bass+'-close')
        if not mix(key+'.far',k,35000,bank+'_add-distant',bass+'-distant'):
            mix(key+'.far',k,35000,bass+'-close',direct)
        mix('mag'+str(k),k,21000,action+'_reload-empty-magout',action+'_reload-magout',action+'_reload-tactical-mag')
        mix('bolt'+str(k),k,20000,action+'_reload-empty-bolt',action+'_reload-close',action+'_reload-empty-magin')
    for key,body,close,far in MOUNTS:
        length = {'wingFire':2900, 'beltFire':6300}.get(key,38000)
        mix(key,0,length,body,close)
        mix(key+'.b',1,length,body,close)
        mix(key+'.far',2,length,far)
    for key,idle,drive,start in MOTORS:
        mix(key,0,RATE*6,idle,loop=True)
        mix(key+'Drive',0,RATE*5,drive,loop=True)
        mix(key+'Start',0,RATE*3,start)
    for key,source in [('dropRelease','bomb_jet-release-exterior'),
                       ('reloadTank','reload_cannon-120mm-reloadend'),
                       ('reloadAuto','reload_autocannon-reloadend'),
                       ('supply','world_supplystation_ammoresupply'),
                       ('hullHit','damage_incoming_heavyvehicle_medium-impact')]:
        mix(key,0,RATE*2,source)
    if len(cues) != 110:
        raise ValueError(f'Expected 110 playable cues, got {len(cues)}')
    print(f'{len(used)} selected WAVs -> {len(cues)} runtime cues')
    return cues

def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('guns',type=Path)
    parser.add_argument('vehicles',type=Path)
    parser.add_argument('--out',type=Path,default=Path(__file__).resolve().parents[1]/'Assets/Resources/Tide/Arsenal67.bytes')
    args = parser.parse_args()
    cues = bake(index(args.guns,args.vehicles))
    data = bytearray(struct.pack('<4sII',b'S67F', RATE, len(cues)))
    for key, pcm in cues.items():
        data += bytes([len(key)]) + key.encode('ascii') + struct.pack('<I',len(pcm)//2) + pcm
    args.out.write_bytes(data)
    print(len(data),sha256(data).hexdigest())

if __name__=='__main__':
    main()
