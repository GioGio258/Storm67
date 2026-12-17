"""Bake six off-grid islands of solid voxel faces from Blender's Carriers collection."""
from pathlib import Path
import numpy as np,json,math,struct,re,sys,gzip
from scipy.spatial import ConvexHull
from numba import njit
D=Path(sys.argv[1])
data=np.memmap(D/'deck.bin',mode='r',dtype='u1')
rows=json.loads((D/'deck.json').read_text('utf8'))
def arrays(r):
    name,o,n,f,m,a=r
    return np.ndarray((n,3),'<f4',buffer=data,offset=o),np.ndarray((f,3),'<i4',buffer=data,offset=o+12*n)
def circle(P):
    # Deterministic smallest enclosing circle on the water plane, including hull overhangs.
    p=P[ConvexHull(P).vertices].astype(float)
    np.random.default_rng(67).shuffle(p)
    r=-1;c=np.zeros(2)
    for i,a in enumerate(p):
        if (a-c)@(a-c)<=r+1e-7:continue
        c=a;r=0
        for j,b in enumerate(p[:i]):
            if (b-c)@(b-c)<=r+1e-7:continue
            c=.5*(a+b);r=(c-a)@(c-a)
            for d in p[:j]:
                if (d-c)@(d-c)<=r+1e-7:continue
                m=np.array([b-a,d-a])
                c=a+np.linalg.solve(m, np.sum(m*m,axis=1)*.5);r=(c-a)@(c-a)
    assert np.max(np.linalg.norm(p-c,axis=1))<=math.sqrt(r)+.01
    return c,math.sqrt(r)
def paint(name):
    for regex,color in [
        ('flightdeck|helipad|elevatorplatform',0x485664),('glass|window',0x24485C),
        ('safety|railing|stairs|ladder|lightyellow|crane',0xE8A534),('radar|dome|white|antenna',0xCDD4CC),
        ('vent|pipe|grate|beam|door|cable|net|wheel',0x384653),('bridge|tower|superstructure',0x94A2A8),
        ('hull',0x6E818A),('walkwayplatform',0x5F747C),('container|crate',0x988051)]:
        if re.search(regex,name):return color
    return 0x63727C
@njit
def stamp(g,p,t,color):
    for tri in t:
        a,b,c=p[tri[0]],p[tri[1]],p[tri[2]]
        if max(a[1],b[1],c[1])<0:continue
        u=b-a;v=c-a
        n=max(1,int(math.ceil(max(np.sqrt(np.dot(u,u)),np.sqrt(np.dot(v,v)))*1.68)))
        for k in range(n+1):
            for j in range(n-k+1):
                x=int(math.floor(a[0]+(u[0]*j+v[0]*k)/n))
                y=int(math.floor(a[1]+(u[1]*j+v[1]*k)/n))
                z=int(math.floor(a[2]+(u[2]*j+v[2]*k)/n))
                if 0<=y<g.shape[1] and 0<=x<g.shape[0] and 0<=z<g.shape[2]:
                    g[x,y,z]=color
@njit
def greedy(planes):
    out=[]
    for a in range(planes.shape[0]):
        q=planes[a]
        for b in range(q.shape[0]):
            for c in range(q.shape[1]):
                k=q[b,c]
                if k==0:continue
                w=1;h=1
                while c+w<q.shape[1] and q[b,c+w]==k:w+=1
                while b+h<q.shape[0]:
                    good=True
                    for j in range(w):
                        if q[b+h,c+j]!=k:good=False;break
                    if not good:break
                    h+=1
                q[b:b+h,c:c+w]=0
                out.append((a,b,c,h,w,k))
    return out
groups=[[] for _ in range(6)]
for i,r in enumerate(rows):
    p,t=arrays(r);x,y,z=(p.min(0)+p.max(0))/2
    k=0 if z>460 else 1 if x< -540 else (2 if x> -28 else 3) if z>300 else (4 if x> -480 else 5)
    groups[k].append(r)
out=Path(__file__).resolve().parents[1]/'Assets/Resources/Tide/Carriers.bytes'
with gzip.GzipFile(filename=str(out),mode='wb',mtime=0) as fp:
    fp.write(b'S67C')
    for i,group in enumerate(groups):
        platform=i>=2
        pts=np.concatenate([arrays(r)[0] for r in group])
        if platform:
            ref=max([r for r in group if 'walkwayplatform_512' in r[0]],key=lambda r:arrays(r)[0][:,1].max())
            p=arrays(ref)[0];center=p[:,[0,2]].mean(0);top=p[:,1].max()+.18
            radius=5.;yaw=0.
        else:
            center,radius=circle(pts[:,[0,2]])
            ref=next(r for r in group if 'flightdeckmid' in r[0])
            m=np.array(ref[4]); yaw=math.atan2(m[1,0],-m[0,0])
            top=round(float(arrays(ref)[0][:,1].max())+.08,2)
        si=math.sin(yaw);co=math.cos(yaw)
        mat=np.array([[co,0,si],[0,1,0],[-si,0,co]],np.float32)
        h=.16 if platform else .4
        origin=np.array([center[0],top,center[1]],np.float32)
        off=np.array([-7.04,-17.6,-7.04] if platform else [-50.4,-21.6,-135.2],np.float32)
        grid=np.zeros((88,148,88) if platform else (252,178,676),np.int32)
        for r in group:
            name=r[0]
            if name.startswith('carrier_de_'):continue
            p,t=arrays(r)
            stamp(grid,((p-origin)@mat-off)/h,t,paint(name))
        # Waterline anti-fouling and a contrasting boot stripe.
        for y in range(grid.shape[1]):
            alt=top+off[1]+y*h
            if alt< -1.7:
                grid[:,y,:][grid[:,y,:]!=0]=0x922F21 if alt< -3.2 else 0x293640
        floor=round(-off[1]/h)
        if platform:
            grid[17:71,floor-3:floor,17:71]=0x52616C
            grid[20:68,floor:floor+19,20:68]=0
        else:
            for r in group:
                if re.search('bridge_main_01_part1|helipaddecal',r[0]):
                    p,t=arrays(r);print(r[0][12:],((p.mean(0)-origin)@mat).round(2))
            # Keep a flat movement surface even where adjacent deck segments overlap.
            for j in range(floor-2,floor+2):
                a=grid[:,j,:]
                deck=a==0x485664
                grid[:,floor-1,:][deck]=0x485664
                if j>=floor:a[deck]=0
        print('GROUP',i,len(group),'origin',origin,'yaw',math.degrees(yaw),'r',radius,'minmax',((pts-origin)@mat).min(0),((pts-origin)@mat).max(0),flush=True)
        fp.write(struct.pack('<9f',*origin,math.degrees(yaw),radius,h,*off))
        for axis in range(3):
            g=grid.transpose(axis,(axis+1)%3,(axis+2)%3)
            for sign in (1,-1):
                face=np.where(np.roll(g,-sign,axis=0)==0,g,0)
                rects=greedy(np.ascontiguousarray(face))
                fp.write(struct.pack('<i',len(rects)))
                for a,b,c,w,d,color in rects:
                    fp.write(struct.pack('<5HI',a+int(sign>0),b,c,w,d,color))
print('S67_CARRIERS_OK',out.stat().st_size)
