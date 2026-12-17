"""Game art only. Fit supplied display meshes to the 67 voxel grid.
No character meshes or raw textures are shipped. Coarse variants are for crowd rendering.
"""
from pathlib import Path
import numpy as np, json, math
from numba import njit
from scipy import ndimage as ndi

ROOT=Path(__file__).resolve().parents[1]
CACHE=ROOT/'Logs'/'Shapes05'
KEYS='Drift Delta Mist Lynx Brook Pulse Vista Dash Kite Reed Flint Cedar Rotary Mount Blade Depot Bag Fog Gren Rocket'.split()
# In-game framing for each silhouette. All numbers specify render scale and animation sockets.
EXTENTS=[.94,.83,.62,.885,1.08,1.01,1.18,.315,.72,.84,.964,1.042,1.23,1.51,.304,1.606,.39,.166,.134,.99]
DETAIL=[112,101,77,105,124,111,137,58,87,98,113,121,67,81,68,35,38,27,24,97]
REAR=[.38,.354,.267,.372,.42,.383,.442,.065,.336,.37,.391,.407,.295,.324,.126,.5,.5,.5,.5,.35]
TOP=[.145,.147,.152,.147,.142,.149,.174,.073,.135,.141,.15,.107,.194,.151,.022,0,.118,.089,.084,.144]
# A restrained palette common to all the maps. Extra highlight colours are handled in Forge67.
PALETTE=np.array([[int(h[j:j+2],16) for j in (0,2,4)] for h in
    ('171D20 24292B 333939 444949 545B59 676E6A 81877F 999F96 B2B9AD C8CEC3 E6EADB '
     '232522 33342C 454433 5C5741 72694C 8F805D A08E68 C1AB81 D1BD9A EBD8AF '
     '352C26 554434 7A5737 985D33 BF7433 D18F43 F2B554 BD4531 A7D5DB 5E8B96 365560 '
     '282F27 353F32 485240 57654F 788064 8C9B72 A7AF93 B9C8AA').split()],np.float32)

@njit(cache=True)
def stamp(tri,uv,tex,mat,dims):
    sums=np.zeros((dims[0],dims[1],dims[2],4),np.float32)
    for k in range(len(tri)):
        steps=1
        for c in range(3):
            dx=tri[k,c,0]-tri[k,(c+1)%3,0]
            dy=tri[k,c,1]-tri[k,(c+1)%3,1]
            dz=tri[k,c,2]-tri[k,(c+1)%3,2]
            steps=max(steps,int(math.ceil(1.95*math.sqrt(dx*dx+dy*dy+dz*dz))))
        for a in range(steps+1):
            for b in range(steps+1-a):
                s=a/steps;t=b/steps;r=1-s-t
                i=int(s*tri[k,0,0]+t*tri[k,1,0]+r*tri[k,2,0])
                j=int(s*tri[k,0,1]+t*tri[k,1,1]+r*tri[k,2,1])
                z=int(s*tri[k,0,2]+t*tri[k,1,2]+r*tri[k,2,2])
                u=int(math.floor(128*(s*uv[k,0,0]+t*uv[k,1,0]+r*uv[k,2,0])))%128
                v=int(math.floor(128*(s*uv[k,0,1]+t*uv[k,1,1]+r*uv[k,2,1])))%128
                for c in range(3):
                    sums[i,j,z,c]+=tex[mat[k],v,u,c]
                sums[i,j,z,3]+=1
    return sums

def transform(i):
    d=np.load(CACHE/('%02d.npz'%i))
    p=d['p'].astype(np.float64)
    uv=d['uv']; mat=d['m']
    if i==7:
        mask=p[:,:,0].mean(1)<0
        p=p[mask];uv=uv[mask];mat=mat[mask]
        mask=p[:,:,1].mean(1)<-.7
        p[mask]+=np.array([.0,.279,-.073])
    if i==2:
        keep=p[:,:,2].mean(1)<.056
        p=p[keep];uv=uv[keep];mat=mat[keep]
    if i in (14,16,19):
        # Props in the supplied hand poses have arbitrary angles.
        basis=np.linalg.eigh(np.cov(p.reshape(-1,3).T))[1]
        if i==14:
            basis[:,2]*=np.sign(basis[0,2]);basis[:,1]*=np.sign(basis[2,1])
        elif i==16:
            basis=basis[:,[2,1,0]]
            basis[:,0]*=np.sign(basis[0,0]);basis[:,1]*=np.sign(basis[2,1])
        else:
            basis[:,2]*=-np.sign(basis[1,2]);basis[:,1]*=np.sign(basis[2,1])
        basis[:,0]=np.cross(basis[:,1],basis[:,2])
        q=p@basis
    elif i in (15,17,18):
        # The wooden pallet is the wide planar end at source Y=0. Y must point up.
        q=p.copy()
    else:
        q=p[:,:,[0,2,1]].copy()
        q[:,:,2]*=-1
    return q,uv,d['tex'],mat

