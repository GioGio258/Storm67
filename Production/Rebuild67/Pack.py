"""Recreate both sectors from Blender *reference measurements*, never an older V67.

Inputs are inert local measurements (terrain, RGB observations, coarse object bounds).
RGB is used to locate surface lanes, not used as a playable texture. Outputs are
entirely new meshes and painted surfaces, packaged as split, bounded V677 streams.
"""
from pathlib import Path
import argparse,ctypes,gzip,io,json,math,os,struct,subprocess,tempfile
from collections import Counter,defaultdict
from dataclasses import asdict
import numpy as np
from scipy.ndimage import gaussian_filter,median_filter,binary_closing,binary_opening,distance_transform_edt,label
from PIL import Image
from Geometry import Draw, Blueprint, rgb
from Landmarks import landmarks

HERE=Path(__file__).resolve().parent
ROOT=HERE.parents[1]
N=1089;R=N//2
Z,X=np.mgrid[-R:R+1,-R:R+1];WATER=-3.54
EMPTY=np.empty((0,8), dtype='uint8')

# Source streets were traced along the pavement and traffic-object alignment
# in the Blender survey. Width and lane paints are re-authored for legibility.
# Stock low-rope game docking coordinates. Only their small shoreline entry
# bands are constrained; this is not sourced from the old terrain or mesh.
NAVAL_DOCKS=[(-153.81573,262.38943,-11.66,405.84),(-141.4813,250.09949,-44.07,430.11),
             (-308.14674,-.30334,-465.28,-101.92),(-297.84674,-5.67296,-493.22,-72.36)]
WAKE_STREETS=[
 (13,[(-102,228),(-86,197),(-49,192),(13,191),(67,186),(115,181),(170,176),(209,160)]),
 (9,[(-112,218),(-103,193),(-89,166),(-60,151),(-17,144),(18,138),(85,138),(114,128),(142,105),(158,80),(189,47),(211,13),(226,-25),(231,-59),(225,-107),(213,-141),(192,-170),(147,-194),(105,-204),(55,-208),(2,-208),(-40,-198),(-73,-172),(-104,-147),(-127,-124),(-160,-104),(-195,-83),(-222,-53),(-249,-32),(-279,-5)]),
 (7,[(28,192),(47,147),(76,108),(122,95),(162,70)]),
 (8,[(118,180),(137,164),(151,132),(143,104)]),
 (7,[(208,-137),(162,-142),(134,-159),(124,-189)]),
 (7,[(-250,-31),(-245,-13),(-232,-2),(-211,-9),(-189,-32),(-159,-56),(-142,-111)]),
 (6,[(33,-206),(37,-181),(48,-161),(73,-151),(105,-164)]),
 (6,[(-48,191),(-68,203),(-96,207)]),
]
STRIP_STREETS=[
 (15,[(-305,-192),(-234,-139),(-178,-101),(-117,-55),(-70,-22),(-20,-2),(39,21),(101,28),(172,26),(242,25),(305,26)]),
 (13,[(-292,-14),(-217,-10),(-174,-3),(-115,24),(-78,63),(-58,95),(-25,125),(24,141),(76,152),(139,153),(206,149),(300,143)]),
 (10,[(-181,-108),(-166,-72),(-152,-36),(-138,6),(-126,48),(-110,92),(-89,126),(-64,162),(-41,207)]),
 (10,[(-117,-55),(-98,-80),(-76,-112),(-54,-149),(-31,-186),(-10,-224)]),
 (9,[(-70,-22),(-52,-40),(-24,-49),(11,-50),(48,-51),(81,-47),(113,-31),(149,-25),(192,-24),(235,-24),(291,-26)]),
 (9,[(16,-224),(12,-191),(7,-165),(16,-130),(32,-97),(47,-65),(51,-12),(44,50),(33,102),(24,141)]),
 (9,[(88,-218),(97,-178),(111,-142),(124,-104),(139,-69),(152,-25),(171,26),(180,69),(196,111),(206,149),(220,216)]),
 (8,[(3,206),(40,192),(82,188),(126,189),(164,202),(203,217),(292,229)]),
 (7,[(-255,-95),(-210,-113),(-154,-126),(-98,-139),(-44,-151),(12,-152),(66,-151),(122,-149),(187,-144),(247,-141),(291,-133)]),
 (8,[(258,-225),(243,-176),(235,-136),(233,-92),(235,-45),(242,25),(251,74),(260,111),(282,160)]),
]
ZONE_DESIGN={
 '雷达阵地':('terminal','586E6D','C89049',16,13,2),
 '北岸营区':('barracks','92A096','507E75',14,16,2),
 '一号机库':('hangar','60767C','BF874C',29,29,2),
 '南岸库区':('cargo','82775D','59786B',19,22,2),
 '储油区':('cargo','6C7770','B2935C',14,16,1),
 '西港船坞':('dock','6B8390','BA8355',17,19,2),
 '沉船平台':('dock','485F62','BE9159',14,14,1),
 '北湾滩头':('barracks','758780','C0965B',11,13,1),
 '营区码头':('dock','647F81','BB8A52',13,17,2),
 '西侧仓区':('cargo','79886D','BB824F',19,21,2),
 '奥林匹斯':('hotel','AB9A86','5E766C',20,19,3),
 '克拉广场':('market','A58F7A','896372',17,15,2),
 '排水隧道':('terminal','6C8184','A09A69',13,13,2),
 '礼堂花园':('arcade','A89984','BD7C45',19,16,2),
 '艺廊酒店':('hotel','B69F8B','4C807F',20,19,3),
 '酒店大堂':('hotel','9D8F7F','877481',18,18,3),
 '空中庭院':('arcade','B7A589','677B65',20,15,2),
 '西侧艺廊':('market','A39388','91718D',17,18,2),
 '东侧艺廊':('hotel','9C9992','66858B',18,18,3)
}

