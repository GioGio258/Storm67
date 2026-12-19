"""Repair existing V677 sectors against the two supplied Blender surveys.
Run after Cook67, Contours67 and Pack67. No packaged mesh or texture is copied.
"""
import argparse, io, sys, math, struct, re, json
from pathlib import Path
import numpy as np
from PIL import Image
from scipy import ndimage as ndi
from numba import njit
from Stamp67 import Scene, axes, project, raster, atlas, root, log
from Setbacks67 import encode, decode
from Contours67 import floor_at, profiling
from Mesh67 import clear_floor,quads,shrink,runs
from Bearing67 import foundations
from Bays67 import WAKE, STRIP, Bay
from NorthRoad67 import NorthRoad
sys.path.insert(0,str(root/'Production/PointRepairs'))
from Bake import Stock

N=1089
TIDE=root/'Assets/Resources/Tide'
LAB=log/'MapSurvey67'
LAB.mkdir(exist_ok=True,parents=True)

# Re-read assemblies, including facades without nearby flags. Dynamic vehicles,
# lamp sprites, live foliage, terrain and freestanding props keep their own systems.
STRUCTURE=re.compile(r'loadingcrane|_crane_|bunker|radar|lighthous|barrack|lowrise|commandpost|concreteharbor|hangar|warehouse|storag(e|esheet)|workshop|factory|servicebuilding|pillbox|hotel|retail|commercial|salon|restaurant|massagehouse|clubhouse|casino|_mall_|metropolitan|_facade|olympus|paradise|storefront|_lobby|pavilion|escala|stairs|stadium|_arch_|walkbridge|parkinggarage|_pillar|towerwater|_refinery|platform|floor|shelter|gazebo|elevator|balcony|_porch|canopy|roof|skylight|building|concretetunnel|_jetty|_pier|quay|_decking')
DOOR=re.compile(r'commercialinteriordoor|commercialstoredoors|storagegaragedoor|militarywarehousedoor|^ind_storagedoor_|bunkerdoor_0|residentialhouse_02_door|com_hoteldoor|doorglassslide|_clubhousedoor|_lvdoor_|_lobbyentrancedoor|_door_maintenance|_hotelentrancegrd|com_commandpost_01_door')
WINDOW=re.compile(r'windowslidingclosed|storagewindow|barrackwindow|servicebuildingwindow|hotel_01_window|drivethroughwindow|residentialwindow')
def survey(i):
 scene=Scene(i)
 projections=project(scene)
 origin,mat=axes(i)
 records={}
 doors=[]
 for j,(lower,upper,kind) in projections.items():
  r=scene.rows[j];n=r[0]
  if kind!='mesh' or lower[0]>320 or upper[0]<-320 or lower[2]>256 or upper[2]<-256 or lower[1]>24 or upper[1]<-5:continue
  if STRUCTURE.search(n):records[j]=(lower,upper,kind)
  if not DOOR.search(n) and not WINDOW.search(n):continue
  p=(scene.local_mesh(r)[0]-origin)@mat
  lo=p.min(0);hi=p.max(0)
  if hi[1]-lo[1]<1.08 or hi[1]>23.9:continue
  flat=p[:,[0,2]]
  # A rotating caliper aligned to the local modelling axes is more stable
  # than an axis-aligned world box on the two diagonal Vegas street grids.
  basis=(np.array(r[4])[:3,:3].T@mat)[:,[0,2]]
  options=[]
  for axis in basis:
   if np.linalg.norm(axis)<.01:continue
   u=axis/np.linalg.norm(axis);v=np.array([-u[1],u[0]])
   q=flat@np.stack([u,v]).T
   l,h=q.min(0),q.max(0)
   w,d=h-l
   if w>=d:options.append((w*d,w,d,u,v,(h+l)/2))
  if not options:continue
  _,w,d,u,v,centre=min(options,key=lambda a:a[0])
  x,z=u*centre[0]+v*centre[1]
  if abs(x)<312 and abs(z)<244 and .64<w<6.1 and d<1.45:
   doors.append((n,float(x),float(z),float(lo[1]),float(hi[1]),float(w),float(d),*map(float,u)))
 print('Survey',i,len(scene.rows),'objects',len(records),'structural meshes',len(doors),'openings',flush=True)
 (LAB/f'features{i}.json').write_text(json.dumps(doors),encoding='utf8')
 frame=raster(scene,records,atlas(scene),.25,(-320,-8,-256),(2560,128,2048))
 np.save(LAB/f'struct{i}.npy',frame)

def original(i,st):
 path=LAB/f'native{i}.npy'
 g=np.lib.format.open_memmap(path,mode='w+',shape=(2560,128,2048),dtype='<u2')
 for (kx,ky,kz),(off,n) in st.tiles.items():
  x,y,z=(kx+20)*64,ky*64,(kz+16)*64
  g[x:x+64,y:y+64,z:z+64]=decode(st.buf[off:off+n*6])
 g.flush()
 return g

