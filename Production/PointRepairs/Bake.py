"""Generate small conditional edits to the shipped maps, not replacement maps.
Input survey JSON per arena: [asset label, centre x/z, bottom/top, width/depth,
horizontal long-axis x/z] in Stamp67 coordinates. No mesh or texture is needed.
Usage: python Bake.py path/to/private/surveys path/to/original/sector/directory
"""
import sys,struct,pathlib,json,re,math,collections,zlib,hashlib
import numpy as np
root=pathlib.Path(__file__).resolve().parents[2]
dest=root/'Assets/Resources/Tide'
class Stock:
 def __init__(self,p):
  self.buf=p.read_bytes(); b=self.buf; n=1089; off=12
  self.floor=np.frombuffer(b,'<i2',n*n,off).reshape(n,n); self.road=np.frombuffer(b,'u1',n*n,off+5*n*n).reshape(n,n)
  off+=6*n*n+1280*1024
  self.groups=[]
  for columns in [2,2,3,6,6,6,4]:
   length,=struct.unpack_from('<i',b,off); off+=4
   self.groups.append(np.frombuffer(b,'<f4',columns*length,off).reshape(-1,columns));off+=4*columns*length
  tex,=struct.unpack_from('<i',b,off);off+=4+tex;self.tiles={};self.cache={}
  while struct.unpack_from('<i',b,off)[0]!=-1:
   typ,x,y,z,scale,a,c,d,s,r=struct.unpack_from('<i4f5i',b,off); off+=40+8*(a+c+d+s)
   if not typ and r:self.tiles[(round(x/16),round((y+8)/16),round(z/16))]=(off,r)
   off+=6*r
 def at(self,ix,iy,iz):
  key=ix//64,(iy+32)//64,iz//64
  if key not in self.tiles:return 0
  if key not in self.cache:
   off,n=self.tiles[key];rs=np.frombuffer(self.buf,'u1',n*6,off).reshape(n,6); g=np.zeros(64**3,'<u2')
   for x,y,z,span,lo,hi in rs.astype('i4'):
    k=x*4096+y*64+z;g[k:k+span]=lo|(hi<<8)
   self.cache[key]=g
  return int(self.cache[key][(ix%64)*4096+((iy+32)%64)*64+iz%64])
 def point(self,x,y,z):return self.at(math.floor(x*4),math.floor(y*4),math.floor(z*4))
 def ground(self,x,z):return .01*int(self.floor[round(z)+544,round(x)+544])