def segment(x,z,a,b):
    ax,az=a;bx,bz=b;u=bx-ax;v=bz-az
    t=np.clip(((x-ax)*u+(z-az)*v)/(u*u+v*v),0,1)
    d=np.hypot(x-ax-u*t,z-az-v*t)
    return d,t*math.hypot(u,v)

def make_streets(i,h,observed):
    d=np.full(h.shape,999,dtype='float32')
    centers=d.copy(); along=np.zeros(h.shape,dtype='float32'); major=np.zeros(h.shape,dtype=bool)
    for width,pts in [WAKE_STREETS,STRIP_STREETS][i]:
        for a,b in zip(pts,pts[1:]):
            sx=max(-R,min(a[0],b[0])-width-9);ex=min(R,max(a[0],b[0])+width+9)
            sz=max(-R,min(a[1],b[1])-width-9);ez=min(R,max(a[1],b[1])+width+9)
            sl=(slice(sz+R,ez+R+1),slice(sx+R,ex+R+1))
            rr,t=segment(X[sl],Z[sl],a,b)
            mag=rr-width*.5;better=mag<d[sl]
            d[sl][better]=mag[better];centers[sl][better]=rr[better]
            along[sl][better]=t[better];major[sl][better]=width>=11
    mask=d<=0
    if i==0:mask&=h>WATER+.23
    return mask,d,centers,along,major

