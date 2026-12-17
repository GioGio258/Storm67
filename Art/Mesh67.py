"""Greedy exposed faces, material runs and progressively coarser geometry for Unity."""
from Contours67 import *
@njit(cache=True)
def shrink(g):
    # Choose the most common material in each 2x2x2 region. Retain even thin facade panels.
    h=np.zeros((g.shape[0]//2,g.shape[1]//2,g.shape[2]//2),np.uint16)
    for x in range(h.shape[0]):
        for y in range(h.shape[1]):
            for z in range(h.shape[2]):
                best=0;score=0
                for a in range(2):
                    for b in range(2):
                        for c in range(2):
                            val=g[x*2+a,y*2+b,z*2+c]
                            if not val:continue
                            new=4 if val>>12==12 else 3 if val>>12==2 else 1
                            if val==best:score+=1
                            elif new>=score:score=new;best=val
                h[x,y,z]=best
    return h
@njit(cache=True)
def quads(g,step,solid=False):
    # x,y,z,normal code, extent on next two axes and RGB444+material.
    N=max(g.shape)
    out=np.empty((max(256,6*np.count_nonzero(g)),8),np.uint8)
    pos=0
    mask=np.empty((N,N),np.uint16)
    si=np.empty(3,np.int32)
    for d in range(3):
        du=(d+1)%3;dv=(d+2)%3;u=g.shape[du];v=g.shape[dv]
        for face in range(2):
            for q in range(g.shape[d]):
                nei=q+2*face-1
                inside=nei>=0 and nei<g.shape[d]
                used=False
                for a in range(u):
                    for b in range(v):
                        if d==0:col=g[q,a,b]
                        elif d==1:col=g[b,q,a]
                        else:col=g[a,b,q]
                        if col and inside:
                            if d==0:n=g[nei,a,b]
                            elif d==1:n=g[b,nei,a]
                            else:n=g[a,b,nei]
                            if n:col=0
                        if col:
                            used=True
                            if solid:col=1
                        mask[a,b]=col
                if not used:continue
                for a in range(u):
                    for b in range(v):
                        col=mask[a,b]
                        if not col:continue
                        j=b+1
                        while j<v and mask[a,j]==col:j+=1
                        i=a+1
                        while i<u:
                            can=True
                            for k in range(b,j):
                                if mask[i,k]!=col:can=False;break
                            if not can:break
                            i+=1
                        for h in range(a,i):
                            for k in range(b,j):mask[h,k]=0
                        si[d]=q+face;si[du]=a;si[dv]=b
                        out[pos,0]=si[0]*step;out[pos,1]=si[1]*step;out[pos,2]=si[2]*step
                        out[pos,3]=2*d+face;out[pos,4]=(i-a)*step;out[pos,5]=(j-b)*step
                        out[pos,6]=col&255;out[pos,7]=col>>8
                        pos+=1
    return out[:pos]
@njit(cache=True)
def runs(g):
    out=np.empty((max(256,np.count_nonzero(g)),6),np.uint8);n=0
    for x in range(g.shape[0]):
        for y in range(g.shape[1]):
            z=0
            while z<g.shape[2]:
                k=g[x,y,z]
                if not k:z+=1;continue
                j=z+1
                while j<g.shape[2] and g[x,y,j]==k:j+=1
                out[n,0]=x;out[n,1]=y;out[n,2]=z;out[n,3]=j-z;out[n,4]=k&255;out[n,5]=k>>8
                n+=1;z=j
    return out[:n]

@njit(cache=True)
def clear_floor(g,heights):
    for x in range(g.shape[0]):
        for z in range(g.shape[2]):
            h=heights[x,z]
            cutoff=min(g.shape[1],max(0,math.floor((max(h,-4.32)+8.109)*4)))
            for y in range(cutoff):g[x,y,z]=0
            # clear isolated pinheads sunk into the ground
            for y in range(cutoff,min(cutoff+1,g.shape[1]-1)):
                if not g[x,y+1,z]:g[x,y,z]=0
def cubes(g,origin,step,mode,write):
    chunk=64
    start=time.time();tot=np.zeros(6,np.int64);peak=0
    for xi in range(0,g.shape[0],chunk):
        for zi in range(0,g.shape[2],chunk):
            for yi in range(0,g.shape[1],chunk):
                gl=g[xi:xi+chunk,yi:yi+chunk,zi:zi+chunk]
                if not np.any(gl):continue
                count=np.count_nonzero(gl)
                if count<2:continue
                tile=np.ascontiguousarray(gl)
                pos=np.array(origin)+np.array([xi,yi,zi])*step
                fine=quads(tile,1)
                if mode==0:
                    from Support67 import cavity
                    cavity(fine,tile)
                half=shrink(tile)
                mid=quads(half,2) if mode<2 else np.empty((0,8),np.uint8)
                far=quads(shrink(half),4) if mode<1 else np.empty((0,8),np.uint8)
                physics=quads(tile,1,True) if mode==0 else (quads(half,2,True) if mode==1 else np.empty((0,8),np.uint8))
                span=runs(tile) if mode==0 else np.empty((0,6),np.uint8)
                tot+=[1,len(fine),len(mid),len(far),len(physics),len(span)]
                peak=max(peak,len(fine))
                if write is not None:write(pos,step,mode,gl.shape,fine,mid,far,physics,span)
    info('meshed',mode,'chunks F M L phys runs',tot.tolist(),'max',peak,'time',round(time.time()-start,1))
    return tot
if __name__=='__main__':
    for i in [0,1]:
        g=np.load(log/f'field{i}.npy',mmap_mode='c');z=np.load(log/f'land{i}.npz')['z']
        clear_floor(g,floor_at(z))
        info('trimmed',i,np.count_nonzero(g))
        cubes(g,(-224,-8,-152),.25,0,None)