def run(mapid,refFolder,stockFolder):
 name=('Wake','Strip')[mapid]; refs=json.loads((refFolder/(name.lower()+'-features.json')).read_text()); stock=Stock(stockFolder/(name+'.v67'))
 modes=json.loads((dest/'Routes.json').read_text())['regions'][mapid]
 pts=[[p for p in modes[m]['points']]for m in ['conquest','breakthrough']]
 # Never touch the authored 2B reserve, including the accessible side rooms.
 rooms=(root/'Assets/Scripts/DistrictArchitecture67.cs').read_text().split('Room[] CityRefits=')[mapid]
 if not mapid:rooms+=(root/'Assets/Scripts/BuildingGeometry67.cs').read_text().split('readonly Room[] WakeRooms=')[1].split('};')[0]
 rooms=[(float(x.rstrip('f')),float(z.rstrip('f')),float(w.rstrip('f')),float(d.rstrip('f'))) for x,z,w,d in re.findall(r'new Room\("[^"]+",([-\d.f]+),([-\d.f]+),([-\d.f]+),([-\d.f]+)',rooms)]
 accepted=[];changes=set(); stats=collections.Counter()
 for label,x,z,lo,hi,w,d,hx,hz in refs:
  window=bool(re.search(r'windowslidingclosed|storagewindow|barrackwindow|servicebuildingwindow|hotel_01_window|drivethroughwindow|residentialwindow',label))
  post=bool(re.search(r'lvhotel_01_pillar|olympus_core_01_pillar|lobby_intpillar_full|concretewallpillar',label))
  door=bool(re.search(r'commercialinteriordoor|storagegaragedoor|commercialstoredoorsframe|militarywarehousedoor|^ind_storagedoor_0',label))
  if not(window or post or door) or hi>22 or lo< -5 or not .7<=w<=5 or hi-lo<1.15:continue
  mask=sum(1<<m for m,points in enumerate(pts)if any(math.hypot(x-p['x'],z-p['z'])<=42 for p in points))
  # The hand-authored breakthrough hotel lobby already supplies its own lower architecture.
  if mapid and lo<11 and -118<x<23 and -94<z< -13:mask&=~2
  if not mask:continue
  if mapid and abs(x-108)<57 and abs(z+20)<47:continue
  if any(abs(x-a)<b/2+w/2+.8 and abs(z-c)<e/2+w/2+.8 for a,c,b,e in rooms):continue
  if any(math.hypot(x-p['x'],z-p['z'])<w/2+2 or any(math.hypot(x-a,z-b)<w/2+1.2 for a,b in zip(seq[::2],seq[1::2])) for points in pts for p in points for seq in [p['entries'],p['spawns']]):continue
  if any(abs(x-a)<w/2+4 and abs(z-b)<w/2+4 for a,b,*_ in stock.groups[6]):continue
  if any(abs(x-a)<w/2+c+.65 and abs(z-b)<w/2+e+.65 for a,b,_,__,c,e in stock.groups[5]):continue
  if not post and d>.76 or post and d>1.6:continue
  length=math.hypot(hx,hz);hx/=length;hz/=length; nx=-hz;nz=hx
  H=hi-lo; dep=max(.29,d/2+.13); ground=stock.ground(x,z)
  # Ground-level real passage only. Floors on BOTH approaches and clear body volume.
  if door:
   if not 1.12<=w<=3.8 or abs(ground-lo)>.36 or H<2.13:continue
   if any(abs(stock.ground(x+nx*l,z+nz*l)-lo)>.36 or stock.point(x+nx*l+hx*q,lo+y,z+nz*l+hz*q) for l in [-1.18,-.79,.79,1.18] for q in [-.29,0,.29] for y in [.31,.95,1.63]):continue
  if window and lo<ground+.40:continue
  if post and (lo<ground-.38 or d<.36):continue
  # Obstruction evidence: retain only features actually represented in the rolled-back map.
  sample=[stock.point(x+hx*q+nx*e,lo+y*H,z+hz*q+nz*e) for q in [-w*.36,0,w*.36]for y in [.13,.51,.86]for e in [-.14,0,.14]]
  if sum(v!=0 for v in sample)<5:continue
  if post and not all(any(stock.point(x+hx*q,lo+y*H,z+hz*q) for q in [-.2,0,.2]) for y in [.13,.86]):continue
  rad=w/2+dep+.3;result=[];bins=collections.Counter()
  for ix in range(math.floor((x-rad)*4),math.ceil((x+rad)*4)):
   for iz in range(math.floor((z-rad)*4),math.ceil((z+rad)*4)):
    dx=(ix+.5)/4-x;dz=(iz+.5)/4-z;u=dx*hx+dz*hz;v=dx*nx+dz*nz
    if abs(u)>w/2 or abs(v)>(d/2 if post else dep):continue
    for iy in range(math.ceil(4*lo-.5),math.ceil(4*hi-.5)):
     local=(iy+.5)/4-lo;idx=(ix,iy,iz);old=stock.at(*idx);new=old
     if old and old>>12 in [1,10,11]:continue
     if window:
      # Punched panes, recessed dark metal mullions and a continuous sill.
      edge=min(w/2-abs(u),local,H-local)
      rail=edge<.16 or (w>1.55 and abs(u)<.10) or H>2.35 and abs(local-H*.66)<.105
      if rail and (old or abs(v)<.14):new=0x77A9 if local>.24 else 0x8898
      elif not rail and old:new=0
     elif door:
      if local<.085:continue
      if w/2-abs(u)<.16 or H-local<.20:
       if old or abs(v)<.14:new=0x7765
      elif old:new=0
     else:
      # Repair missing body of narrow supported piers with the stock material;
      # keep the original silhouette, not its PCA bounding rectangle corners.
      if (2*u/w)**2+(2*v/d)**2<.52 and old==0:new=next((k for k in sample if k>>12 in (5,6,8)),0)
      elif old and (local<.28 or H-local<.24) and old>>12 in (5,6,8):new=0x8998
     if new!=old:result.append((idx,old,new));bins['empty' if new==0 else 'new' if not old else 'retint']+=1
  if any(old==0 and new and (iy+.5)/4<stock.ground((ix+.5)/4,(iz+.5)/4)+2 and stock.road[round((iz+.5)/4)+544,round((ix+.5)/4)+544] for (ix,iy,iz),old,new in result):continue
  if len(result)<8 or any(idx in changes for idx,_,_ in result) or window and bins['empty']<3 or door and bins['empty']<4 or post and bins['new']<2:continue
  if door:
   # Verify a continuous player-sized opening in the resulting ORIGINAL stock, including wall thickness.
   edits={p:n for p,o,n in result}
   if any(edits.get(pt,stock.at(*pt)) for l in np.arange(-1.05,1.06,.12) for q in np.arange(-.31,.32,.1) for h in np.arange(.24,1.83,.13) for pt in [(math.floor((x+l*nx+q*hx)*4),math.floor((lo+h)*4),math.floor((z+l*nz+q*hz)*4))]):continue
  changes.update(idx for idx,_,_ in result)
  kind=0 if window else 1 if door else 2
  accepted.append((kind,mask,x,z,lo,w,H,math.degrees(math.atan2(-hz,hx)),result))
  stats[kind]+=1
 out=bytearray(struct.pack('<4sH',b'OP67',len(accepted)))
 for kind,mask,x,z,y,w,h,yaw,result in accepted:
  out.extend(struct.pack('<BB6fH',kind,mask,x,z,y,w,h,yaw,len(result)))
  for (ix,iy,iz),old,new in result:out.extend(struct.pack('<3h2H',ix,iy,iz,old,new))
 (root/'Production/PointRepairs/Survey'/(name+'Openings67.bytes')).write_bytes(out)
 print(name,len(accepted),stats,'cells',len(changes),'chunks',len(set((x//64,(y+32)//64,z//64) for x,y,z in changes)), 'mode counts',[sum(bool(a[1]&m)for a in accepted)for m in [1,2]])
 print('points',collections.Counter(min((math.hypot(a[2]-p['x'],a[3]-p['z']),p['name'])for pp in pts for p in pp)[1]for a in accepted))
if __name__=='__main__':
 for i in range(2):run(i,*map(pathlib.Path,sys.argv[1:]))
