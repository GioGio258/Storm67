"""67风云 · Turn user-supplied Blender geometry into sparse, material-indexed play tiles.
Run after ReadScenery.py. numpy / numba / Pillow / scipy, no network or other projects."""
from Fields67 import *
import struct,gzip,gc
from scipy import ndimage as ndi

# local x = east along the selected street. local z is north across its width, y is up.
def frame(i):
    return [(192.,-155.,101.0018,0.),(-79.,-177.82337649,49.86,45.)][i]
def factor(i):return .75 if i==0 else 1.
def axes(i):
    x,y,z,yaw=frame(i);a=math.radians(yaw);cs=math.cos(a);sn=math.sin(a)
    M=np.array([[cs,0,-sn],[sn,0,cs],[0,1,0]],np.float32)
    M[:,[0,2]]*=factor(i)
    return np.array([x,y,z],np.float32),M
def bounds(i,radius):
    x,y,z,a=frame(i);rh=radius*(1 if i==0 else 1.415)/factor(i)
    return x-rh,y-rh,x+rh,y+rh
def info(*s):print('CUBE',*s,flush=True)
def write_arr(f,a):f.write(np.ascontiguousarray(a).tobytes())

# Material ID in the top four bits. Remaining 12 bits address the tonal palette.
# 1 foliage, 2 glass, 3 plaster, 4 timber, 5 concrete, 6 frame, 7 steel, 8 stone,
# 9 tile, 10 road, 11 compact rubble, 12 sign, 13 amber glazing, 14 painted metal, 15 tile light.
def treatment(name):
    if re.search('rock|mudridge|dirtpile|earthmound|cliff|rubble|debrispile|sandbag|hesco',name):return 1
    if re.search('lowrise|bunker|shelter|hangar|warehouse|garage|construction|concreteharbor|retainingwall|foundation',name):return 2
    if re.search('hotelwall|hotel_|cosmofac|metropolitan_facade|cosmo_|euu_commercial|olympus_core',name):return 3
    if re.search('trafficlight|lightbulb|fence|lamp|streetlight',name):return 4
    if re.search('sidewalk|terrace|groundplate|tilefloor|curb',name):return 5
    return 0
def matter(src):
    if 'radardome' in src:return 13
    if re.search('billboard|casinosign|neon|screen_|videowall|lightstrip|striplight|trafficlight|lightbulb|ledwall|display',src):return 12
    if re.search('window|glass|skylight|storefront',src):return 2
    if re.search('sandbag|fabric|curtain|parasol|awning|tarp|flag|cardboard|cushion|mattress|plaster|paper',src):return 3
    if re.search('wood|crate|pallet|plank|bench|chair|boardwalk|shelf|table|sofa|counter|bamboo',src):return 4
    if re.search('container|locker|truck|bus_|sedan|van_|barrel|garbage|dumpster|booth|kiosk|bollard|painted|pickup|generator|boxmetal|shipping|trailer|car_|mil_.*car',src):return 14
    if re.search('railing|barrierpipe|conduit|cable|handrail|scaffold|corrugated|trim|post|vent|light|fence|beam|ladder|metal|wire|antenna|rod_|pipe|doorframe|chain|crane|ind_|steel',src):return 7
    if re.search('pillar|structur|frame|column|pier|bunker|foundation',src):return 6
    if re.search('marble|rock|cliff|stone',src):return 8
    if re.search('sidewalk|terrace|floor|stairs|carpet|pavement|tile',src):return 9
    if 'asphalt' in src:return 10
    if re.search('debris|rubble|junk|wreck|trash',src):return 8
    return 5
def tag(name):
    if re.search(r'^tr_|^bs_|^gr_|^vtr_|^pb_com_tree|^trunk',name):return 'green'
    if re.search('facadedecal|decalssmall|decaldirt|projector|waterdecal|papertrash',name):return 'skip'
    if re.search(r'(?:^fx_|^fxm|^cableset|_occluder|^decal|_proxy|_invisible|_nocollision|_smoke|reflectioncapture|particle|_collision_|_damagestate|^plane_|^ob_|_chunk|fx_ribbon|_shadowonly|^lfx_com_fluorescent|^lfx_com_lobbyceiling|birdflock|^ms_|^imm_|_screenplane|_glint|_sprite|^fxp_|shellcasing|_pickup_|_splat)',name):return 'skip'
    if 'bridgewoodbody' in name or 'bridgewoodrail' in name:return 'deck'
    if re.search(r'lfx_|nobrk_.*light',name) and not re.search('billboard|screen|neon|crown',name):return 'skip'
    return 'mesh'

