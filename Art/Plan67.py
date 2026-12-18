"""Grading, roads, piers and retained cover. All local X,Z use the same transform as Atlas67."""
from Mesh67 import *
from PIL import ImageDraw
from Atlas67 import out as sheets
blueprints=json.loads(sheets.read_text(encoding="utf-8"))["regions"]
groups=[[b['conquest'],b['breakthrough']] for b in blueprints]
# Keep Wake's original V677 wire layout. Runtime adds A/F by reusing
# the existing breakthrough placement groups, without rebaking terrain.
if len(groups[0][0]['points'])==7:
    old=groups[0][0]
    groups[0][0]=dict(old,points=[v for v in old['points'] if v['source'] not in (1,6)])

def xy(r):return r['x'],r['z']
SITES=[[xy(v) for v in m[0]["points"]+m[0]["headquarters"]] for m in groups]
def wreck_spawns():
    # Keep the five original horizontal coordinates despite the lower coastline of the voxel terrain.
    row=next(p for p in groups[0][0]["points"] if p['source']==7)
    return list(zip(row["spawns"][::2],row["spawns"][1::2]))
# Four short walkways inside the hull feed the 2 m navigation lattice.
# Keep the sides and all geometry above door height.
WRECK_LANES=[(12,10,1.53,5.21),(15,6,4.27,1.61),(22,9,1.65,2.38),(16,-1,1.56,5.64)]
# Two open ramps give both sides an unbroken swimming approach, also used in the third sector.
WRECK_RAMPS=[(36,16,1),(18,-4,-1)]
def flags(i):
    for k,m in enumerate(groups[i]):
        for n,r in enumerate(m["points"]):yield n+32*k,r
def bases(i):
    for m in groups[i]:
        for p in m["headquarters"]:yield xy(p)
def approaches(i):
    for _,r in flags(i):
        e=r['entries']
        yield e[0],e[1]
        yield e[2],e[3]
PADS=[
 [[(-99,201),(-99,192),(-117,183),(-132,101),(-52,157),(-26,157),(-101,175),(-3,218),(-124,217),(-61,103)],
  [(-239,-19),(-248,-19),(-267,-31),(-199,5),(-203,-39),(-181,-39),(-224,-39),(-167,-45),(-257,-19),(-165,13)]],
 [[(-222,-116),(-232,-126),(-253,-125),(-233,-152),(-157,-64),(-192,-90),(-166,-76),(-105,-36),(-210,-130),(-130,-63)],
  [(271,86),(283,87),(284,107),(273,78),(209,82),(234,86),(252,92),(199,97),(286,70),(216,92)]]
]
# X, Z, yaw, owner. 2 is shared. 3/4 are conquest HQ, 5/6 are breakthrough HQ.
SERVICES=[
 [(-74,202,90,3),(-222,-12,0,4),(-119,210,90,5),(-262,-28,0,6),
  (82,147,0,2),(238,37,-90,2),(187,-143,0,2),(-69,-129,0,2),(-204,-21,180,2)],
 [(-248,-148,15,3),(270,95,0,4),(-223,-138,15,5),(159,212,180,6),
  (-97,-18,-40,2),(-24,74,180,2),(74,-18,0,2),(206,106,180,2)]]
PLOTS=[[(-121,159,2),(160,122,2),(190,-90,3),(-108,-96,2)],
       [(-143,-25,3),(-12,87,2),(154,6,2),(262,115,3)]]
# Each parent has four independent spans. Low northern spans remain a bypass.
BRIDGES=[(1,39.4,156.15,5.646,9.25,4),(-10,22,215,-1.34,7.15,4),
         (43,83,215,-1.34,7.15,4),(-154,-118,-48,2.4,8.,4),(85,125,32,.37,7.45,4)]