def prepare_ground(i,sample,route):
    base=sample['height'].astype('float32')
    smooth=gaussian_filter(base,.56)
    med=median_filter(smooth,size=3)
    spike=(abs(smooth-med)>.41)&(abs(med-median_filter(smooth,size=5))<.35)
    h=np.where(spike,med,smooth)
    # Fair the subgrade under both rebuilt street networks. Feather the
    # shoulder back into the measured hills without creating curbs as lips.
    road,dist,center,along,wide=make_streets(i,h,sample['color'])
    weight=np.clip((3.5-dist)*.15,0,.68)*road
    h=h+weight*(gaussian_filter(h,2.3)-h)
    if i==1:
        # An elevated terrain triangle is not a road hump. Re-grade connected
        # city travel lanes to an even maximum rise, then feather its cut
        # into the surrounding measured ground without changing the heights
        # of parks, footpaths and deliberate non-road terraces.
        live=(dist<2.45)
        smooth_road=np.where(live,h,900).astype(np.float32)
        for _ in range(72):
            q=smooth_road
            p=np.pad(q,1,constant_values=900)
            cap=np.minimum.reduce([p[:-2,1:-1],p[2:,1:-1],p[1:-1,:-2],p[1:-1,2:]])+.22
            smooth_road=np.where(live,np.minimum(q,cap),900)
        delta=np.where(live,smooth_road-h,0)
        # Do not bring neighbouring hills back through the new zero-lip lane.
        blur=gaussian_filter(delta,3.3)/np.maximum(.17,gaussian_filter(live.astype(np.float32),3.3))
        h=np.where(live,smooth_road,h+blur*np.clip((10-dist)/8,0,1))
        # Retain the established underpass height and sloped portals in both modes.
        u=X-33;v=Z-59;deep=-4.12+np.maximum(0,abs(v)-12)*.24
        w=np.clip((11-abs(u))/3.,0,1)*np.clip((33-abs(v))/5.,0,1)
        h=h*(1-w)+np.minimum(h,deep)*w
    if not i:
        # Stable playable corners for the same low shore docks. Only remove
        # narrow rises around those registered shoreline neighborhoods.
        for x,z in [(-156,261),(-147,253),(-307,6),(-297,3)]:
            u=np.hypot(X-x,Z-z)
            w=np.clip((14-u)*.035,0,.36)
            h=h+(gaussian_filter(h,1.45)-h)*w*(h>WATER)
    if i==0:
        # Fair a shallow channel on the seawards side of each existing dock.
        # Reserve the exact arrival XY and a dry dismount path. A source
        # terrace or rock that intersects the low straight rope is not raised.
        for x,z,sx,sz in NAVAL_DOCKS:
            vx,vz=sx-x,sz-z;norm=math.hypot(vx,vz);vx/=norm;vz/=norm
            dx,dz=X-x,Z-z;along=dx*vx+dz*vz;cross=np.abs(dx*vz-dz*vx)
            floor=max(WATER+.83,min(-1.35,float(h[round(z)+R,round(x)+R])))
            channel=np.minimum(floor-.06*along,WATER+.55-np.maximum(0,along-5)*.116)
            w=np.clip((7.1-cross)/4.0,0,1)*np.clip((53-along)/12,0,1)*np.clip(along/3.2,0,1)
            h=np.where(along>0,h+w*(np.minimum(h,channel)-h),h)
            local=np.hypot(dx,dz)
            alpha=np.clip((4.0-local)/2.15,0,1)
            h=h+alpha*(floor-h)
    # Spawns and capture flags remain the same authored layout. Do not import
    # reference-file spawn records. A thin raised island deck stays a geometry prop.
    return h,road,dist,center,along,wide,int(spike.sum())

def unpack_objects(data):
    return [(m,n,(x+X)*.5,(z+Z)*.5,(y+Y)*.5,X-x,Z-z,Y-y)
            for m,n,x,z,y,X,Z,Y,_ in data['objects']]

