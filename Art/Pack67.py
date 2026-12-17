"""Pack one self-contained little-endian v67 sector per map, including the tactical chart."""
from Support67 import *
from scipy.ndimage import maximum_filter, minimum_filter
out=root/'Assets'/'StreamingAssets'
out.mkdir(parents=True,exist_ok=True)

def influence(i,prof):
    # RGBA terrain detail atlas, rows start at south. 12.5 cm paint resolution.
    # R=asphalt, G=white, B=gold, A=contact occlusion
    result=np.zeros((4096,5120,4),np.uint8)
    x=np.arange(5120,dtype=np.float32)[None,:]*.125-319.9375
    for start in range(0,4096,256):
        d=np.arange(start,min(4096,start+256),dtype=np.float32)[:,None]*.125-255.9375
        gap,r,side,along,target,num=road(x,d,i)
        ch=result[start:start+256]
        main=(num==0)&(i==1)
        # The red channel carries graded shoulders and two wheel paths per lane.
        # Avoid UV discontinuities at corners by interpolating along the road centre.
        pave=np.clip(.54-gap*1.94,0,1)
        radius=np.where(main,np.abs(r-3.52*np.floor(r/3.52)-1.76),np.abs(r-2.23))
        track=np.exp(-((radius-.96+np.sin(.266*along)*.053)/.228)**2)
        shoulder=np.clip(-gap*.95,0,1)
        lane=(.43+.223*shoulder+(.31+.027*np.sin(along*.77))*track*shoulder)
        ch[...,0]=np.rint(pave*lane*255)
        marker=(abs(gap+.42)<.098)
        if i:
            stripe=(abs(r-3.55)<.093)|(abs(r-6.86)<.093)
            stripe&=(along%7.5<3)&main
            marker|=stripe
            cross=(abs(x-75)<2)|(abs(x-140)<2)|(abs(x-172)<2)|(abs(x-203)<2)|(abs(x-39)<2)|(abs(x+26)<2)|(abs(x+83)<2)
            cross=cross&(r<9.5)&(abs(side)%1.11<.52)&main
            marker|=cross
            # The boulevard markings belong on the elevated slab, not the culvert below it.
            drain=(abs(x-33)<17)&(abs(d-62)<16.6)
            marker[drain]=False
        ch[...,1]=marker*255
        ch[...,2]=(((abs(r-.18)<.078)&main)|((r<.112)&(along%6.73<3.83)&~main))*255
        if i:ch[...,2][drain]=0
    if not i:
        for a,b,v,y,w,n in BRIDGES:
            result[int((v-w*.75+256)*8):int((v+w*.75+256)*8),int((a+320)*8):int((b+320)*8)]=0
    obstruction=(prof[...,1]>2).astype('float32')
    low=ndi.gaussian_filter(maximum_filter(obstruction,3),1.43)
    mid=ndi.gaussian_filter(maximum_filter(obstruction,5),6)
    contact=.21*low+.24*mid+.18*ndi.gaussian_filter(maximum_filter(obstruction,5),18)
    result[...,3]=np.repeat(np.repeat(np.clip(255.-contact*255.,64,255).astype('uint8'),2,axis=0),2,axis=1)
    stream=io.BytesIO()
    Image.fromarray(result[::-1]).save(stream,format='PNG',compress_level=3)
    return stream.getvalue()

def landmark(g,origin,scale,i):
    # The animated replacement is registered to the source radar housing / vertical sign.
    x,y,z=origin
    limits=[(-82,-60,5.64,35,158,180),(114,135,9.97,39,36,57)][i]
    if i and scale<.3:
        # x=179.0, rail width 7 m, +7.5 deck. Keep the two original stair landings.
        g[1981:2013,56:74,1304:1476]=0
    a,b,c,d,e,f=limits
    def band(lo,hi,centre):
        return slice(max(0,round((lo-centre)/scale)),max(0,round((hi-centre)/scale)))
    g[band(a,b,x),band(c,d,y),band(e,f,z)]=0
def pack(i):
    start=time.time()
    sample=np.load(log/f'land{i}.npz');z=sample['z']
    c,p=adapt(i,z,sample['c'])
    g=np.load(log/f'field{i}.npy',mmap_mode='c')
    q=clean(i,g,z)
    origin=(-320,-8,-256)
    landmark(g,origin,.25,i)
    prepare(g,z,q)
    prof=profiling(g,floor_at(z))
    trees=plants(i,z,prof,q)
    info('field',i,np.count_nonzero(g))
    pic(g,z,c,i,'cooked')
    # 50 cm tactical cells. A roof above an open street does not count as a solid wall.
    def reduce(v):return v.reshape(1024,2,1280,2).max(axis=(1,3))
    chart=np.minimum(255,reduce(prof[...,2])).astype('uint8')
    chart[reduce(prof[...,1])>2]|=128
    # Low raised props only. Open ground, broad floors, tall walls, and the supports
    # beneath them stay outside the crush layer. Bit rows run west to east.
    band=prof[...,1].astype('uint8')
    roof=prof[...,2].astype('uint8')
    mask=(band>0)&(band<=5)&(maximum_filter(band,3)<=5)
    mask&=(minimum_filter((band>0).astype('uint8'),9)==0)
    mask&=(roof<=5)|(roof>=17)
    mask&=prof[...,0]>(-4.1 if i==0 else -6.6)
    shoulders=np.packbits(mask.ravel(),bitorder='little')
    info('crushable columns',i,int(mask.sum()))
    K=Path(['Wake.v67','Strip.v67'][i])
    pending=log/(K.name+'.partial')
    with open(pending,'wb') as f:
        def data(fmt,*nums):f.write(struct.pack('<'+fmt,*nums))
        def integer(m):data('i',m)
        def points(group):
            integer(len(group))
            for item in group:data('f'*len(item),*item)
        data('4sii',b'V677',i,1089)
        write_arr(f,np.rint(z*100).astype('<i2'));write_arr(f,c);write_arr(f,p);write_arr(f,chart)
        points(SITES[i]);points(PADS[i][0]+PADS[i][1]);points(PLOTS[i]);points([] if i else BRIDGES);points(trees);points(list(anchors(i)));points(SERVICES[i])
        texture=influence(i,prof);integer(len(texture));f.write(texture)
        info('terrain and markings',f.tell(),'in',time.time()-start)
        del prof,q,texture
        def chunk(pos,step,mode,shape,fine,mid,far,physics,span):
            # Keep compact runs for every occupied 25 cm tile. Only touched tiles
            # materialise in Unity, including roadside props outside control areas.
            data('iffff5i',mode,*pos,step,len(fine),len(mid),len(far),len(physics),len(span))
            for a in [fine,mid,far,physics,span]:write_arr(f,a)
        count=np.zeros(6,np.int64)
        count+=cubes(g,origin,.25,0,chunk)
        del g
        g=np.load(log/f'roof{i}.npy',mmap_mode='c')
        landmark(g,(-320,24,-256),.5,i)
        count+=cubes(g,(-320,24,-256),.5,1,chunk)
        del g
        g=np.load(log/f'far{i}.npy',mmap_mode='c')
        count+=cubes(g,(-544,-8,-544),1,2,chunk)
        integer(-1)
        integer(len(shoulders));write_arr(f,shoulders)
        info(K,'bytes',f.tell(),'totals',count,'time',round(time.time()-start,1))
    from Setbacks67 import finish
    finish(pending,i)
    pending.replace(out/K)
    gc.collect()
if __name__=='__main__':
    for i in [0,1]:
        if str(i) in sys.argv or 'both' in sys.argv:pack(i)