# Voxel-scale roads adapt to the measured shorelines. Separate motor and foot lanes.
ROUTES=[
 [(5.15,[(-129,215,.27),(-100,211,.45),(-95,198,.65),(-93,174,.22),(-89,156,.37),(-62,156,.8),(-34,156,3.54),(-13,156.15,5.53),(0,156.15,5.55),(41,156.15,5.56),(62,156,3.04),(88,157,-.1),(122,160,-1.08),(157,161,-.75),(185,145,.9),(199,110,.07),(213,77,2.02),(231,30,4.7),(233,-10,5.27),(212,-26,5.24),(205,-61,5.18),(213,-113,5.14),(220,-157,5.14),(203,-182,2.6),(185,-200,.56),(166,-197,.13),(148,-190,.43),(117,-181,3.22),(87,-181,2.76),(63,-184,.19),(35,-185,-1.31),(17,-179,-.48),(-24,-159,1.35),(-60,-133,-.46),(-92,-107,.58),(-112,-87,1.22),(-115,-63,2.09),(-118,-48,2.34),(-154,-48,2.34),(-169,-41,2.61),(-192,-39,1.4),(-216,-39,.12),(-243,-35,-.73),(-243,-18,-1),(-231,-9,-.85)]),
 (4.38,[(-109,214,.77),(-71,217,1.12),(-28,215,-.85),(-10,215,-1.41),(83,215,-1.41),(105,216,-.53),(125,207,-.77),(144,189,-.89),(156,161,-.75)]),
 (3.9,[(-94,192,.53),(-74,190,.87),(-53,186,.81),(-25,173,2.43),(-9,156,5.54)]),
 (4.2,[(-95,174,.22),(-111,161,-1.2),(-101,144,-.88),(-88,130,-1.41),(-59,141,-.19),(-43,156,2.81)]),
 (4.24,[(83,215,-1.4),(100,181,-.68),(103,157,-.61),(120,139,-1.61),(142,141,-.56),(170,159,-.13)]),
 (4.3,[(122,160,-1.03),(142,185,-.83),(177,207,-1.4),(186,170,-.17),(185,145,.9)]),
 (5.38,[(198,110,.07),(186,77,.49),(186,30,1.75),(184,0,2.22),(208,-20,5.19),(235,-30,5.24),(252,-49,5.21),(252,-139,5.10),(221,-157,5.15)]),
 (4.22,[(184,0,2.22),(165,-21,.64),(176,-69,4.7),(194,-78,5.17),(213,-113,5.14)]),
 (4.33,[(15,4,-.74),(42,5,-.87),(66,23,-.81),(85,32,.29),(125,32,.29),(152,44,.09),(186,59,.66)]),
 (4.91,[(-112,-87,1.22),(-146,-79,-.08),(-171,-87,-.08),(-148,-112,-.11),(-106,-119,.29),(-63,-118,-.58),(6,-118,-1.7),(104,-118,-1.98),(154,-113,-.77),(211,-133,5.18)]),
 (4.18,[(22,-118,-1.71),(3,-158,.78),(17,-179,-.48),(24,-199,-1.73),(48,-207,-.63),(87,-181,2.76)]),
 (4.4,[(147,-190,.5),(155,-209,-.36),(186,-213,-.61),(203,-182,2.6)]),
 (4.7,[(-284,-22,-.81),(-255,-32,-.79),(-243,-35,-.73),(-219,-17,-.87),(-231,-9,-.85)])],
 [(10.5,[(-266,-171,.15),(-241,-141,.13),(-199,-94,.18),(-166,-60,.11),(-126,-7,.29),(-71,24,.09),(-43,39,.045),(-9,53,.02),(26,65,-.08),(57,71,-.04),(94,79,.0),(127,85,-.02),(164,86,-.02),(208,86,-.02),(299,86,-.02)]),
  (6.2,[(-151,-53,.0),(-91,-16,.08),(-52,9,.13),(-13,29,.08),(29,47,-.78),(42,57,-.62)]),
  (5.9,[(-78,203,5.35),(-27,166,5.12),(6,142,2.2),(28,118,-.2),(48,97,-.07),(61,79,-.04)]),
  (6,[(-95,-145,.03),(-64,-84,.18),(-46,-46,.0),(10,-30,.16),(30,9,-.01),(25,42,.16)]),
  (5.4,[(30,6,0),(51,5,.02),(96,9,-.02),(124,14,-.02),(147,19,.02),(154,29,.01),(154,51,-.02),(154,86,-.02)]),
  (5.2,[(193,86,-.02),(193,38,-.03),(197,22,.0),(211,12,.0),(244,13,.0),(267,24,.0),(271,48,.0),(271,86,-.02)]),
  (5.4,[(193,86,-.02),(195,138,.04),(184,161,.63),(147,182,5.6),(113,183,6.6),(94,164,5.75),(64,135,2.2),(49,94,.12)]),
  (5.4,[(-201,-102,.18),(-145,-116,.05),(-95,-145,.03),(-59,-157,.22),(-8,-158,6.1),(27,-156,5.72),(48,-144,1.92),(53,-102,0),(50,-61,.05),(98,-44,.03),(110,-17,.02),(124,14,-.02)]),
  (5.2,[(-145,-116,.05),(-101,-80,.07),(-64,-84,.18),(-7,-77,.07),(23,-58,.07),(50,-61,.05)]),
  (5.3,[(-126,-7,.29),(-150,41,2.84),(-112,81,4.8),(-74,84,2.86),(-37,87,2.7),(-10,97,.36),(28,118,-.2)]),
  (4.94,[(95,-43,.05),(156,-80,.0),(203,-53,.06),(193,38,-.03)]),
  (5.18,[(94,164,5.75),(124,152,6.25),(147,146,5.61),(184,161,.63),(165,218,.08)]),
  (4.1,[(39,34,0),(33,49,-4.27),(33,65,-4.27),(36,86,-.74),(23,106,-.09)])]
]
def rect(x,z,a,b,w,d):
    return np.maximum(np.abs(x-a)-w,np.abs(z-b)-d)
