"""Remove isolated fragments and seat suspended props on their local support."""
from Plan67 import *
@njit(cache=True)
def ground_contact(g,heights,q):
    nx,ny,nz=g.shape
    # Close sub-metre gaps below load bearing walls, especially at blended terrain cuts.
    for x in range(nx):
        for z in range(nz):
            h=int((heights[x,z]+8.)*4+.3)
            if h<0 or h>=ny-6 or q[x,z]>.3:continue
            for y in range(h,h+5):
                if not g[x,y,z]:continue
                if (g[x,y,z]>>12) not in (2,12,15):
                    for j in range(h,y):g[x,j,z]=g[x,y,z]
                break

@njit(cache=True)
def deglitch(g,height,q):
    nx,ny,nz=g.shape
    used=np.zeros((nx,ny,nz),np.uint8)
    queue=np.empty(np.count_nonzero(g)+1,np.int32)
    total=0;free=0;dropped=0;fixed=0
    for ix in range(nx):
        for iy in range(ny):
            for iz in range(nz):
                if g[ix,iy,iz]==0 or used[ix,iy,iz]:continue
                total+=1
                used[ix,iy,iz]=1
                queue[0]=(ix*ny+iy)*nz+iz
                n=0;end=1;contact=False
                best=9999.;support=0
                x0=ix;x1=ix;y0=iy;y1=iy;z0=iz;z1=iz
                while n<end:
                    p=queue[n];n+=1
                    x=p//(ny*nz);y=p//nz%ny;z=p%nz
                    gap=y-4*(height[x,z]+8)
                    if gap<1.22 or y==ny-1 or x==0 or x==nx-1 or z==nz-1 or z==0:contact=True
                    if q[x,z]<.3 and gap<best:best=gap;support=p
                    x0=min(x0,x);y0=min(y0,y);z0=min(z0,z)
                    x1=max(x1,x);y1=max(y1,y);z1=max(z1,z)
                    for a in range(max(0,x-1),min(nx,x+2)):
                        for b in range(max(0,y-1),min(ny,y+2)):
                            for c in range(max(0,z-1),min(nz,z+2)):
                                if g[a,b,c]==0 or used[a,b,c]:continue
                                used[a,b,c]=1
                                queue[end]=(a*ny+b)*nz+c;end+=1
                if contact:continue
                free+=1
                if (end>=14 and best<8.5) or (end>=70 and best<22.5 and y1-y0>=5 and max(x1-x0,z1-z0)<=42) or (end>=650 and best<32):
                    # Restore missing stems and footings outside the right of way.
                    x=support//(ny*nz);y=support//nz%ny;z=support%nz
                    for j in range(max(0,y-math.ceil(best)),y):
                        g[x,j,z]=0x7455;used[x,j,z]=1
                    fixed+=1
                else:
                    for m in range(end):
                        p=queue[m];g[p//(ny*nz),p//nz%ny,p%nz]=0
                    dropped+=end
    return total,free,fixed,dropped

def prepare(g,z,q):
    y=floor_at(z)
    ground_contact(g,y,q)
    info('islands: total, detached, seated, removed cells',deglitch(g,y,q))

@njit(cache=True)
def cavity(faces,g):
    # Store a small occlusion value in unused direction bits. A greedy rectangle costs
    # one value regardless of size. Long planes get softer shading than inset surfaces.
    n0,n1,n2=g.shape
    for f in range(faces.shape[0]):
        d=faces[f,3];axis=d//2;s=d%2
        w=faces[f,4];h=faces[f,5]
        if w*h>144:continue
        u=w//2;v=h//2
        x=int(faces[f,0]);y=int(faces[f,1]);z=int(faces[f,2])
        if axis==0:x+=s-1;y+=u;z+=v
        if axis==1:y+=s-1;z+=u;x+=v
        if axis==2:z+=s-1;x+=u;y+=v
        oc=0
        for stride in (1,3):
            for a in range(-1,2):
                for b in range(-1,2):
                    if a==0 and b==0:continue
                    p=x+(0 if axis==0 else b if axis==1 else a)*stride
                    q=y+(a if axis==0 else 0 if axis==1 else b)*stride
                    r=z+(b if axis==0 else a if axis==1 else 0)*stride
                    if 0<=p<n0 and 0<=r<n2 and 0<=q<n1 and g[p,q,r]!=0:
                        oc+=(2 if stride==1 else 1)
        if axis!=1 and x>=0 and x<n0 and z>=0 and z<n2:
            for k in (3,6,9,13):
                if y+k<n1 and g[x,y+k,z]!=0:oc+=2
        faces[f,3]=d+8*min(31,oc)