def safe_claims(i,h,road,route,objects,draw):
    rng=np.random.default_rng(670040+i)
    aslot=lambda mat,x,z:mat[max(0,min(N-1,round(z)+R)),max(0,min(N-1,round(x)+R))]
    claims=[]
    stage=[]
    flags=[]
    for mode in ('conquest','breakthrough'):
        for f in route[mode]['points']+route[mode]['headquarters']:
            stage.extend(zip(f.get('entries',[])[::2],f.get('entries',[])[1::2]))
            stage.extend(zip(f.get('spawns',[])[::2],f.get('spawns',[])[1::2]))
            stage.append((f['x'],f['z']))
            if not 'name' in f:continue
            if all(p['name']!=f['name'] for p in flags):flags.append(f)
    def inhold(x,z,w=0,d=0):
        return i and abs((x-108)*.9848+(z+20)*.17365)<48+w and -35.9-d<-(x-108)*.17365+(z+20)*.9848<25.9+d
    def ground(x,z):return float(aslot(h,x,z))
    def free(x,z,w,d,guard=2.4,allow_wet=False):
        if abs(x)+w/2>316 or abs(z)+d/2>249 or inhold(x,z,w/2,d/2):return False
        if i==0 and any(abs(x-a)<w*.5+8 and abs(z-b)<d*.5+8 for a,b,sx,sz in NAVAL_DOCKS):return False
        if any(abs(x-a)<(w+c)*.5+2.2 and abs(z-b)<(d+e)*.5+2.2 for a,b,c,e in claims):return False
        if any(abs(x-a)<w*.5+guard and abs(z-b)<d*.5+guard for a,b in stage):return False
        xs=slice(round(x-w*.5-1)+R,round(x+w*.5+1)+R+1); zs=slice(round(z-d*.5-1)+R,round(z+d*.5+1)+R+1)
        slab=h[zs,xs]
        if slab.size==0 or np.any(road[zs,xs]):return False
        if not allow_wet and (i==0 and slab.min()<WATER+.21 or i and slab.min()<-2.9):return False
        return np.ptp(slab)<2.6
    def place(x,z,style,wide,deep,levels,color,accent,name):
        yaw=int(rng.integers(0,4))*90
        fw,fd=(deep,wide) if yaw%180 else (wide,deep)
        if not free(x,z,fw,fd):return False
        x,z=round(x*4)*.25,round(z*4)*.25
        sample=h[round(z-fd/2)+R:round(z+fd/2)+R+1,round(x-fw/2)+R:round(x+fw/2)+R+1]
        y=float(np.median(sample))
        xs=np.abs(X[round(z-fd/2-3)+R:round(z+fd/2+3)+R+1,round(x-fw/2-3)+R:round(x+fw/2+3)+R+1]-x)
        zs=np.abs(Z[round(z-fd/2-3)+R:round(z+fd/2+3)+R+1,round(x-fw/2-3)+R:round(x+fw/2+3)+R+1]-z)
        blend=np.clip(1-np.maximum(xs-fw/2,zs-fd/2)/2.1,0,1)
        cell=h[round(z-fd/2-3)+R:round(z+fd/2+3)+R+1,round(x-fw/2-3)+R:round(x+fw/2+3)+R+1]
        if cell.shape!=blend.shape:return False
        y=round(y*4)*.25
        hslice=h[round(z-fd/2-3)+R:round(z+fd/2+3)+R+1,round(x-fw/2-3)+R:round(x+fw/2+3)+R+1]
        nearby=road[round(z-fd/2-3)+R:round(z+fd/2+3)+R+1,round(x-fw/2-3)+R:round(x+fw/2+3)+R+1]
        blend*=~nearby
        cell[:]=cell*(1-blend)+y*blend
        claims.append((x,z,fw,fd))
        draw.form(Blueprint(name,style,x,z,yaw,wide,deep,levels,rgb(color),rgb(accent),y))
        return True
    # Per-zone compound placements. Larger forms are given partner volumes
    # rather than filling flag courts or reused spawn and vehicle approaches.
    report={}
    for f in flags:
        key=f['name'];cfg=ZONE_DESIGN[key];x,z=f['x'],f['z']
        report[key]=0
        # The gallery exception stays wholly outside the exact 2B envelope.
        sizes=[cfg[3:6],(cfg[3]*.74,cfg[4]*.73,min(2,cfg[5])),(9,10,1)]
        for b,(w,d,levels) in enumerate(sizes):
            for sample in range(265):
                radius=12+math.sqrt(sample+1)*3.7
                angle=math.radians((sample*137.50776+b*113+len(key)*17)%360)
                fx, fz=x+math.cos(angle)*radius,z+math.sin(angle)*radius
                if place(fx,fz,cfg[0],w,d,levels,cfg[1],cfg[2],key+' '+str(b+1)):
                    report[key]+=1;break
    # Restore whole-map building density from source landmark and building clusters.
    # One footprint per measured block, not a copy of the mesh or its modular walls.
    selected=set()
    counts=Counter()
    for kind,name,x,z,y,w,d,tall in sorted(objects,key=lambda a: max(a[-3],a[-2]),reverse=True):
        if kind not in ('hotel','hall','terminal','facade','round','bridge'):continue
        if abs(x)>320 or abs(z)>250 or max(w,d)>116 or min(w,d)<2.5:continue
        if kind=='bridge':continue
        if w*d<26 or tall<2.8 or y-ground(x,z)>50:continue
        tile=(round(x/12),round(z/12))
        if tile in selected:continue
        style={'hotel':'hotel','hall':'hangar' if not i else 'arcade','terminal':'terminal','facade':'barracks' if not i else 'market','round':'cargo'}[kind]
        w=float(np.clip(w*.70+3,8,24));d=float(np.clip(d*.72+3,9,23))
        if i and tall>18 and free(x,z,w,d,3.1):
            g=ground(x,z)
            col=['768495','9E958D','627D83','7C7C9A'][sum(tile)%4]
            draw.tower(x,z,g,w,d,min(62,max(18,tall*.9)),col,'BEC1B4')
            claims.append((x,z,w,d));counts['tower']+=1;selected.add(tile)
        elif place(x,z,style,w,d,2 if tall>4.4 else 1,'879789' if not i else 'A39382','C69258' if not i else '719395','参照街区'):
            counts[style]+=1;selected.add(tile)
        if sum(counts.values())>=92:break
    # Some archipelagic buildings arrived in Blender as many short wall
    # strips. Group nearby source pieces by measured density rather than
    # discarding the district just because there is no single whole mesh.
    cells=defaultdict(list)
    for kind,name,x,z,y,w,d,tall in objects:
        if kind not in ('facade','terminal','hall','port','hotel') or abs(x)>317 or abs(z)>247:
            continue
        if y-ground(x,z)>12 or max(w,d)<1.8:continue
        cells[(math.floor(x/18),math.floor(z/18))].append((x,z,kind))
    for tile,candidates in sorted(cells.items(),key=lambda p:(-len(p[1]),p[0])):
        if len(candidates)<2:continue
        cx=float(np.median([p[0] for p in candidates]));cz=float(np.median([p[1] for p in candidates]))
        if any(abs(cx-x)<9 and abs(cz-z)<9 for x,z,w,d in claims):continue
        group=Counter(c[2] for c in candidates).most_common(1)[0][0]
        style=('dock' if group=='port' else 'terminal' if group=='terminal' else 'barracks') if not i else ('market' if group in ('port','facade') else 'hotel')
        colors=('819381','BA8955') if not i else ('AA9684','7D9993')
        for j in range(29):
            a=j*2.39996;r=1.8*math.sqrt(j)
            w,d=(9.5,11.5) if len(candidates)>=6 else (6.5,8.5)
            levels=2 if len(candidates)>=5 else 1
            if place(cx+math.cos(a)*r,cz+math.sin(a)*r,style,w,d,levels,*colors,'源建筑群'):
                counts['compound '+style]+=1;break
        if sum(counts.values())>=(57 if not i else 78):break
    # Street furniture comes from separately measured distributions. It stays
    # outside the building footprint, all drive lanes and safe arrival markers.
    occupied=set()
    for kind,name,x,z,y,w,d,tall in objects:
        tile=(round(x/4),round(z/4))
        if kind not in ('yard','public','port') or tile in occupied or not free(x,z,2.2,2.2,1.25):continue
        q='_'.join(name)
        style='planter' if 'planter' in q or 'fountain' in q else 'bench' if 'bench' in q else 'light' if 'lamp' in q else 'bollard' if 'bollard' in q else 'crate'
        draw.prop(x,z,ground(x,z),style,1.1 if style=='crate' else 1,len(occupied))
        occupied.add(tile)
        if len(occupied)>=245:break
    return report,counts,claims,stage