def localmask(v,b,soft=2.5):
    t=np.clip((v-b)/soft,0,1)
    return 1-t*t*(3-2*t)
def fixed(alt,ref,weight):
    alt[:]=alt+(ref-alt)*weight

def road(x,z,i):
    # Work locally at both metre and decal resolutions. Each segment visits a narrow strip.
    dims=np.broadcast_shapes(x.shape,z.shape)
    best=np.full(dims,1e4,dtype=np.float32)
    dist=best.copy();along=best.copy();across=best.copy();goal=best.copy();number=np.full(dims,-1,np.int16)
    def span(q,a,b,w):
        return slice(int(np.searchsorted(q,min(a,b)-w-7)),int(np.searchsorted(q,max(a,b)+w+7)))
    for n,(w,points) in enumerate(ROUTES[i]):
        offset=0.
        for (a,b,y0),(u,v,y1) in zip(points,points[1:]):
            dx=u-a; dz=v-b
            s=np.hypot(dx,dz)
            sl=span(x.reshape(-1),a,u,w);sk=span(z.reshape(-1),b,v,w)
            tag=(sl,sk) if x.shape[0]>1 else (sk,sl)
            offset0=offset;offset+=s
            if best[tag].size==0:continue
            xx=x[sl,:] if x.shape[0]>1 else x[:,sl]
            zz=z[sk,:] if z.shape[0]>1 else z[:,sk]
            t=np.clip(((xx-a)*dx+(zz-b)*dz)/(s*s),0,1)
            r=np.hypot(xx-a-dx*t,zz-b-dz*t)
            chosen=(r-w<best[tag])
            best[tag][chosen]=r[chosen]-w
            dist[tag][chosen]=r[chosen];across[tag][chosen]=(((zz-b)*dx-(xx-a)*dz)/s)[chosen]
            along[tag][chosen]=offset0+t[chosen]*s;goal[tag][chosen]=y0+t[chosen]*(y1-y0);number[tag][chosen]=n
    return best,dist,across,along,goal,number