def align_street_levels(h):
 # Fix isolated old summits *before* fitting lobby floors. Doing this on load
 # skipped entire groups when one cell had already been replaced by a sill.
 source=(root/'Assets/Scripts/GroundSpikeFix67.cs').read_text(encoding='utf8')
 patches=re.findall(r'new short\[\]\s*\{([^}]+)\}',source)
 if not patches:raise ValueError('No terrain corrections found')
 for patch in patches:
  cells=np.array([int(v) for v in re.findall(r'-?\d+',patch)]).reshape(-1,4)
  x,z,old,new=cells.T
  indices=(z+544,x+544)
  if np.array_equal(np.rint(h[indices]*100).astype(int),old):h[indices]=new*.01

def restore_terrain(i,st,records):
 h=st.floor.astype('f')*.01
 src=np.load(log/f'land{i}.npz')['z']
 road=st.road.copy()
 z,x=np.mgrid[-544:545,-544:545]
 erase=np.zeros_like(road,bool)
 if i==0:
  # Return the *complete* inlet between the cay and the headland to its
  # measured height. Keep the original approach to the airfield bridge.
  weight=np.clip(np.minimum.reduce([x+149.,-43.-x,155.-z,z-96.])/6.,0,1)
  h+=(src-h)*weight
  erase|=(x>=-149)&(x<=-43)&(z<=151)&(z>=96)
  # An old diagonal road cut across the east bay of the aircraft hangar.
  # Stop the painted spur at the hangar's walls, keeping the outer apron.
  erase|=(x>=213)&(x<=248)&(z>=-61)&(z<=-30)
  # The source puts a heavy foundation either side of the tank-farm
  # service ramp. Retain the plinths and overhead pipes, flatten the lip
  # of the ramp, taper its shoulders into the original two terraces.
  profile=np.interp(z,[-183,-182,-177,-175,-173],[-1.20,-1.13,1.33,1.72,1.72])
  blend=np.clip((4.0-abs(x-37))/1.6,0,1)*np.clip(np.minimum(z+184,-172-z),0,1)
  h+=blend*(profile-h)
  # The south approach used to pass through the 1A concrete structure.
  erase|=(x>=-76)&(x<=-48)&(z>=183)&(z<=214)
  inside=(x>=-74)&(x<=-49)&(z>=185)&(z<=218)
  h[inside]=np.minimum(h[inside],1.08)
  # Shoreline remains dry at the three surface entrances.
  for a,b in [(-66,189),(-69,215),(-54,200),(-66.5,185),(-69,217),(-50.5,200),(-80,202),(-84,202)]:
   t=np.clip((6-np.hypot(x-a,z-b))/3,0,1)
   h+=(1.23-h)*t
  # Contour the two side annexes up to the original platforms. Leave the
  # change in grade outside the walkable hall instead of through a doorway.
  for a,b,y in [(-79.84,201.56,1.23),(-71.04,169.36,4.98)]:
   t=np.clip((9.7-np.maximum(abs(x-a),abs(z-b)))/4.6,0,1)
   t=t*t*(3-2*t)
   h+=(y-h)*t
 else:
  align_street_levels(h)
  # Retire the shortcut across the hall in both modes.
  u=(x-108.4)*.984808+(z+19.92)*.173648
  v=(z+19.92)*.984808-(x-108.4)*.173648
  erase|=(abs(u)<43)&(abs(v)<29)
  h+=np.clip(np.minimum(46-abs(u),32-abs(v))/4,0,1)*(.08-h)
  # Secondary towers in the source use a raised terrain placeholder.
  # A level street-floor passage must reach the real pavement outside.
 for name,px,pz,angle,length,width,finish,style in records:
  a=math.radians(angle);c,s=math.cos(a),math.sin(a)
  r=round(.5*(length+width)+22)
  pad=np.s_[max(0,544+round(pz)-r):545+round(pz)+r,max(0,544+round(px)-r):545+round(px)+r]
  dx=x[pad]-px;dz=z[pad]-pz
  u=abs(dx*c+dz*s);v=abs(dz*c-dx*s)
  d=np.maximum(u-length/2,v-width/2)
  # Main walkways meet the ground across the entire cross-section, with
  # smooth transitions to unmodified ground at the ends of the aisles.
  exits=np.maximum(u-length/2-1.8,v-1.58)
  if width>=9.2:exits=np.minimum(exits,np.maximum(v-width/2-2.0,u-1.56))
  delta=(finish-.025)-h[pad]
  soft=np.clip(1.5+abs(delta)*1.85,1.7,13)
  t=np.maximum(np.clip(1-d/soft,0,1),np.clip(1-exits/soft,0,1))
  if not i:
   # Keep the island's exact shoreline. A marine loading dock has a real
   # foundation over its seaward edge; never turn a quay into a causeway.
   coast=np.clip((src[pad]+3.54)/1.8,0,1)
   t*=np.maximum(coast,(d<.05).astype('f'))
  h[pad]+=delta*t
  erase[pad]|=d<.38
 # Finish a continuous sill on the circulation axis. At the piers this
 # is a narrow pier apron above water, not terraforming the entire bank.
 for name,px,pz,angle,length,width,finish,style in records:
  a=math.radians(angle);c,s=math.cos(a),math.sin(a)
  dx=x-px;dz=z-pz
  u=abs(dx*c+dz*s);v=abs(dz*c-dx*s)
  d=np.maximum(u-length*.5-2.01,v-1.46)
  mask=d<0
  if name=='西港长仓':mask&=u<length*.5
  h[mask]=finish-.025
  if i:
   blend=(d>=0)&(d<1.96)&(h>finish+.17)
   h[blend]=np.minimum(h[blend],finish+np.square(d[blend])*1.02)
 if not i:
  # South 1B is an enclosed island even at the 1m tactical sampling rate.
  zone=(x>=-118)&(x<=-50)&(z>=105)&(z<=148)
  h[zone&(src<-3.54)]=src[zone&(src<-3.54)]
  # Test connectivity, not a straight line across a curved shoreline.
  labels,_=ndi.label(h>-3.81,np.ones((3,3)))
  island=labels[544+127,544-85]
  assert island and island!=labels[544+165,544-85], '1B still joins the headland'
 road[erase]=0
 return h,road,erase