def compact_assets(i,h,route,objects,claims,stage,road):
    aslot=lambda mat,x,z:mat[round(z)+R,round(x)+R]
    leaves=[];taken=set()
    for kind,name,x,z,y,w,d,tall in objects:
        if kind!='trees' or abs(x)>319 or abs(z)>252 or tall<1.8:continue
        if (i==0 and aslot(h,x,z)<WATER+.25) or aslot(road,x,z):continue
        if any(abs(x-a)<c*.5+2 and abs(z-b)<e*.5+2 for a,b,c,e in claims):continue
        if any((x-a)**2+(z-b)**2<7 for a,b in stage):continue
        tile=(round(x/4.3),round(z/4.3))
        if tile in taken:continue
        taken.add(tile)
        q='_'.join(name); style=0 if 'coconut' in q else 1 if 'palm' in q else 2 if 'cypress' in q else 3
        leaves.append([style,x,z,(x*3+z*7)%360,float(np.clip(tall/(9 if style<2 else 6),.6,1.45)),.06])
    return leaves

def voxel(t):
    return (t.material<<12)|((t.tint>>12)&0xf00)|((t.tint>>8)&0xf0)|((t.tint>>4)&15)
def cells(b):
    # Constraint identity: shared integer cell coordinates drive render and collision.
    lo=np.rint((np.array([b.x0,b.y0,b.z0])+[320,8,256])*4).astype(int)
    hi=np.maximum(lo+1,np.rint((np.array([b.x1,b.y1,b.z1])+[320,8,256])*4).astype(int))
    return lo,hi
