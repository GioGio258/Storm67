"""Generate periodic numeric relief/colour channels for the ground shader.
No source images. X and Z repeat, so filtered samples join across the tile edges.
The four bytes at each cell are surface slope X/Z, reflectance and a material mask.
"""
from pathlib import Path
import numpy as np
from scipy import ndimage as ndi
from scipy.spatial import cKDTree

dest=Path(__file__).resolve().parents[1]/"Assets/Resources/Tide/Ground67.bytes"
rng=np.random.default_rng(676023)
size=1024
y,x=np.indices((size,size),dtype='float32')
tau=np.float32(np.pi*2)
def unit(f):
    return (f-f.mean())/max(1e-5,f.std())
def noise(r=0):
    a=rng.standard_normal(x.shape,dtype='float32')
    return unit(ndi.gaussian_filter(a,r,mode='wrap')) if r else a
def clamp(f):
    return np.clip(f,0,1)
def field(name,h,albedo,region,amp):
    slope=[(np.roll(h,1,k)-np.roll(h,-1,k))*amp for k in (1,0)]
    a=np.stack([.5+slope[0],.5+slope[1],albedo,region],axis=-1)
    assert np.isfinite(a).all()
    q=np.rint(clamp(a)*255).astype('uint8')
    print(name,q.reshape(-1,4).mean(axis=0).round(2),q.reshape(-1,4).std(axis=0).round(2),flush=True)
    return q
def cells(n,warp):
    points=np.column_stack(((x+noise(17)*warp).ravel(),(y+noise(17)*warp).ravel()))%size
    tree=cKDTree(rng.random((n,2))*size,boxsize=size)
    r,k=tree.query(points,k=2,workers=3)
    return (r[:,1]-r[:,0]).reshape(x.shape).astype('float32'),k[:,0].reshape(x.shape)
def specks(n,rmin,rmax,aspect=.35,scatter=1):
    """Raised flecks with independent widths, angles and embedded mineral values."""
    surface=np.zeros_like(x);tint=surface.copy()
    for b in range(0,n,3000):
        m=min(3000,n-b)
        cx=rng.integers(0,size,(m,1,1))
        cy=rng.integers(0,size,(m,1,1))
        a=rng.random((m,1,1))*tau*scatter
        r=rng.uniform(rmin,rmax,(m,1,1))
        w=1.0/rng.uniform(aspect,1.,(m,1,1))
        v=rng.uniform(-1,1,(m,1,1))
        e=int(np.ceil(rmax))
        j,i=np.mgrid[-e:e+1,-e:e+1]
        q=((i*np.cos(a)+j*np.sin(a))**2+((j*np.cos(a)-i*np.sin(a))*w)**2)/r**2
        height=clamp(1-q)**.52
        idx=((cy+j)%size,(cx+i)%size)
        np.maximum.at(surface,idx,height)
        np.add.at(tint,idx,v*clamp(height*2))
    return surface,tint
def grass_blades():
    layer=np.zeros_like(x)
    hue=layer.copy()
    for _ in range(36):
        n=4800
        cx=rng.uniform(0,size,(n,1));cy=rng.uniform(0,size,(n,1))
        a=rng.uniform(0,tau,(n,1))
        span=rng.uniform(4,26,(n,1))
        s=np.linspace(0,1,30)[None,:]
        bend=s*s*rng.uniform(-6,6,(n,1))
        blade=np.sin(np.pi*s)**.45*rng.uniform(.25,1,(n,1))
        dx=np.sin(a);dy=np.cos(a)
        px=cx+span*s*dx+bend*dy;py=cy+span*s*dy-bend*dx
        tone=rng.uniform(-1,1,(n,1))
        for dr in (0,-.7,.7):
            ii=np.rint(px+dr*dy*(1-s)).astype('int32')%size
            jj=np.rint(py-dr*dx*(1-s)).astype('int32')%size
            np.maximum.at(layer,(jj,ii),blade*(1-abs(dr)*.3))
            hue[jj,ii]=tone*s
    return ndi.gaussian_filter(layer,.54,mode='wrap'),ndi.gaussian_filter(hue,.56,mode='wrap')

def beach():
    ripple=(y*19+x*4)*tau/size+noise(42)*1.3+noise(13)*.24
    ridge=(np.sin(ripple)+.24*np.sin(2*ripple+.7))*(.58+.38*clamp(.4+noise(55)))
    chips,tone=specks(5800,1,6)
    grit=noise(.66)
    height=.27*grit+.18*noise(2.4)+ridge+chips*1.72
    return field("coral",height,.53+.061*ridge+.067*grit+.036*noise(7)+.043*noise(36)+.256*tone,chips,.122)
def meadow():
    blades,bladeHue=grass_blades()
    stubble=noise(1.0)
    clumps=noise(11)
    light=unit(blades)
    height=.35*clumps+.52*light+.21*stubble
    return field("meadow",height,.49+.109*light+.067*stubble+.055*clumps+.074*bladeHue,.41+.23*noise(18)+.30*bladeHue,.159)
def basalt():
    width,labels=cells(2100,1.58)
    tint=rng.uniform(-1,1,2100)[labels]
    rock=clamp(width/4.5)**.59
    thick=rock*(.77+.34*tint)
    fine=noise(.83)
    h=thick+.116*fine+.133*noise(4)
    return field("volcanic",h,.355+.189*thick+.157*tint+.091*fine+.037*noise(21),1-rock,.385)
def street():
    width,labels=cells(18,9.3)
    fissure=clamp(1-width/3.6)*clamp(noise(33)*.71+.25)*clamp(.91+.3*noise(4))
    chip,tone=specks(54000,.81,2.38)
    grit=noise(.73)
    stone=noise(2.3)
    pale=.487+.081*grit+.044*stone+.047*noise(16)+.146*tone
    return field("road",grit*.192+stone*.134+chip*.41-fissure*1.15,pale-.39*fissure,fissure,.326)
def main():
    dest.parent.mkdir(parents=True,exist_ok=True)
    with dest.open('wb') as f:
        for generate in [beach,meadow,basalt,street]:
            q=generate()
            f.write(q.tobytes())
        # Independent weathering channels at 4 wavelengths.
        f.write(np.rint(clamp(np.stack([.5+.197*noise(k)[::2,::2] for k in (77,24,7,2)],axis=-1))*255).astype('uint8').tobytes())
    assert dest.stat().st_size==17825792
    print("S67_GROUND_OK",dest.stat().st_size)
if __name__=="__main__":main()