def lane_dist(i,x,z):
    result=999
    for w,points in ROUTES[i]:
        for (a,b,y0),(u,v,y1) in zip(points,points[1:]):
            dx=u-a;dz=v-b
            s=max(0,min(1,((x-a)*dx+(z-b)*dz)/(dx*dx+dz*dz)))
            result=min(result,math.hypot(x-a-dx*s,z-b-dz*s)-min(w,4))
    return result
from functools import lru_cache
@lru_cache(maxsize=2)
def layout(i):
    allanchors=[]
    for mode in [0,1]:
        busy=[]
        for t in range(2):
            for j,(x,z) in enumerate(PADS[i][t]):
                if j!=8:busy.append((x,z,9 if j==2 else 4,9 if j==2 else 3.2))
        if not i:
            # Keep the orange motor pool exit clear, particularly beside the last breakthrough flag.
            busy.append((-230,-19,10.5,2.1))
            # Leave capsule space around all five marked spawn points on the wreck.
            busy+=[(x,z,1.10,1.10) for x,z in wreck_spawns()]
        busy+=[(x,z,7.7,7.7) for x,z,_ in PLOTS[i]]
        busy+=[(x,z,2.7,2.7) for x,z,_,_ in SERVICES[i]]
        busy+=[(x,z,2.7,2.7) for x,z in approaches(i)]
        busy+=[(x,z,4.27,4.27) for x,z in bases(i)]
        for k,r in flags(i):
            if k//32==mode:busy.append((r['x'],r['z'],2.78,2.78))
        for k,r in flags(i):
            if k//32!=mode:continue
            a,b=xy(r)
            slots=[]
            for j in range(4):
                opts=[]
                for l in range(20):
                    theta=math.pi*2*l/20+((k%3)-1)*.07
                    for rad in ([9.4,11.8,14.4] if not j else [6.8,8.4,10.6,13.2]):
                        u=math.sin(theta);v=math.cos(theta)
                        x=a+rad*u;z=b+rad*v
                        kind=(3 if abs(u)>abs(v) else 1)+(1 if j==3 else 0) if j else 0
                        w,d=(3.16,2.84) if not j else (2.37,1.43) if kind<3 else (1.43,2.37)
                        gap=min(max(abs(x-bx)-w-w0,abs(z-bz)-d-d0) for bx,bz,w0,d0 in busy)
                        if gap<.26:continue
                        dist=lane_dist(i,x,z)
                        arc=min([1-(u*ux+v*uz) for ux,uz in slots] or [1])
                        score=min(2.84,dist)*1.58+min(1.7,gap)+arc*5.31-rad*.536
                        if x>296 or z>235 or z< -235:score-=36
                        if (not i and k==35 and z<133) or (i and abs(a-33)<2 and z>62):score-=4
                        if i==1 and k in (2,34):
                            # Keep the cover at the sides of the drain. The roof and the two ramps stay clear.
                            if j==0:score-=35*math.hypot(x-25,z-64.8)
                            elif abs(x-33)<4.2:score-=14
                        opts.append((score,(x,z,kind,k,w,d),(u,v)))
                if not opts:raise ValueError((i,mode,k,j))
                score,record,uv=max(opts)
                slots.append(uv);allanchors.append(record);busy.append((*record[:2],*record[-2:]))
    return allanchors
def anchors(i):return iter(layout(i))

def goalheight(i,k,x,z,data):
    if i==0:
        if x< -218:return -.87
        if abs(x-25)<4 and z>0:return -.85
        if abs(x+65)<4 and z>180:return 1.05
        if z>128 and z<145 and x>0:return -1.51
        return float(np.clip(data,-1.89,5.25))
    if abs(x-33)<2 and abs(z-59)<2:return -4.54
    if z>138:return 6.43
    if x<10 and z<-145:return 6.03
    if x<0 and z>75:return 2.92
    return max(.06,min(5.,data))