def atlas(scene):
    tex=np.full((len(scene.d['images'])+1,64,64,3),139,dtype=np.uint8)
    used=0
    for i,(_,entry) in enumerate(scene.d['images']):
        if entry[2]>5000000:continue
        pix=scene.pixels(i)
        if pix.shape[0]<=1024 and pix.shape[1]<=1024:
            h,w=pix.shape[:2]
            if h%64==0 and w%64==0:
                tex[i+1]=np.rint(pix.reshape(64,h//64,64,w//64,3).mean(axis=(1,3))).astype('uint8')[::-1]
            else:tex[i+1]=pix[(np.arange(64)[:,None]*h//64),(np.arange(64)[None,:]*w//64)][::-1]
            used+=1
        del scene.textures[i]
    info('colour samples',used)
    return tex

# Shading keeps the broad colour and value changes of the packed maps. Quantisation
# gives the walls the same discrete swatches as the Blender kit, with only a few tones per face.
@njit(cache=True)
def packed(red,green,blue,m,seed,ix,iy,iz,city,skin,xz,height,other):
    r=float(red);g=float(green);b=float(blue)
    y=.28*r+.56*g+.16*b
    if skin==3 and height>3.32 and m!=12:
        # Distinguish mullions, floor bands and glass fields on tiled hotel facades.
        u=(xz+other*.068)%3.86
        t=(height+.4)%3.83
        if .44<t<3.12 and .42<u<3.61 and y<175:m=2
    if skin==4 and m==12:m=7
    if m==13:
        r,g,b=211+y*.128,216+y*.124,210+y*.123
    elif m==12:
        code=(seed//19)%6
        if code==0:r,g,b=19,216,216
        elif code==1:r,g,b=255,158,46
        elif code==2:r,g,b=244,70,105
        elif code==3:r,g,b=255,214,124
        elif code==4:r,g,b=98,163,242
        else:r,g,b=201,106,237
        v=.46+.47*min(1.,y/145.)
        if y<41:v=.23
        r*=v;g*=v;b*=v
    elif m==2:
        if city and (math.floor(xz/3.86)*7+math.floor(height/3.83)*19+math.floor(other/4.2))%6==1:
            m=15;r,g,b=228,163,83
        else:
            t=math.floor(y/60.)
            r=27+t*12;g=66+t*18;b=86+t*21
    else:
        lum=max(29.,min(205.,17+y*.834))
        if m==8 or m==5 or m==9:
            lum=22+y*.805
        if m==7:lum=13+y*.707
        if m==14:lum=14+y*.80
        if skin==1:
            lum=35+.48*y+4*(seed%5)
        if skin==2:lum=27+.613*y+(seed%6)*3.3
        if skin==3:lum=35+.844*y+((seed//7)%3)*6
        if skin==5:lum=20+.839*y
        sat=1.43
        if m==5 or m==9:sat=1.12
        if city and (m==5 or m==6 or m==9 or m==8):
            r=lum*1.035+(r-y)*sat;g=lum*.986+(g-y)*sat;b=lum*.9+(b-y)*sat
        else:
            r=lum*.965+(r-y)*sat;g=lum+(g-y)*sat;b=lum*1.018+(b-y)*sat
        if skin==1:
            r=lum*1.105+(r-y)*.77;g=lum*.974+(g-y)*.753;b=lum*.794+(b-y)*.68
            if (seed%4)==1:r*=.897;g*=.915;b*=1.067
        elif skin==2:
            if height%4.5<.42:r*=.53;g*=.58;b*=.61
            elif (seed%5)==0:r*=.836;g*=.92;b*=.77
            elif (seed%3)==1:r*=.797;g*=.86;b*=.84
        elif skin==3:
            if (height+.4)%3.83<.45:r*=.686;g*=.625;b*=.57
            elif (seed//7)%4==2:r*=1.114;g*=.891;b*=.622
        elif skin==4:r*=.568;g*=.652;b*=.722
        if m==14 and max(r,g,b)-min(r,g,b)<37:
            k=seed%5
            if k==0:r*=1.34;g*=.72;b*=.44
            if k==1:r*=.55;g*=.955;b*=1.13
            if k==2:r*=1.285;g*=1.081;b*=.53
            if k==3:r*=.72;g*=.84;b*=.62
        if m==7:r*=.91;g*=.965;b*=1.019
        if m==4:r*=1.116;g*=.876;b*=.641
        if m==3 and seed%7==3:r*=1.23;g*=.696;b*=.44
    red4=max(1,min(15,int((r+8.5)/17)))
    green4=max(1,min(15,int((g+8.5)/17)))
    blue4=max(1,min(15,int((b+8.5)/17)))
    return (m<<12)|(red4<<8)|(green4<<4)|blue4

@njit(cache=True)
def stamp(grid,p,t,uv,s,slot,tex,m,seed,city,tight,skin,step,offset):
    writes=0
    n0,n1,n2=grid.shape
    for i in range(len(t)):
        ia,ib,ic=t[i]
        ax=p[ia,0];ay=p[ia,1];az=p[ia,2]
        ux=p[ib,0]-ax;uy=p[ib,1]-ay;uz=p[ib,2]-az
        vx=p[ic,0]-ax;vy=p[ic,1]-ay;vz=p[ic,2]-az
        nx=abs(uy*vz-uz*vy);ny=abs(uz*vx-ux*vz);nz=abs(ux*vy-uy*vx)
        if max(nx,ny,nz)<tight:continue
        if nx>=ny and nx>=nz:axis=0
        elif ny>=nz:axis=1
        else:axis=2
        u=(axis+1)%3;v=(axis+2)%3
        x=p[ia,u]-.5;y=p[ia,v]-.5
        a=p[ib,u]-p[ia,u];b=p[ib,v]-p[ia,v]
        d=p[ic,u]-p[ia,u];e=p[ic,v]-p[ia,v]
        det=a*e-b*d
        z=p[ia,axis];f=p[ib,axis]-z;g=p[ic,axis]-z
        xa=max(0,math.ceil(x+min(0.,a,d)));xb=min(grid.shape[u],math.floor(x+max(0.,a,d))+1)
        ya=max(0,math.ceil(y+min(0.,b,e)));yb=min(grid.shape[v],math.floor(y+max(0.,b,e))+1)
        if xa>=xb or ya>=yb:continue
        img=0
        if len(uv)>0 and s[i]>=0 and s[i]<len(slot):img=slot[s[i]]
        for j in range(ya,yb):
            for k in range(xa,xb):
                l=((k-x)*e-(j-y)*d)/det;h=((j-y)*a-(k-x)*b)/det
                w=1-l-h
                if min(w,l,h)<-.000001:continue
                level=math.floor(z+f*l+g*h)
                if level<0 or level>=grid.shape[axis]:continue
                if axis==0:ix,iy,iz=level,k,j
                elif axis==1:ix,iy,iz=j,level,k
                else:ix,iy,iz=k,j,level
                a0=grid[ix,iy,iz]
                if a0!=0 and (a0>>12)==12 and m!=12:continue
                red=131;green=127;blue=119
                if img>0:
                    tx=math.floor(64*(uv[i,0,0]*w+uv[i,1,0]*l+uv[i,2,0]*h))&63
                    ty=math.floor(64*(uv[i,0,1]*w+uv[i,1,1]*l+uv[i,2,1]*h))&63
                    red=tex[img,ty,tx,0];green=tex[img,ty,tx,1];blue=tex[img,ty,tx,2]
                wx=ix*step+offset[0];wz=iz*step+offset[2]
                grid[ix,iy,iz]=packed(red,green,blue,m,seed,ix,iy,iz,city,skin,wz if axis==0 else wx,iy*step+offset[1],wx if axis==0 else wz)
                writes+=1
    return writes

def project(scene):
    zero,axes0=axes(scene.index)
    vals={}
    for i,r in enumerate(scene.rows):
        name=r[0];b=np.asarray(r[3]);size=b[3:]-b[:3]
        if r[2].startswith('地形'):continue
        low=((np.array([b[:3],b[3:]])-zero)@axes0)
        centre=low.mean(0)
        dim=size@np.abs(axes0)
        vals[i]=centre-dim*.5,centre+dim*.5,tag(name)
    return vals

def raster(scene,pr,tex,step,offset,shape,clip=False):
    G=np.zeros(shape,np.uint16)
    corner=np.array(offset,np.float32);end=corner+np.array(shape)*step
    zero,M=axes(scene.index)
    n=0;ch=0;lit=0;tr=0
    for i,(lo,hi,kind) in pr.items():
        name=scene.rows[i][0]
        if kind!='mesh':continue
        if (hi<corner).any() or (lo>end).any() or max(hi-lo)<step*.91:continue
        if hi[1]<(-3.74 if not scene.index else -6.63):continue
        if clip and max(abs(lo[0]),abs(hi[0]))<319 and max(abs(lo[2]),abs(hi[2]))<255 and hi[1]<23.5:continue
        if step>=1 and (max(hi-lo)<4 or name.startswith(('lfx_','de_','com_trash'))):continue
        r=scene.rows[i];p,t,u,s=scene.local_mesh(r)
        p=((p-zero)@M-corner)/np.float32(step)
        ids=np.asarray([scene.d['materials'][m][1]+1 if m>=0 else 0 for m in r[5]],dtype=np.int32)
        m=matter(name)
        n+=1;tr+=len(t)
        count=stamp(G,p,t,u,s,ids,tex,m,i,scene.index,0.008 if step<.5 else .001,treatment(name),step,corner)
        if count>0:ch+=1;lit+=count
    info('step',step,'objects',n,ch,'triangles',tr,'samples',lit,'occupied',np.count_nonzero(G))
    return G