@njit(cache=True)
def merge(g,ref,h,roads,reserved,i):
 changed=0
 for x in range(2560):
  px=x*.25-319.875
  for z in range(2048):
   pz=z*.25-255.875
   if reserved[x,z]:continue
   base=h[x,z]
   y0=max(0,int(math.floor((max(-4.32,base)+8.11)*4)))
   road=roads[x//4+224,z//4+288]
   # Clear the obsolete strip through the main radar, but retain the exterior
   # road and the approach to the bridge. The city drains are separate meshes.
   for y in range(y0,128):
    c=ref[x,y,z]
    if c==0 or g[x,y,z]:continue
    if road and y<y0+19:continue
    if y==y0 and y<127 and not ref[x,y+1,z]:continue
    g[x,y,z]=c
    changed+=1
 return changed
def protect(i,st):
 x=np.arange(2560,dtype='f')[:,None]*.25-319.875
 z=np.arange(2048,dtype='f')[None,:]*.25-255.875
 mask=np.zeros((2560,2048),bool)
 def box(a,b,w,d):
  mask[max(0,round((a-w+320)*4)):round((a+w+320)*4),max(0,round((b-d+256)*4)):round((b+d+256)*4)]=True
 if not i:
  for a,b,v,_,w,_ in st.groups[3]:box((a+b)/2,v,(b-a)/2+.24,w/2+1.25)
  box(24,5,22,13)
  box(-230,-8,13,12)
  box(127,137,8,7)
  box(19,160,6.1,43)
 else:
  box(33,60,19,18)
 for a,b in st.groups[1]:
  if not i and -92<a<-48 and 180<b<220:continue
  box(a,b,3.72,3.72)
 for a,b,_,_ in st.groups[6]:
  if not i and -90<a<-48 and 180<b<220:continue
  box(a,b,2.1,2.1)
 return mask

def dress_hall(b):
 # Only add interior skins inside the measured wings. Long blank stretches of
 # hotel shells get a coffered ceiling and bays instead of a dark, empty void.
 a=b.a
 w=min(b.b-.25,4.37)
 if not b.city or w<2.6:return
 u,v=b.u,b.v
 post=(abs(u)<a-.55)&(abs(v)<w)
 if a>=7:
  b.slab(post,16,17,0x9BBA)
  b.slab(post&(abs(v)<w-.5)&((u+.2)%4>.37),15,16,0x9DDC)
  b.slab(post&((abs(v)>w-.55)|((u+.2)%4<=.37)),14,16,0x7964)
  b.slab(post&(abs(v)<.73)&((u+.2)%4<=.37),13,14,0xCFD9)
 for side in (-1,1):
  rear=(abs(u)<a-.55)&(abs(v-side*w)<.19)
  # Low dado and high lintel leave open windows at the original facade.
  b.slab(rear,-1,3,0x8655);b.slab(rear,3,4,0x7DB7)
  b.slab(rear,11,15,0x9CBA);b.slab(rear,10,11,0x7C95)
  for t in np.arange(-a+1.18,a-.45,4):
   if abs(t)<1.65:continue
   b.box(t,w*side,.61,.61,0,15,0x6BA9)
   b.box(t,w*side,.8,.79,0,2,0x8666)
   b.box(t,w*side,.86,.81,12,14,0x7DB6)
   b.box(t,(w-.38)*side,.27,.27,6,10,0xCFB6)
  if a>9:
   # Keep open passages into adjoining sections of the hotel.
   for t in np.arange(-a+5,a-3,12):
    b.box(t,side*w,2.25,1.16,0,10,0)
 for s in (-1,1):
  x=s*(a-.56)
  b.box(x,0,.42,4.3,11,13,0x7765)
  for k in (-1,1):
   b.box(x,k*1.82,.42,.47,0,11,0x6B98)
   b.box(x,k*1.82,.51,.57,9,11,0x7EB7)

def radar(g):
 # Complete the three source assemblies. The tall radome is the one at
 # (-64.52,203.2); the other two are considerably smaller.
 origin=(-64.5,203.25)
 def box(x,z,w,d,lo,hi,col):
  g[round(4*(x-w/2+320)):round(4*(x+w/2+320)),round(4*(lo+8)):round(4*(hi+8)),round(4*(z-d/2+256)):round(4*(z+d/2+256))]=col
 # Ground floor of the bunker. Retain the chamfered corners and the original
 # concrete slab, bearings and upper silhouette.
 box(-64.5,202,16.5,20,1.25,4.75,0)
 box(-64.5,202,16.5,20,.75,1.25,0x6877)
 for z in [193,197,201,205,209,211]:
  box(-64.5,z,17,.36,4.5,5,0x7455)
  for side in (-1,1):
   box(-64.5+side*4.3,z,2.45,.38,4.25,4.5,0xCDEF)
   box(-64.5+side*7.9,z,.56,.63,1,4.75,0x6987)
 for x,z,w,d in [(-66.5,190.25,3.75,12.4),(-69.25,212,3.5,10),(-55.25,200.25,12.5,3.5),(-73.5,201.25,7,2.8)]:
  box(x,z,w,d,1.25,4,0)
  box(x,z,w,d,.75,1.25,0x9888)
  box(x,z,w,.26 if w>d else d,3.86,4.1,0x7455)
 # Work islands are offset from flag and doors. Embedded scopes, consoles,
 # keyed racks, writing desks, ventilation louvres and floor cable sleeves.
 for x,z in [(-70.75,195),(-60.25,195),(-67,207),(-59,204),(-59,208.75)]:
  box(x,z,2.85,.94,1.25,2,0x7445)
  box(x,z,3.07,1.15,2,2.25,0x7799)
  for off in (-.92,0,.92):
   box(x+off,z+.25,.8,.48,2.25,3.05,0x7334)
   box(x+off,z,.61,.25,2.47,3,0xC7DB if off else 0x278A)
   box(x+off,z-.38,.56,.25,2.25,2.5,0x7ABB)
 for x,z in [(-71.7,198),(-71,210),(-57.4,196.7),(-57.4,206.6)]:
  for k in range(3):
   q=z+k*.75
   box(x,q,.77,.67,1.25,3.55,0xE455)
   for y in [2.5,3]:box(x,q,.9,.47,y,y+.25,0x7667)
   box(x,q,.95,.25,3.25,3.5,0xCEA5)
 # A connected flight to the source observation deck on the east wall.
 # Keep 2.5m of headroom above every nosing and a clear upper landing.
 box(-61.25,205.75,2.5,11.75,1.25,8.25,0)
 for i in range(17):
  z=201.25+i*.5
  box(-61.25,z,2.5,.5,1.25,1.5+i*.25,0x6888 if i%2 else 0x6999)
  box(-60.0,z,.25,.5,1.25,2.25+i*.25,0x7455)
 box(-61.25,210.5,2.5,2,4.5,5.5,0x6888)
 box(-64.5,210.5,8,2,5.5,8.15,0)
 box(-64.5,210.5,8,2,5,5.5,0x6888)
 # The secondary drum should sit on a real supported enclosed room, not the
 # old giant stand-in. Preserve its own access gallery and foundation.
 for x,z,ground,top in [(-79.84,201.56,1.25,7),(-71.04,169.36,5,7.96)]:
  box(x,z,8,8,ground-.75,ground,0x6877)
  box(x,z,8,8,top-.5,top,0x6988)
  box(x,z,6.99,6.99,ground,top-.5,0)
  for sign in [-1,1]:
   box(x+sign*3.75,z,.5,8,ground,top,0x5888)
   box(x,z+sign*3.75,8,.5,ground,top,0x5888)
   box(x,z+3.75*sign,2.25,2,ground,ground+2.5,0)
   box(x+sign*3.75,z,2.25,2.25,ground,ground+2.5,0)
   for t in [-1,1]:
    box(x+sign*3.53,z+t*3.5,.75,.75,ground,top,0x6566)
    box(x+sign*3.5,z+t*2.4,.76,.79,ground+1.1,ground+2,0)
    box(x+sign*2.6,z+t*2.45,1.55,.7,ground,ground+1,0xE567)
    box(x+sign*2.6,z+t*2.45,1.65,.8,ground+1,ground+1.25,0x7999)
    box(x+sign*2.6,z+t*2.45,.65,.51,ground+1.25,ground+1.75,0x26AB)
  box(x,z,2,13,ground,ground+2.5,0)
  box(x,z,13,2,ground,ground+2.5,0)
  box(x,z,2,.5,top-.77,top-.5,0xCDEF)
  box(x,z,2,10,ground-.25,ground,0x9888)
  box(x,z,10,2,ground-.25,ground,0x9888)
 # Small directional chevrons around the base.
 for k in (-1,1):
  box(-66.5+k*2,190,.25,4,1.25,1.5,0x7EB4)
  box(-69.25+k*1.9,213,.25,4,1.25,1.5,0x7EB4)

def aperture(g,h,i):
 # Every measured architectural door on the two ground grids is considered,
 # whether or not the current game mode puts an objective next to it.
 windows=opened=0
 for n,x,z,lo,hi,w,d,c,s in json.loads((LAB/f'features{i}.json').read_text()):
  window=bool(WINDOW.search(n))
  floor=h[544+round(z),544+round(x)]
  if not window and (hi-lo<1.83 or abs(lo-floor)>1.05):continue
  if window and (lo<floor+.45 or hi>floor+10 or w<.9):continue
  if not i and -78<x<-49 and 183<z<220:continue
  if i and abs(x-33)<19 and abs(z-60)<18:continue
  radius=int(4*(w+d+2))
  ox=max(0,round(x*4)+1280-radius);oz=max(0,round(z*4)+1024-radius)
  v=g[ox:ox+2*radius,:,oz:oz+2*radius].transpose(0,2,1)
  X=(np.arange(v.shape[0])[:,None]+ox+.5)/4-320-x
  Z=(np.arange(v.shape[1])[None,:]+oz+.5)/4-256-z
  u=abs(X*c+Z*s);e=abs(Z*c-X*s)
  if window:
   m=(u<w*.5-.12)&(e<d*.5+.18)
   y0=round((lo+8)*4)+1;y1=round((hi+8)*4)-1
   if y1-y0<2 or not np.any(v[m,y0:y1]):continue
   v[m,y0:y1]=0
   if w>2.3:v[m&(u<.11),y0:y1]=0x7455
   windows+=1
  else:
   # Clear the full thickness including plugs in offset doorframes.
   m=(u<max(.85,w*.5-.09))&(e<max(1.12,d*.5+.54))
   y0=round((floor+8)*4);y1=y0+10
   if np.any(v[m,y0:y1]):
    v[m,y0:y1]=0
    opened+=1
 return opened,windows

def preserve_details(g,i,lanes):
 # Old measured jambs must not seal the new through routes. Rebase the
 # conditional overlay, including threshold cells, against this edition.
 name=('Wake','Strip')[i]
 data=(root/'Production/PointRepairs/Survey'/(name+'Openings67.bytes')).read_bytes()
 count=struct.unpack_from('<H',data,4)[0];p=6; surveys=[]
 for _ in range(count):
  header=data[p:p+26]
  k,m,x,z,y,w,h,yaw,n=struct.unpack_from('<BB6fH',data,p);p+=28
  items=[]
  for ix,iy,iz,old,new in struct.iter_unpack('<3h2H',data[p:p+10*n]):
   source=g[ix+1280,iy+32,iz+1024]
   sill=lanes[ix+1280,iz+1024]
   if new and sill and sill<=iy+32<sill+10:continue
   if source==new:continue
   if source!=old:continue
   items.append((ix,iy,iz,old,new))
  # The window or door has already been made passable by the new grid.
  # Only keep conditional work that still has real cells to open or support.
  if any((a==0 and b>0) if k==2 else (a>0 and b==0) for _,_,_,a,b in items):
   surveys.append(header+struct.pack('<H',len(items))+b''.join(struct.pack('<3h2H',*v) for v in items))
  p+=10*n
 (LAB/(name+'Openings67.bytes')).write_bytes(struct.pack('<4sH',b'OP67',len(surveys))+b''.join(surveys))
 print(name,len(surveys),'secondary repairs retained',flush=True)

def masks(i,g,h,st,rows):
 # Interior dressing must never block the pole, map entries or vehicle pads.
 # Open only a capsule-width local pocket. Avoid the old full-lot bulldozer.
 def clear_at(x,z,r,height):
  y=h[round(z)+544,round(x)+544]
  if not (-318<x<318 and -254<z<254):return
  ix=round((x+320)*4);iz=round((z+256)*4);iy=round((y+8)*4)
  g[ix-r:ix+r,iy:iy+height,iz-r:iz+r]=0
 area=json.loads((TIDE/'Routes.json').read_text(encoding='utf-8-sig'))['regions'][i]
 for mode in ('conquest','breakthrough'):
  for p in area[mode]['points']:
   clear_at(p['x'],p['z'],5,10)
   for x,z in zip(p['entries'][::2],p['entries'][1::2]):clear_at(x,z,3,9)
 # These three retained screens stood in the water, across a garage doorway
 # and through the stairs on the old map. Grant each a dry wall-side berth.
 anchors=st.groups[5].copy()
 if not i:
  for row in anchors:
   if row[3]==33 and row[2]!=0:
    if row[0]<-90:row[:2]=[-95,127.5]
    elif row[1]>133:row[:2]=[-82,131]
    else:row[:2]=[-77.25,125.25]
   elif row[3]==32 and row[2]!=0:
    if row[0]<-69:row[:2]=[-70.75,209]
    elif row[0]<-65:row[:2]=[-64,194.4]
    else:row[:2]=[-58.5,202.65]
 return anchors

def keep_walks(g,rows,h,road,i):
 # Routing exclusions are in the same quarter-metre frame as the supports.
 lanes=np.zeros((2560,2048),np.int16)
 z=np.arange(2048)//4+288;x=np.arange(2560)//4+224
 streets=road.T[x[:,None],z[None,:]]!=0
 levels=np.rint((floor_at(h)+8)*4).astype(np.int16)
 lanes[streets]=levels[streets]
 for record in rows:
  b=Bay(g,record)
  view=lanes[b.ix:b.ix+b.u.shape[0],b.iz:b.iz+b.u.shape[1]]
  u,v=abs(b.u),abs(b.v)
  through=(u<b.a+2.55)&(v<.88)
  if b.b>=4.6:through|=(v<b.b+1.85)&(u<1)
  view[through]=b.y0
 def clear(x,z,w,d,y):
  lanes[round(4*(x+320-w/2)):round(4*(x+320+w/2)),round(4*(z+256-d/2)):round(4*(z+256+d/2))]=round((y+8)*4)
 if not i:
  # Keep the side ties and their pillars clear of the 4.5 m ramp.
  clear(37,-177.75,4.5,10.5,-1.25)
  for x,z,w,d,y in [(-66.5,193,3,19,1.25),(-69.25,210,2.5,17,1.25),(-67,201,39,3,1.25),
                      (-61,205.75,2.8,13,1.25),(-71,169.25,12,2,5),(27.5,-109.5,2.2,9,-2.0)]:clear(x,z,w,d,y)
 return lanes

def upper_tiles(out,r):
 # Store the actual 50 cm top-floor runs alongside the existing faces.
 # No runtime approximation of a solid tower from its outer silhouette.
 for x in range(0,r.shape[0],64):
  for z in range(0,r.shape[2],64):
   for y in range(0,r.shape[1],64):
    q=r[x:x+64,y:y+64,z:z+64]
    if not np.any(q):continue
    tile=np.zeros((64,64,64),'u2')
    tile[:q.shape[0],:q.shape[1],:q.shape[2]]=q
    half=shrink(tile)
    parts=[quads(tile,1),quads(half,2),(),quads(half,2,True),runs(tile)]
    out.write(struct.pack('<iffff5i',1,x*.5-320,y*.5+24,z*.5-256,.5,*map(len,parts)))
    for data in parts:
     if len(data):out.write(data.tobytes())

def package(i,st,g,h,road,erase,anchors,rows,folder,upper,north):
 # Emit standard sector data. Keep the originals of every unchanged tile,
 # including all upper shells and the distant skyline.
 src=st.buf
 chart_pos=12+6*N*N
 atlas_pos=chart_pos+1280*1024
 for array in st.groups:atlas_pos+=4+array.nbytes
 atlas_len=struct.unpack_from('<i',src,atlas_pos)[0]
 begin=atlas_pos+4+atlas_len
 terrain=bytearray(src[12+2*N*N:12+5*N*N])
 rgb=np.frombuffer(terrain,'u1').reshape(N,N,3)
 rgb[erase]=[141,132,113] if i else [126,129,101]
 if not i:
  rgb[erase&(h<-2.05)]=[189,166,121]
  rgb[h<-3.54]=[94,141,129]
 img=Image.open(io.BytesIO(src[atlas_pos+4:begin]))
 paint=np.asarray(img.convert('RGBA'))[::-1].copy()
 expanded=ndi.maximum_filter(erase,3)[288:800,224:864].repeat(8,axis=0).repeat(8,axis=1)
 paint[expanded,:3]=0
 prof=profiling(g,floor_at(h))
 def reduce(v):return v.reshape(1024,2,1280,2).max(axis=(1,3))
 chart=np.minimum(255,reduce(prof[...,2])).astype('u1')
 chart[reduce(prof[...,1])>2]|=128
 if north:north.finish(st.road,rgb,paint,chart)
 band=prof[...,1].astype('u1');roof=prof[...,2].astype('u1')
 shoulder=(band>0)&(band<=5)&(ndi.maximum_filter(band,3)<=5)
 shoulder&=(ndi.minimum_filter((band>0).astype('u1'),9)==0)
 shoulder&=(roof<=5)|(roof>=17)
 shoulder&=prof[...,0]>(-4.1 if not i else -6.6)
 obstruction=(band>2).astype('f')
 occlusion=.21*ndi.gaussian_filter(ndi.maximum_filter(obstruction,3),1.43)+.24*ndi.gaussian_filter(ndi.maximum_filter(obstruction,5),6)+.18*ndi.gaussian_filter(ndi.maximum_filter(obstruction,5),18)
 paint[...,3]=np.repeat(np.repeat(np.clip(255-occlusion*255,64,255).astype('u1'),2,0),2,1)
 buf=io.BytesIO();Image.fromarray(paint[::-1]).save(buf,format='PNG',compress_level=3)
 image=buf.getvalue()
 groups=list(st.groups)
 groups[2]=np.empty((0,3),'<f4') # retired post records
 groups[5]=anchors
 # Remove submerged roots and foliage inside the new entries.
 trees=groups[4]
 keep=np.ones(len(trees),bool)
 x,z=trees[:,1],trees[:,2]
 if not i:
  keep&=h[np.rint(z).astype(int)+544,np.rint(x).astype(int)+544]>-3.48
  keep&=north.plant_mask(x,z)
 for n,px,pz,yaw,l,w,_,_ in rows:
  c=math.cos(math.radians(yaw));s=math.sin(math.radians(yaw))
  keep&=(abs((x-px)*c+(z-pz)*s)>l/2+1.65)|(abs((z-pz)*c-(x-px)*s)>w/2+1.65)
 groups[4]=trees[keep]
 # Real structure records can be entirely new if earlier clearing removed
 # every cell in a tile. Write those before switching to upper-detail tiles.
 path=folder/('Wake.v67','Strip.v67')[i]
 pos=begin;tiles=[];done=set()
 while struct.unpack_from('<i',src,pos)[0]!=-1:
  kind,x,y,z,scale,a,b,c,s,n=struct.unpack_from('<i4f5i',src,pos)
  end=pos+40+8*(a+b+c+s)+6*n
  tiles.append((kind,(round(x/16),round((y+8)/16),round(z/16)),pos,end))
  pos=end
 origin=np.load(LAB/f'native{i}.npy',mmap_mode='r')
 written=0
 with path.with_suffix('.partial').open('wb') as out:
  out.write(src[:12]);out.write(np.rint(h*100).astype('<i2').tobytes())
  out.write(terrain);out.write(road.tobytes());out.write(chart.tobytes())
  for array in groups:
   out.write(struct.pack('<i',len(array)));out.write(array.astype('<f4',copy=False).tobytes())
  out.write(struct.pack('<i',len(image)));out.write(image)
  def emit(key,block=None):
   nonlocal written
   k,l,m=key
   view=np.s_[(k+20)*64:(k+21)*64,l*64:(l+1)*64,(m+16)*64:(m+17)*64]
   tile=g[view]
   if block and np.array_equal(tile,origin[view]):out.write(block);return
   if np.any(tile):
    out.write(encode(np.ascontiguousarray(tile),16*k,16*l-8,16*m));written+=1
  for kind,key,p,q in tiles:
   if not kind:emit(key,src[p:q]);done.add(key)
  for x in range(-20,20):
   for z in range(-16,16):
    for y in (0,1):
     if (x,y,z) not in done:emit((x,y,z))
  upper_tiles(out,upper)
  for kind,key,p,q in tiles:
   if kind==2:out.write(src[p:q])
  out.write(struct.pack('<ii',-1,655360));out.write(np.packbits(shoulder.ravel(),bitorder='little').tobytes())
 path.with_suffix('.partial').replace(path)
 print(path.name,written,'updated tiles',path.stat().st_size,'bytes',flush=True)

def bake(i,base,folder,cache):
 st=Stock(base/('Wake.v67','Strip.v67')[i])
 if not cache or not (LAB/f'struct{i}.npy').is_file():survey(i)
 if not cache or not (LAB/f'native{i}.npy').is_file():original(i,st)
 g=np.load(LAB/f'native{i}.npy',mmap_mode='c')
 ref=np.load(LAB/f'struct{i}.npy',mmap_mode='r')
 rows=(WAKE,STRIP)[i]
 h,road,erase=restore_terrain(i,st,rows)
 if not i:
  # Level threshold and entrance apron of the central maintenance room.
  # A 26 cm uphill lip put the player's head inside the lintel.
  for z in range(-116,-103):
   for x in range(23,33):
    t=np.clip(min(6-abs(z+109.5),4-abs(x-27.5)),0,1)
    h[544+z,544+x]+=t*(-2.09-h[544+z,544+x])
 h=np.round(h,2)
 clear_floor(g,floor_at(h))
 count=merge(g,ref,floor_at(h),road.T.copy(),protect(i,st),i)
 print(i,count,'measured structural voxels restored',flush=True)
 # Resolve entire volumes before fitting the final aisles; two crossing rooms
 # must both remain navigable even when one has wall panels or a counter.
 for r in rows:
  b=Bay(g,r)
  dress_hall(b)
  b.dress()
 opened,windows=aperture(g,h,i)
 print(i,opened,'door plugs cleared,',windows,'window reveals',flush=True)
 for r in rows:
  b=Bay(g,r)
  b.aisle()
  # Raised loading quays keep a supported timber catwalk at the water end.
  if r[0]=='西港长仓':
   b.box(b.a+.65,0,2,3.5,-2,0,0x4965)
   for t in [-1,1]:b.box(b.a+1.3,t*1.47,.39,.39,-19,0,0x7555)
  if r[0]=='西港艇库':
   b.box(0,0,b.a*2.05,b.b*2.03,15,16,0x7788)
   for u in (-b.a+.34,b.a-.34):
    for v in (-b.b+.43,b.b-.43):
     b.box(u,v,.56,.56,-1,15,0x6666)
 if not i:
  radar(g)
  # Clear the two curb remnants above the ramp. Work column by column
  # to preserve the underground plinth and the existing pipe rack.
  ground=floor_at(h)
  for ix in range(1419,1437):
   for iz in range(292,334):
    step=math.floor((ground[ix,iz]+8)*4)
    g[ix,step:step+15,iz]=0
  # Existing central service building, surveyed south door.
  g[1386:1394,24:34,571:582]=0
 else:
  # The playable bridge has independent breakable spans and rails. No
  # second rigid voxel deck may bridge a blown section at +7.75 m.
  g[1982:2011,55:76,1304:1476]=0
  # Real paired sign supports follow the original long axis by the plaza.
  for sign in (-1,1):
   x,z=round((124.36-sign*.96+320)*4),round((46.28+sign*4.13+256)*4)
   y=max(0,round((8+h[round(z/4)+288,round(x/4)+224])*4))
   g[x-2:x+2,y:76,z-2:z+2]=0x7566
   g[x-3:x+3,y:y+3,z-3:z+3]=0x6999
 anchors=masks(i,g,h,st,rows)
 lanes=keep_walks(g,rows,h,road,i)
 roof=np.load(log/f'roof{i}.npy',mmap_mode='c')
 if i:
  # East porte-cochere. Its 0.5 m roof is three metres above the last
  # 0.25 m course. Return its perimeter piers across the resolution seam.
  for a,b in [(259,-133),(273,-130),(258,-124),(272,-125)]:
   u,v=(320+a)*4,(256+b)*4
   y=int(np.floor((h[544+b,544+a]+8)*4))
   assert not lanes[u-2:u+2,v-2:v+2].any(),(a,b)
   g[u-2:u+2,y:128,v-2:v+2]=0x6BA9
   g[u-3:u+3,y:y+3,v-3:v+3]=0x7876
   roof[u//2-1:u//2+1,:5,v//2-1:v//2+1]=0x6BA9
   roof[u//2-2:u//2+2,4:5,v//2-2:v//2+2]=0x7986
 foundations(g,roof,floor_at(h),lanes)
 # Apply the new alignment to the supported baseline. Otherwise the changed
 # component order can move footings at distant, unrelated sites.
 north=None if i else NorthRoad()
 if north:
  north.ground(h,road,g)
  lanes=keep_walks(g,rows,h,road,i)
  foundations(g,roof,floor_at(h),lanes)
 preserve_details(g,i,lanes)
 np.save(LAB/f'result{i}-height.npy',h)
 if cache:np.save(LAB/f'result{i}.npy',g)
 package(i,st,g,h,road,erase,anchors,rows,folder,roof,north)
 # Reproducible through routes, used by both the sweep test and the field guide.
 walks=[dict(title=n,x=x,z=z,angle=yaw,run=round(l/2+.96,3),width=w,y=y) for n,x,z,yaw,l,w,y,k in rows]
 (folder/(('Wake','Strip')[i]+'Passages.json')).write_text(json.dumps({'bays':walks},ensure_ascii=False,indent=1)+'\n',encoding='utf8')
if __name__=='__main__':
 p=argparse.ArgumentParser()
 p.add_argument('--base',type=Path,default=root/'Assets/StreamingAssets')
 p.add_argument('--out',type=Path,default=LAB/'cooked')
 p.add_argument('--cache',action='store_true')
 p.add_argument('--map',choices=['0','1','both'],default='both')
 args=p.parse_args()
 args.out.mkdir(exist_ok=True,parents=True)
 for i in ([0,1] if args.map=='both' else [int(args.map)]):bake(i,args.base,args.out,args.cache)