def adapt(i,z,c):
    margin=np.arange(-544,545,dtype=np.float32)
    xx=margin[None,:];zz=margin[:,None]
    x=xx[:,204:885];d=zz[268:821,:]
    gap,r,side,along,target,num=road(x,d,i)
    ref=z[268:821,204:885]
    w=localmask(gap,-.6,4.6)
    if not i:
        for a,b,v,y,wide,n in BRIDGES:
            bank=(x>a+.75)&(x<b-.75)
            w*=1-bank*localmask(np.abs(d-v),wide*.5+4.0,2.25)
            fixed(ref,np.minimum(ref,-5.62),localmask(rect(x,d,(a+b)*.5,v,(b-a)*.5-2.4,wide*.6),0.,2))
        tidal=localmask(np.abs(x-19),5.41,6.32)*localmask(abs(d-157),41,5.1)
        fixed(ref,np.minimum(ref,-5.94),tidal)
    fixed(ref,target,w)
    if not i:
        for a,b,v,y,wide,n in BRIDGES:
            for end in [a,b]:
                fixed(ref,y-.095,localmask(rect(x,d,end,v,1,wide*.5),0,2.21))
        fixed(ref,-1.43,localmask(rect(x,d,32.5,215,10,5.5),0,4))
        fixed(ref,-.905,localmask(rect(x,d,-230,-10,17,15),0,3.8))
        fixed(ref,-.938,localmask(rect(x,d,24,5,21,10),0,3.5))
    else:
        # The central underground objective is reached via shallow opposing ramps.
        fixed(ref,-4.54,localmask(rect(x,d,33,59.42,12,10),0,13))
    patch=np.zeros_like(z,np.uint8)
    patch[268:821,204:885]=np.where((gap<0)&((ref>WATER+.41)|(i==1)),1,0)
    def grade(a,b,xz,zs,level=None,soft=3.6):
        target=float(z[round(b)+544,round(a)+544]) if level is None else level
        h=rect(x,d,a,b,xz,zs)
        fixed(ref,target,localmask(h,0,soft))
    for a,b in bases(i):grade(a,b,7,7,None if i else max(-1.26,float(z[round(b)+544,round(a)+544])))
    for t,pads in enumerate(PADS[i]):
        for k,(a,b) in enumerate(pads):
            if k==8 or (not i and k in [3,9]):continue
            radius=8.7 if k==2 else 3.6
            grade(a,b,radius,radius,max(-1.57,float(z[round(b)+544,round(a)+544])))
    for a,b,h in PLOTS[i]:grade(a,b,7.45,7.45,max(-1.7,float(z[round(b)+544,round(a)+544])))
    for a,b,_,_ in SERVICES[i]:grade(a,b,2.51,2.51,max(-1.66,float(z[round(b)+544,round(a)+544])))
    for a,b in approaches(i):
        if float(z[round(b)+544,round(a)+544])<WATER and not i:grade(a,b,4,4,-1.82)
    levels={}
    for k,r in flags(i):
        a,b=xy(r);level=goalheight(i,k,a,b,z[round(b)+544,round(a)+544])
        levels[k]=level
        grade(a,b,6.2,6.2,level,4)
    for a,b,tag,k,u,v in anchors(i):
        base=levels[k]
        source=z[round(b)+544,round(a)+544]
        level=base+np.clip(source-base,-.39,.39)
        fixed(ref,level,localmask(rect(x,d,a,b,u+.31,v+.31),0,2.84))
    for a,b in bases(i):
        if not i and a< -200:grade(a,b,4.9,4.9,-.866)
    if not i:
        for a,b,w,dz in WRECK_LANES:grade(a,b,w,dz,-.952,1.48)
        for ax,az,sign in WRECK_RAMPS:
            t=(d-az)*sign
            level=-.96-.32*np.maximum(0,t)
            mask=localmask(rect(x,d,ax,az+sign*3.35,2.38,8.31),0,1.71)
            fixed(ref,level,mask)
        for a,b in wreck_spawns():
            # Blend a landing into the shoreline and leave the ship's silhouette intact.
            grade(a,b,1.81,1.89,-.974,2.52)
    if i:
        # Two rope landings clear both parapets with an uninterrupted lower walkway.
        spine=rect(x,d,33,64,6.6,15.95)
        fixed(ref,-4.54,localmask(spine,0,9.54))
        # Restore a level footing under each exterior hoist.
        for a,b in [(-56,-85),(-12,-53),(-67,84),(-58,61),(103,7),(138,13),(94,-23),(96,158),(134,122),(14,27)]:
            grade(a,b,1.52,1.5,float(z[b+544,a+544]),2.04)
    # Distinct hand-graded palettes retain the source brightness and albedo variation.
    R=c[...,0].astype('float32');G=c[...,1].astype('float32');B=c[...,2].astype('float32')
    l=(R+2*G+B)*.25
    rng=np.random.default_rng(6768+i)
    broad=ndi.gaussian_filter(rng.normal(size=R.shape).astype('float32'),4)*7
    seed=rng.random(R.shape,dtype=np.float32)
    if i:
        earth=np.array([181,162,136])+((l-149)*1.31+5*broad+7*seed)[...,None]
        mask=np.clip((G-R+7.)*.233,0,1)
        street=np.array([70,75,82])
    else:
        color=np.clip((z+2.85)*1.3+.075*(142-l)+.51*broad,0,1)
        mask=np.clip((G-R+3)*.233+.34*broad+.04*(130-l),.0,.90)*color
        earth=(np.array([220,200,158])*(1.-color[...,None])+np.array([149,133,96])*color[...,None])+((l-136)*.82+13*broad+12*seed)[...,None]
        street=np.array([105,103,92])
    green=np.array([100,127,64])+((l-128)*.51+23*broad+21*(seed-.5))[...,None]
    color=(1-mask[...,None])*earth+mask[...,None]*green
    pave=street+(.75*(l-145)+4*broad+9*seed)[...,None]
    color[patch==1]=pave[patch==1]
    color[(z<WATER)&(i==0)]=[94,141,129]
    return np.clip(color,18,247).astype('uint8'),patch

