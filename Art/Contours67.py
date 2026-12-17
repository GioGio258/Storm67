"""Resample the source ground into a continuous metre lattice and write occupancy diagnostics."""
from Stamp67 import *
WATER=-3.54
def terrain(scene):
    i=scene.index
    zero,M=axes(i)
    dim=1089;wd=544
    r=790 if i else 745
    M[:,[0,2]]/=factor(i)**2
    x0=zero[0]-r;y0=zero[1]-r
    Z,C=scene.ground(x0-.25,y0-.25,r*4+1,r*4+1,.5)
    dz=zero[2]
    grid=np.arange(-wd,wd+1,dtype=np.float32)
    a,b=np.meshgrid(grid,grid)
    xy=np.stack((r+a*M[0,0]+b*M[0,2],r+a*M[1,0]+b*M[1,2]),axis=0)[::-1]*2
    missing=Z<-300
    Z-=dz
    Z[missing]=-10 if not i else .018
    C[missing]=[128,113,91]
    zz=ndi.map_coordinates(Z,xy,order=1)
    cc=np.stack([ndi.map_coordinates(C[:,:,k],xy,order=1) for k in range(3)],axis=2)
    if i:
        zz=np.clip(zz,-5.7,17.)
        high=np.maximum(0,abs(a)-321)+np.maximum(0,abs(b)-256)
        zz=np.minimum(zz,6.6+np.minimum(14,high*.35))
    else:
        zz=np.maximum(zz,-6.27)
        # Preserve the measured waterline, deepen only the submerged side of the intertidal fringe.
        zz=np.where(zz<WATER,np.maximum(-6.19,WATER+1.9*(zz-WATER)),zz)
    info('heights',i,np.round(np.percentile(zz[288:800,224:864],[0,2,10,50,80,95,98,100]),2))
    np.savez(log/f'land{i}',z=zz,c=cc)
    return zz,cc
def floor_at(z):
    x=np.arange(2560)*.25-319.875;d=np.arange(2048)*.25-255.875
    return ndi.map_coordinates(z,np.meshgrid(x+544,d+544,indexing='ij')[::-1],order=1)
@njit(cache=True)
def profiling(g,z):
    n,m=z.shape
    dest=np.empty((m,n,4),np.float32)
    for k in range(n):
        for j in range(m):
            height=z[k,j]
            l=max(0,int((height+8)*4+.41))
            band=0
            roof=0
            for y in range(l,min(l+12,128)):
                if g[k,y,j]:band=max(band,y-l+1)
            for y in range(127,l-1,-1):
                if g[k,y,j]:roof=y-l+1;break
            dest[j,k,0]=height;dest[j,k,1]=band;dest[j,k,2]=roof;dest[j,k,3]=int(g[k,max(0,l+roof-1),j])
    return dest
def pic(g,z,c,i,key):
    from PIL import ImageDraw,ImageFont
    prof=profiling(g,floor_at(z))
    mesh=prof[...,2];h=prof[...,0];wall=prof[...,1];color=prof[...,3].astype(int)
    soil=np.repeat(np.repeat(c[288:800,224:864],4,axis=0),4,axis=1).astype('float32')
    soil=np.clip(soil*1.35+6,10,251)
    soil[(h<WATER)&(i==0)]=[34,95,121]
    hits=mesh>0
    source=np.stack(((color>>8&15)*17,(color>>4&15)*17,(color&15)*17),axis=-1).astype(float)
    up=source*(.676+.239*np.clip(mesh*.012,0,1))[...,None]
    roof=soil.copy()
    roof[hits]=up[hits]
    plan=soil.copy()
    plan[(wall>0)&(wall<=2)]=[129,149,137]
    plan[wall>2]=[31,44,55]
    plan[(wall<=2)&(mesh>14)]=[157,122,78]
    for tag,img in [('roof',roof),('plan',plan)]:
        im=Image.fromarray(np.uint8(img[::-1]))
        dd=ImageDraw.Draw(im);font=ImageFont.truetype('consola.ttf',16)
        for a in range(-320,321,20):
            for d in range(-240,241,20):
                px,py=1280+a*4,1024-d*4
                dd.line((px-4,py,px+4,py),fill='red');dd.line((px,py-4,px,py+4),fill='red')
                if a%40==0 or d%40==0:dd.text((px+3,py-15),f'{a},{d}',font=font,fill='yellow',stroke_width=1,stroke_fill='black')
        im.save(log/f'{key}{tag}{i}.png')
    np.save(log/f'{key}profile{i}',prof)
if __name__=='__main__':
    for i in [0,1]:
        z,c=terrain(Scene(i))
        pic(np.load(log/f'field{i}.npy',mmap_mode='r'),z,c,i,'raw')
        info('MAP',i)