@njit(cache=True)
def pack(arr):
    # Grow maximal runs along the longest silhouette axis first, then merge adjoining rows.
    h,w,d=arr.shape
    out=[]
    for i in range(h):
        for j in range(w):
            for k in range(d):
                v=arr[i,j,k]
                if v<0:continue
                end=k+1
                while end<d and arr[i,j,end]==v:end+=1
                top=j+1
                while top<w and np.all(arr[i,top,k:end]==v):top+=1
                right=i+1
                while right<h and np.all(arr[right,j:top,k:end]==v):right+=1
                arr[i:right,j:top,k:end]=-1
                out.append((i,j,k,right-i,top-j,end-k,v))
    return out

def convert(i,coarse):
    q,uv,tex,m=transform(i)
    p=q.reshape(-1,3)
    n=DETAIL[i] if not coarse else max(12,round(DETAIL[i]*.32))
    step=np.ptp(p,axis=0).max()/(n-.12)
    start=p.min(0)
    q=np.float32((q-start)/step+1.04)
    dims=np.floor(q.max((0,1))).astype('int32')+2
    raw=stamp(q,uv,tex,m,dims)
    live=raw[:,:,:,3]>0
    count,nn=ndi.label(live,structure=np.ones((3,3,3)))
    if nn>1:
        sizes=np.bincount(count.ravel());sizes[0]=0
        live&=(sizes[count]==sizes.max()) if i in (2,10) else (sizes[count]>max(2,sizes.max()*.003))
    pos=np.array(np.where(live)).T
    rgb=raw[live,:3]/raw[live,3,None]
    lum=rgb.mean(axis=1,keepdims=True)
    # Smooth texture-map noise and replace lights/preview colours with our miniature palette.
    t=np.clip((lum-32)*1.13+39,27,222)
    if i not in (14,15,16,17,18) and lum.mean()<86:t+=9
    rgb=t+(rgb-lum)*.93
    if i in (0,3,8,11,19,16,17,18):rgb*=np.array([1.025,1.03,.86])
    if i==14:rgb=t+np.array([-2,6,9])
    if i==16:rgb*=np.array([.89,1.05,.82])
    if i in (1,9,10):rgb+=np.array([-2,1,4])
    if coarse:rgb=(rgb//28)*28+15
    slot=np.argmin(((rgb[:,None,:]-PALETTE[None,:,:])**2).sum(2),axis=1)
    tone=np.full(live.shape,-1,np.int32);tone[live]=slot
    # Cull fully hidden interior voxels while keeping perforations.
    inside=ndi.binary_erosion(live)
    tone[inside]=-1
    packed=pack(tone)
    lo=pos.min(0);extent=(pos.max(0)-lo+1)
    unit=EXTENTS[i]/max(extent)
    offset=np.array([extent[0]*.5,extent[1]-TOP[i]/unit if i!=15 else 0,extent[2]*REAR[i]])
    rows=[]
    for x,y,z,w,h,d,c in packed:
        s=np.array([w,h,d]);a=(np.array([x,y,z])+s*.5-lo-offset)*unit
        col=''.join('%02X'%int(k) for k in PALETTE[c])
        rows.append([*np.round(a,5),*np.round(s*unit,5),col])
    print(KEYS[i],n,len(rows),'blocks',np.round(extent*unit,3),flush=True)
    return rows

if __name__=='__main__':
    group={}
    for i,key in enumerate(KEYS):
        group[key]=convert(i,False)
        if i<=11 or i in (14,19):group[key+'LOD']=convert(i,True)
    with (ROOT/'Art'/'Fit67.json').open('w',encoding='utf8') as f:json.dump(group,f,separators=(',',':'))
    print('S67_FIT',len(group),'skins',sum(map(len,group.values())),'blocks')