@njit(cache=True)
def clear(g,height,q):
    for x in range(g.shape[0]):
        for z in range(g.shape[2]):
            if q[x,z]<.02:continue
            hi=min(128,int((height[x,z]+q[x,z]+8.125)*4))
            for y in range(hi):g[x,y,z]=0

def clean(i,g,z):
    heights=floor_at(z)
    clear_floor(g,heights)
    x=np.arange(2560,dtype=np.float32)[:,None]*.25-319.875
    d=np.arange(2048,dtype=np.float32)[None,:]*.25-255.875
    gap,r,side,along,target,num=road(x,d,i)
    q=np.where(gap<-.55,.77,0.).astype(np.float32)
    q[(r<3.51)|((gap<-2)&(num==0)&(i==1))]=4.8
    if not i:
        for a,b,v,y,wide,n in BRIDGES:
            q[rect(x,d,(a+b)*.5,v,(b-a)*.5+.2,wide*.5+1.81)<0]=18
        q[(abs(x-19)<6.1)&(abs(d-157)<40)]=9.4
        for a,b in [(-132,101),(-61,103),(-199,5),(-165,13)]:
            q[rect(x,d,a,b,9,7)<0]=7
    else:
        perp=(d-66.18)*.9781476-(x-33)*.2079117
        roadx=(x-33)*.9781476+(d-66.18)*.2079117
        q[(abs(perp)<10.93)&(abs(roadx)<30.61)]=6.46
        q[rect(x,d,33,59.42,12,10)<0]=6.1
        q[rect(x,d,33,60,4.14,24)<0]=5.16
        q[rect(x,d,33,65,7,17.1)<0]=6.46
        # Original game-scale geometric openings are not wide enough for a controller
        # capsule after voxelisation. Clear a service well through the hall and two rope lanes.
        q[rect(x,d,94,-23,1.91,1.8)<0]=26.5
        for a,b in [(-56,-85),(-12,-53),(-67,84),(-58,61),(103,7),(138,13),(96,158),(134,122),(14,27)]:
            q[rect(x,d,a,b,1.52,1.46)<0]=34
    def box(a,b,xz,zs,h):
        u=round((a+320)*4);v=round((b+256)*4)
        width=math.ceil(4*xz);height=math.ceil(4*zs)
        zone=q[max(0,u-width):u+width,max(0,v-height):v+height]
        np.maximum(zone,h,out=zone)
    for k,r in flags(i):box(*xy(r),6.36,6.36,5.6)
    if not i:
        for a,b,w,dz in WRECK_LANES:box(a,b,w,dz,2.78)
        for ax,az,sign in WRECK_RAMPS:
            box(ax,az+sign*4,2.75,10,5.22)
            box(ax,az+sign*14,2.52,4.27,4.1)
        for a,b in wreck_spawns():box(a,b,1.83,1.92,2.91)
    for a,b in bases(i):box(a,b,7.88,7.88,6.7)
    for a,b in approaches(i):box(a,b,3.83,3.83,4.87)
    for pads in PADS[i]:
        for k,(a,b) in enumerate(pads):
            if k==8:continue
            box(a,b,9 if k==2 else 5.65,9 if k==2 else 4.65,27 if k==2 else 5)
    if not i:box(-230,-19,10.5,2.1,4.4)
    for a,b,_,_ in SERVICES[i]:box(a,b,3.7,3.7,6)
    for a,b,h in PLOTS[i]:box(a,b,7.62,7.62,32)
    for a,b,tag,k,u,v in anchors(i):
        box(a,b,u+.54,v+.55,11.43 if not tag else 4.77)
    clear(g,heights,q)
    return q
