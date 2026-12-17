"""Clear roadside plots in a cooked 67 sector, keeping unrelated tiles byte-identical."""
import sys,struct,json,math
import numpy as np
from pathlib import Path
from Plan67 import road, BRIDGES, groups, PLOTS, root
from Mesh67 import quads, shrink, runs
from Support67 import cavity

# x,z -> centre and grade. Selected clear plots around both road networks.
STATIONS=[
    [(-124,157,-1.7),None,(229,-79,5.22),(-89,-84,2.26)],
    [(-161,-15,.03),(10,88,-.42),(157,4,.09),None]]
CARGO=[[(75,184),(127,177),(216,-90),(59,-138),(-159,-76)],
       [(61,94),(135,97),(213,71),(-6,62)]]

def roadmask(i):
    x=np.arange(-544,545,dtype='f4')
    gap=road(x[None,:],x[:,None],i)[0]
    return gap

def park(i,base,z,lanes,roaddist,roof,posts):
    """Search the shoulder of the same capture point. Both teams retain all original markers."""
    pads,garage,lots=base
    fixed=[(x,y,4 if k%10!=2 else 9,4 if k%10!=2 else 9) for k,(x,y) in enumerate(pads) if k%10!=8]
    fixed+=[(x,y,3.5,3.5) for x,y,_,_ in garage]
    fixed+=[(x,y,8.2,8.2) for x,y,h in lots]
    if not i:
        fixed+=[((a+b)/2,d,(b-a)/2+4,w/2+1) for a,b,d,_,w,_ in BRIDGES]
        fixed+=[(-230,-19,10.5,2.1),(-71,169,10,10),(36,20,2.8,10),(18,-8,2.8,10)]
    else:
        fixed+=[(33,66,33,13),(124,46,9,8)]
        fixed+=[(a,b,2,2) for a,b in [(-56,-85),(-12,-53),(-67,84),(-58,61),(103,7),(138,13),(96,158),(134,122),(14,27),(94,-23)]]
    for m in groups[i]:
        for r in m['points']+m['headquarters']:
            fixed.append((r['x'],r['z'],2.2,2.2))
            for key in ['spawns','entries']:
                coords=r.get(key,[])
                fixed.extend((x,y,1.,1.) for x,y in zip(coords[::2],coords[1::2]))
    # The boulevard above the culvert is elevated on its own deck.
    skip=lambda k:i==1 and int(k) in [2,34]
    moved=[]
    cboxes=[]
    def ext(k):
        return (2.83,2.51) if k==0 else (2.01,.57) if k<3 else (.57,2.01)
    def sample(x,y,w,d):
        return np.s_[round(float(y)-d)+544:round(float(y)+d)+545,round(float(x)-w)+544:round(float(x)+w)+545]
    def clear(x,y,w,d):
        return roaddist[sample(x,y,w,d)].min()>.94 and not lanes[sample(x,y,w,d)].any()
    def relocate(name,ox,oz,w,d,ax,az,reach,others,floor,top):
        if clear(ox,oz,w,d):return ox,oz
        step=.25 if floor is not None else .5
        xx,zz=np.meshgrid(np.arange(-reach,reach+.1,step)+ax,np.arange(-reach,reach+.1,step)+az)
        mask=(xx-ax)**2+(zz-az)**2<=reach**2
        for x0,z0,hw,hd in others:
            if abs(x0-ax)<reach+w+hw+2 and abs(z0-az)<reach+d+hd+2:
                mask&=(abs(xx-x0)>hw+w+.34)|(abs(zz-z0)>hd+d+.34)
        # The forward and rear standing positions at a plaza must not be inside
        # another shelter. Reserve a continuous approach on both sides as well.
        if i and top==3.2:
            horizontal=w>d
            avoid=mask.copy()
            for other,(u,v,form,point,_,_) in enumerate(posts):
                if other==n or int(point)!=int(k):continue
                hw,hd=ext(form)
                avoid&=(abs(xx-u)>hw+(.76 if horizontal else 2.02))|(abs(zz-v)>hd+(2.02 if horizontal else .76))
                if form:
                    avoid&=(abs(xx-u)>(2.56 if horizontal else 4.46))|(abs(zz-v)>(4.46 if horizontal else 2.56))
            if np.any(avoid):mask=avoid
        xx,zz=xx[mask],zz[mask]
        rank=[]
        for x,y in zip(xx,zz):
            if not clear(x,y,w,d):continue
            sec=sample(x,y,w+.5,d+.5)
            level=float(np.median(z[sec]))
            if level< -2.2 and not i:continue
            if floor is not None and abs(level-floor)>1.1:continue
            t=roof[round((y+256-d-.46)*4):round((y+256+d+.46)*4),round((x+320-w-.46)*4):round((x+320+w+.46)*4)]
            ht=(t.max()-level)
            ht=min(ht,top+.25)
            score=math.hypot(x-ox,y-oz)+max(ht,0)*.16+(t>level+.3).sum()*.014+np.ptp(z[sec])*.99
            if floor is not None:
                score+=abs(level-floor)*3.4+max(0,math.hypot(x-ax,y-az)-11)*.35
            rank.append((score,x,y))
        if not rank:raise ValueError((name,ox,oz))
        score,x,y=min(rank)
        print('%s (%.1f %.1f) -> (%.1f %.1f)'%(name,ox,oz,x,y))
        moved.append((x,y,max(1.42,w) if i and top==3.2 else w,max(1.42,d) if i and top==3.2 else d,top))
        return x,y
    def elsewhere(n):
        return [(x,y,*ext(t)) for j,(x,y,t,k,w,d) in enumerate(posts) if j!=n and (n is None or int(k)//32==int(posts[n][3])//32)]
    for n,(x,y) in enumerate(CARGO[i]):
        ox,oz=relocate('cargo'+str(n),x,y,3.25,1.46,x,y,20,fixed+elsewhere(None)+cboxes,None,3.3)
        cboxes.append((ox,oz,3.25,1.46))
    for n,(x,y,t,k,w,d) in enumerate(posts):
        if skip(k):continue
        r=groups[i][int(k)//32]['points'][int(k)%32]
        u,v=r['x'],r['z']
        level=z[round(v)+544,round(u)+544]
        posts[n,:2]=relocate('post%d.%d'%(k,t),x,y,*ext(t),u,v,14.5,fixed+elsewhere(n)+cboxes,level,3.2 if t else 8.5)
    return cboxes,moved

def decode(data):
    g=np.zeros((64,64,64),dtype='uint16')
    for x,y,z,n,c in struct.iter_unpack('<BBBBH',data):
        g[x,y,z:z+n]=c
    return g

def encode(g,x,y,z):
    fine=quads(g,1)
    cavity(fine,g)
    half=shrink(g)
    parts=[fine,quads(half,2),quads(shrink(half),4),quads(g,1,True),runs(g)]
    return struct.pack('<iffff5i',0,x,y,z,.25,*map(len,parts))+b''.join(p.tobytes() for p in parts)

def chunks(f):
    while True:
        start=f.tell()
        kind=struct.unpack('<i',f.read(4))[0]
        if kind<0:return
        x,y,z,cell,full,mid,far,solid,span=struct.unpack('<4f5i',f.read(36))
        f.seek((full+mid+far+solid)*8,1)
        raw=f.read(span*6)
        end=f.tell()
        yield start,end,x,y,z,raw
        f.seek(end)

def read_roof(f):
    # Highest occupied voxel in each 25 cm field column.
    result=np.full((2048,2560),-8,'f')
    for start,end,x,y,z,raw in chunks(f):
        if not raw:continue
        r=np.frombuffer(raw,'u1').reshape(-1,6)
        a=np.repeat(r[:,:3],r[:,3],axis=0).astype('i')
        k=np.cumsum(r[:,3].astype('i'))-r[:,3]
        u=a[:,0]+round((x+320)*4)
        v=a[:,2]+round((z+256)*4)+np.arange(len(a))-np.repeat(k,r[:,3])
        np.maximum.at(result,(v,u),a[:,1]*.25+y+.25)
    return result

def revise(source,destination,manifest,i):
    if source.resolve()==destination.resolve():raise ValueError("Separate output file required")
    roads=roadmask(i)
    with source.open('rb') as f:
        header=f.read(12)
        if struct.unpack('<4sii',header)!=(b'V677',i,1089):raise ValueError('Unsupported map')
        def read(dtype,*shape):return np.fromfile(f,dtype,int(np.prod(shape))).reshape(shape)
        def arr(w):return read('<f4',int(read('i4',1)[0]),w)
        z=read('<i2',1089,1089)*.01
        rgb=f.read(1089**2*3)
        lanes=read('u1',1089,1089)
        chart=read('u1',1024,1280)
        positions,pads,lots,bridges,flora,posts,services=[arr(w) for w in [2,2,3,6,6,6,4]]
        if not np.allclose(lots,PLOTS[i]):raise ValueError('Run this pass once, on the unmodified sector')
        markings=f.read(int(read('i4',1)[0]))
        start=f.tell()
        roof=read_roof(f)
        if int(read('i4',1)[0])!=655360:raise ValueError('Shoulder data missing')
        shoulders=np.unpackbits(read('u1',655360),bitorder='little').reshape(2048,2560)
        if f.read(1):raise ValueError('Unexpected sector data')
        homes=lots.copy()
        old=posts.copy()
        pads_to_clear=[]
        for k,v in enumerate(STATIONS[i]):
            if not v:continue
            x,d,base=v
            lots[k,:2]=[x,d]
            pads_to_clear.append((x,d,7.64,7.64,19,base))
        for x,d,_ in lots:
            if roads[int(d)+536:int(d)+553,int(x)+536:int(x)+553].min()<=.49:
                raise ValueError('Road at station footprint')
        cargo,moved=park(i,(pads,services,lots),z,lanes,roads,roof,posts)
        # Keep the original ID for version 0.9 strength settings.
        relocations=[]
        def record(a,b,kind):
            if abs(a[0]-b[0])+abs(a[1]-b[1])<.001:return
            relocations.append(dict(x=float(a[0]),z=float(a[1]),u=float(b[0]),v=float(b[1]),kind=kind))
        for a,b in zip(homes,lots):record(a,b,0)
        for a,b in zip(old,posts):
            if not a[2]:record(a,b,4)
        for a,b in zip(CARGO[i],cargo):record(a,b,1)
        for x,d,w,h,t in moved:
            level=np.median(z[round(d)+543:round(d)+546,round(x)+543:round(x)+546])
            # Join the arcade of the last hotel to the existing upper plaza.
            if i and 131<x<142 and 132<d<145:level=6.39
            pads_to_clear.append((x,d,w+.58,h+.58,t,max(-2.05,level) if i==0 else level))

        # Only the empty lot and its gradient change. Avoid reshaping a single road vertex.
        previous=z.copy()
        cap=np.full(roof.shape,-8.,'f')
        alive=np.ones(len(flora),bool)
        for x,d,w,h,t,level in pads_to_clear:
            row,col=round(d)+544,round(x)+544
            patch=np.s_[row-14:row+15,col-14:col+15]
            a=np.arange(-14,15)
            gap=np.maximum(abs(a[None,:]+col-544-x)-w,abs(a[:,None]+row-544-d)-h)
            m=np.clip(gap/(3.5 if t>10 else 1.58),0,1)
            weight=(1-m*m*(3-2*m))*(lanes[patch]==0)
            z[patch]+=(level-z[patch])*weight
            limit=np.s_[round((d+256-h-.14)*4):round((d+256+h+.14)*4),round((x+320-w-.14)*4):round((x+320+w+.14)*4)]
            cap[limit]=np.maximum(cap[limit],level+t+.51)
            reach=np.where(flora[:,0]<4,1.7,.55)*flora[:,4]
            alive&=(abs(flora[:,1]-x)>w+reach)|(abs(flora[:,2]-d)>h+reach)
        # Small adjoining plots can share a falloff. Apply the flat bearing
        # surfaces last, keeping the edge at street height.
        for x,d,w,h,t,level in pads_to_clear:
            u,v=round(x)+544,round(d)+544
            a=np.arange(-10,11)
            ix=np.s_[v-10:v+11,u-10:u+11]
            flat=(abs(a[None,:]+u-544-x)<=w)&(abs(a[:,None]+v-544-d)<=h)
            z[ix][flat&(lanes[ix]==0)]=level
        if np.any(z[lanes!=0]!=previous[lanes!=0]):raise ValueError('Road changed')
        flora=flora[alive]
        cleared=cap>-8
        shoulders[cleared]=0
        chart[(cleared&(roof<=cap)).reshape(1024,2,1280,2).all(axis=(1,3))]=0

        f.seek(start)
        rebuilt=0
        with destination.open('wb') as out:
            def data(a):out.write(struct.pack('<i',len(a)));out.write(a)
            out.write(header)
            out.write(np.rint(z*100).astype('<i2'))
            out.write(rgb);out.write(lanes);out.write(chart)
            for a in (positions,pads,lots,bridges,flora,posts,services):data(a)
            data(markings)
            for lo,hi,x,y,d,raw in chunks(f):
                if raw:
                    col=round((x+320)*4);row=round((d+256)*4)
                    ceiling=cap[row:row+64,col:col+64]
                    if ceiling.max()>y:
                        g=decode(raw)
                        mask=ceiling.T[:,None,:]>y+.25*np.arange(64)[None,:,None]
                        if np.any(g[mask]):
                            g[mask]=0
                            if g.any():out.write(encode(g,x,y,d))
                            rebuilt+=1
                            continue
                f.seek(lo)
                out.write(f.read(hi-lo))
            out.write(struct.pack('<i',-1))
            data(np.packbits(shoulders.ravel(),bitorder='little'))
        manifest.write_text(json.dumps(dict(moves=relocations),ensure_ascii=False,indent=2),encoding='utf-8')
        print('S67_CLEARANCE',i,'structures',len(pads_to_clear),'tiles',rebuilt,'flora',len(flora),'aliases',len(relocations))

def finish(pending,i):
    name=['Wake','Strip'][i]
    file=pending.with_suffix('.roads')
    locations=pending.with_suffix('.locations')
    revise(pending,file,locations,i)
    file.replace(pending)
    locations.replace(root/'Assets/Resources/Tide'/(name+'Sites.json'))

if __name__=='__main__':
    for i,name in enumerate(['Wake','Strip']):
        src=root/'Assets/StreamingAssets'/(name+'.v67')
        revise(src,root/'Logs'/(name+'.roads'),root/'Logs'/(name+'Sites.json'),i)