def intersect_blocks(boxes):
    chunks={}
    for b in boxes:
        lo,hi=cells(b)
        if min(lo)<0:lo=np.maximum(0,lo)
        if np.any(lo>=hi):continue
        for x in range(lo[0]//64,(hi[0]-1)//64+1):
            for y in range(lo[1]//64,(hi[1]-1)//64+1):
                for z in range(lo[2]//64,(hi[2]-1)//64+1):
                    p=(x,y,z);anchor=np.array(p)*64
                    start=np.maximum(lo-anchor,0);last=np.minimum(hi-anchor,64)
                    ind=tuple(slice(x,y) for x,y in zip(start,last))
                    chunks.setdefault(p,[]).append((ind,voxel(b),b.tag))
    return chunks

def mesh_native():
    path=Path(tempfile.gettempdir())/'storm67-remade-voxelmesh'
    path.mkdir(exist_ok=True);so=path/'mesh.so'
    if not so.exists() or so.stat().st_mtime<(HERE/'VoxelMesh.cpp').stat().st_mtime:
        subprocess.run(['c++','-O3','-shared','-fPIC','-std=c++17',str(HERE/'VoxelMesh.cpp'),'-o',str(so)],check=True)
    lib=ctypes.CDLL(str(so))
    lib.quads67.argtypes=[ctypes.c_void_p,ctypes.c_int,ctypes.c_int,ctypes.c_int,ctypes.c_void_p,ctypes.c_int]
    lib.runs67.argtypes=[ctypes.c_void_p,ctypes.c_int,ctypes.c_void_p,ctypes.c_int]
    return lib

def bake(i,source,out,plots):
    route=json.loads((ROOT/'Assets/Resources/Tide/Routes.json').read_text())['regions'][i]
    key=['wake','strip'][i];asset=['Wake','Strip'][i]
    measure=np.load(source/(key+'-reference.npz'))
    records=json.loads((source/(key+'-reference-objects.json')).read_text())
    objects=unpack_objects(records)
    h,road,distance,center,along,wide,spikes=prepare_ground(i,measure,route)
    draw=Draw()
    report,details,claims,stage=safe_claims(i,h,road,route,objects,draw)
    decks=landmarks(i,draw,h,claims)
    leaves=compact_assets(i,h,route,objects,claims,stage,road)
    # Record a private review snapshot of the new authored data only.
    plots.mkdir(parents=True,exist_ok=True)
    np.savez_compressed(plots/(key+'-new-ground.npz'),height=h,roads=road)
    (plots/(key+'-new-geometry.json')).write_text(json.dumps(dict(boxes=[asdict(x) for x in draw.box],
        doors=draw.doors,decks=decks,rooms=[asdict(x) for x in draw.rooms],trees=leaves),ensure_ascii=False,separators=(',',':')))
    C=Counter()
    C['rooms']=len(draw.rooms);C['doors']=len(draw.doors);C['trees']=len(leaves);C['decks']=len(decks)
    C['isolated heights cleaned']=spikes
    print(asset,'site architecture',report,'district',dict(details),'global',C,flush=True)
    # Nearshore sand, windblown chalk, and city sidewalk/paving are newly
    # generated. No original texture pixels in color, albedo, or ground atlas.
    micro=(np.sin(X*.217+Z*.056)*.51+np.sin(Z*.177-X*.086)*.49)*2.8
    if i==0:
        rgb_field=np.where((h<WATER+2.15)[...,None],[160,146,104],[97,116,86]).astype(np.float32)
        rgb_field=np.where((h<WATER)[...,None],[64,87,92],rgb_field)
    else:
        rgb_field=np.broadcast_to(np.array([158,142,125],np.float32),(*h.shape,3)).copy()
        rgb_field=np.where((distance<3.1)[...,None],[154,142,128],rgb_field)
        level=np.clip(h/21,0,1)
        rgb_field=rgb_field*(1-level[...,None]*.2)+np.array([94,106,103])*level[...,None]*.2
        # Original landscaping clusters select an independent warm stone,
        # planted edge, or dry terrace palette. Never copy source pixels.
        planting=np.zeros((N,N),dtype=bool)
        for _,x,z,*unused in leaves:
            planting[round(z)+R,round(x)+R]=True
        plantdist=distance_transform_edt(~planting)
        shade=np.clip((6-plantdist)/5.,0,.60)*(distance>3.1)
        rgb_field=rgb_field*(1-shade[...,None])+np.array([110,120,87])*shade[...,None]
    color=np.where(road[...,None],[79,84,88],rgb_field)
    color=np.clip(color+micro[...,None],0,255).astype('uint8')
    # Game's tactical map is 50 cm per cell; build it from our generated heights
    # and obstacle footprints. Flags, routes and player positions are overlaid.
    rawchart=np.clip((h[288:800,224:864]+5)*3.3,0,123).astype('uint8')
    chart=np.repeat(np.repeat(rawchart,2,axis=0),2,axis=1)
    for x,z,w,d in claims:
        a=max(0,round((x-w/2+320)*2));b=min(1280,round((x+w/2+320)*2))
        c=max(0,round((z-d/2+256)*2));e=min(1024,round((z+d/2+256)*2))
        chart[c:e,a:b]|=128
    border=512 if not i else 1024
    xs=np.linspace(224,863,border).round().astype(int)
    zs=np.linspace(288,799,border).round().astype(int)
    look=np.ix_(zs,xs)
    texture=np.zeros((border,border,4),np.uint8);texture[:,:,3]=255
    texture[:,:,0]=np.clip(.56-distance[look]*1.5,0,1)*205
    texture[:,:,1]=((abs(distance[look]+.28)<.16)&road[look])*179
    texture[:,:,2]=((center[look]<.62)&(along[look]%7.5<4)&wide[look]&road[look])*156
    atlas=io.BytesIO();Image.fromarray(texture[::-1]).save(atlas,format='PNG',compress_level=5)
    # Existing gameplay route registration only, with no imported Blender spawns.
    cp=route['conquest']['points']; cp=[cp[j] for j in [1,2,3,4,6]] if not i else cp
    def pos(a):return [a['x'],a['z']]
    positions=[pos(q) for q in cp+route['conquest']['headquarters']]
    pads=[];garages=[]
    for mode in ('conquest','breakthrough'):
        for n,q in enumerate(route[mode]['headquarters']):
            x,z=pos(q)
            for r in (4,5,7):
                xx=x+n*4+r;zz=z-r*.5
                pads.append((xx,zz))
            garages.append((x+7,z-2,0,n+3+(2 if mode=='breakthrough' else 0)))
    objects0=[]
    for mode,ids in [('conquest',[q for q in cp]),('breakthrough',route['breakthrough']['points'])]:
        for idx,F in enumerate(ids):
            x,z=pos(F)
            for kind,(a,b) in enumerate([(0,0),(-4,2),(3,-2),(1,4)]):
                objects0.append((x+a,z+b,kind,idx+(32 if mode=='breakthrough' else 0),.85,.85))
    if i==0:
        # The two newer conquest flags are identified through their registered
        # breakthrough source rows by ReadPlacements, not by renumbering saves.
        pass
    pack=io.BytesIO();write=lambda f,*v:pack.write(struct.pack('<'+f,*v))
    arr=lambda q:pack.write(np.ascontiguousarray(q).tobytes())
    def group(items):
        write('i',len(items))
        if items:arr(np.asarray(items,dtype='<f4'))
    write('4sii',b'V677',i,N);arr(np.rint(h*100).astype('<i2'));arr(color);arr(road.astype('uint8'));arr(chart)
    for g in (positions,pads,[],[],leaves,objects0,garages):group(g)
    image=atlas.getvalue();write('i',len(image));pack.write(image)
    lib=mesh_native();quads=np.empty((6*64**3,8),np.uint8);runs=np.empty((64**3,6),np.uint8)
    def quad(g,step,solid):
        n=lib.quads67(g.ctypes.data,len(g),step,int(solid),quads.ctypes.data,len(quads))
        if n<0:raise RuntimeError("V67 face capacity")
        return quads[:n].copy()
    for (x,y,z),marks in sorted(intersect_blocks(draw.box).items()):
        vox=np.zeros((64,64,64),dtype='<u2')
        for ind,t,tag in marks:vox[ind]=t
        full=quad(vox,1,False)
        if not len(full):continue
        # Use a lower-detail original voxel model at distance, not a second mesh asset.
        half=np.ascontiguousarray(vox.reshape(32,2,32,2,32,2).max(axis=(1,3,5)))
        far=np.ascontiguousarray(half.reshape(16,2,16,2,16,2).max(axis=(1,3,5)))
        mid=quad(half,2,False);far=quad(far,4,False);phys=quad(vox,1,True)
        n=lib.runs67(vox.ctypes.data,64,runs.ctypes.data,len(runs))
        if n<0:raise RuntimeError("V67 runs capacity")
        write('iffff5i',0,x*16-320,y*16-8,z*16-256,.25,len(full),len(mid),len(far),len(phys),n)
        for data in (full,mid,far,phys,runs[:n]):arr(data)
        C['tiles']+=1;C['faces']+=len(full);C['solid']+=len(phys)
    write('ii',-1,655360)
    # Native small roadside boxes have simultaneous art/solid on destruction.
    # A blocked heavy structural frame is never flagged as a crushable shoulder.
    shoulders=np.zeros((2048,2560),np.uint8)
    for b in draw.box:
        if b.tag not in ('low obstacle','bridge railing'):continue
        x0,x1=max(0,round((b.x0+320)*4)),min(2560,round((b.x1+320)*4))
        z0,z1=max(0,round((b.z0+256)*4)),min(2048,round((b.z1+256)*4))
        shoulders[z0:z1,x0:x1]=1
    arr(np.packbits(shoulders.ravel(),bitorder='little'))
    raw=pack.getvalue(); del pack
    (plots/(asset+'-fresh.v67')).write_bytes(raw)
    payload=gzip.compress(raw,compresslevel=7,mtime=0)
    out.mkdir(parents=True,exist_ok=True)
    for old in out.glob(asset+'_*.bytes'):old.unlink()
    parts=[payload[i:i+196608] for i in range(0,len(payload),196608)]
    for step,p in enumerate(parts):(out/(asset+'_%02d.bytes'%step)).write_bytes(p)
    (out/(asset+'.json')).write_text(json.dumps(dict(schema=1,rawLength=len(raw),parts=len(parts),doors=draw.doors,decks=decks),ensure_ascii=False,separators=(',',':'))+'\n')
    (plots/(key+'-build-report.json')).write_text(json.dumps(dict(counts=C,sites=report,district=details,raw=len(raw),compressed=len(payload)),ensure_ascii=False,indent=2)+'\n')
    print(asset,'raw',len(raw),'compressed',len(payload),'segments',len(parts),*C.items(),flush=True)

if __name__=='__main__':
    q=argparse.ArgumentParser();q.add_argument('reference',type=Path);q.add_argument('output',type=Path);q.add_argument('drawings',type=Path)
    q.add_argument('--map',type=int,choices=(0,1));arg=q.parse_args()
    for i in ([arg.map] if arg.map is not None else [0,1]):bake(i,arg.reference,arg.output,arg.drawings)