def plants(i,z,prof,q):
    scene=Scene(i);pr=project(scene);zero,M=axes(i)
    rng=np.random.default_rng(970+i);found=[];taken=set()
    for j,(lo,hi,k) in pr.items():
        if k!='green':continue
        name,key,layer,bounds,m,slots=scene.rows[j]
        p=(np.array(m)[:3,3]-zero)@M
        x,y,d=p;h=hi[1]-lo[1]
        if abs(x)>392 or abs(d)>315 or h<.37 or 'leaves' in name or 'roots' in name:continue
        tree=name.startswith('tr_')
        if tree and 'palm' in name and h>4.8:kind=0 if not i else 1
        elif tree and 'cypress' in name:kind=2
        elif tree and 'banana' not in name and h>4.57:kind=3
        elif 'boxwoodwall' in name:kind=5
        elif 'banana' in name or 'palm' in name:kind=4
        elif 'flower' in name or 'bougainvillea' in name:kind=7
        else:kind=6
        if not tree and (abs(x)>320 or abs(d)>256):continue
        u=int((x+320)*4);v=int((d+256)*4)
        floor=z[round(d)+544,round(x)+544]
        lift=0.
        if floor<WATER+.09:continue
        if 0<=u<2560 and 0<=v<2048:
            if q[u,v]>.5:continue
            if prof[v,u,1]>1:
                if y-floor<1.46 and prof[v,u,1]>6:continue
                if y-floor>2 and not tree:continue
                lift=min(max(y-floor,0),prof[v,u,1]*.25)
        if abs(y-floor)>3.92:continue
        key=(round(x),round(d),kind)
        if key in taken:continue
        taken.add(key)
        scale=np.clip(h/[11.,13.,8.,9.,2.15,1.3,1.46,1.13][kind],.48,1.66)
        angle=rng.random()*360 if kind!=5 else math.degrees(math.atan2(float(m[1][0]),float(m[0][0])))*-1+frame(i)[3]
        found.append((kind,x,d,angle,scale,lift))
    info('botany',i,len(found),Counter(b[0] for b in found))
    return found

