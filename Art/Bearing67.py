"""Check load paths across the whole native sector, including the 25/50 cm seam.
Sparse disjoint sets operate on occupied cells, never a dense world-sized graph.
"""
from numba import njit
import numpy as np

@njit(cache=True)
def root_of(parent,k):
 while parent[k]>=0:
  n=parent[k]
  if parent[n]>=0:parent[k]=parent[n]
  k=n
 return k

@njit(cache=True)
def bond(parent,i,j):
 i=root_of(parent,i)
 j=root_of(parent,j)
 if i==j:return
 if parent[i]>parent[j]:i,j=j,i
 parent[i]+=parent[j]
 parent[j]=i

@njit(cache=True)
def weld(cells,depth,layers,offset,sets,seam,surface):
 stride=depth*layers
 a=b=0
 for i,q in enumerate(cells):
  idx=offset+i
  x,y,z=q//stride,q//depth%layers,q%depth
  if z and i and cells[i-1]==q-1:bond(sets,idx,idx-1)
  if y:
   while cells[b]<q-depth:b+=1
   if cells[b]==q-depth:bond(sets,idx,offset+b)
  if x:
   while cells[a]<q-stride:a+=1
   if cells[a]==q-stride:bond(sets,idx,offset+a)
  if not offset:
   if y==layers-1:seam[x,z]=idx
   if y*.25-8<=max(-4.32,surface[x,z])+.18:bond(sets,idx,len(sets)-1)
  elif not y:
   for px in range(x*2,x*2+2):
    for pz in range(z*2,z*2+2):
     if seam[px,pz]>=0:bond(sets,idx,seam[px,pz])

@njit(cache=True)
def loose(sets):
 floor=root_of(sets,len(sets)-1)
 n=0
 for i in range(len(sets)-1):
  s=root_of(sets,i)
  if s!=floor:n+=1
 ids=np.empty(n,'i4')
 k=0
 for i in range(len(sets)-1):
  s=root_of(sets,i)
  if s!=floor:
   ids[k]=i;k+=1
 return ids

def detached(g,roof,surface):
 base=np.flatnonzero(g).astype('i4')
 top=np.flatnonzero(roof).astype('i4')
 sets=np.full(len(base)+len(top)+1,-1,'i4')
 seam=np.full((g.shape[0],g.shape[2]),-1,'i4')
 weld(base,g.shape[2],g.shape[1],0,sets,seam,surface)
 weld(top,roof.shape[2],roof.shape[1],len(base),sets,seam,surface)
 ids=loose(sets)
 keys=sets[ids]
 keys[keys<0]=ids[keys<0]
 sort=np.argsort(keys,kind='stable')
 groups,first,count=np.unique(keys[sort],return_index=True,return_counts=True)
 return base,top,ids[sort],first,count

def points(ids,base,top,roof):
 lo=ids<base.size
 a=base[ids[lo]]
 b=top[ids[~lo]-base.size]
 # In 25cm units, coordinate of the minimum corner of each occupied voxel.
 return np.concatenate([np.stack((a//262144,a//2048%128,a%2048),1),
         np.stack((b//(roof.shape[1]*1024)*2,(b//1024%roof.shape[1])*2+128,b%1024*2),1)])

def report(g,roof,surface,detail=15):
 base,top,ids,first,count=detached(g,roof,surface)
 print('Orphan survey',len(ids),'voxels',len(first),'objects',
       [(n,int((count>=n).sum())) for n in (8,32,64,128,512,2048,8192)],flush=True)
 for j in np.argsort(-count)[:detail]:
  loc=points(ids[first[j]:first[j]+count[j]],base,top,roof)
  x,y,z=loc.T
  world=loc*.25-[320.,8.,256.]
  gap=y*.25-8-surface[x,z]
  print(count[j],np.round(world.min(0),1),np.round(world.max(0),1),'gap %.2f'%np.min(gap))
 return count

@njit(cache=True)
def cell(g,r,x,y,z):
 if x<0 or z<0 or x>=2560 or z>=2048 or y<0 or y>=128+2*r.shape[1]:return 0
 if y<128:return int(g[x,y,z])
 return int(r[x//2,(y-128)//2,z//2])

@njit(cache=True)
def fill(g,r,x,y,z,ink):
 if y<128:g[x,y,z]=ink
 else:r[x//2,(y-128)//2,z//2]=ink

@njit(cache=True)
def clearance(mask,x,y,z):
 if x<0 or z<0 or x>=2560 or z>=2048 or y<0:return False
 return mask[x,z]==0 or y<mask[x,z] or y>=mask[x,z]+10

@njit(cache=True)
def step(a,b):
 return 0 if a==b else (1 if a<b else -1)

@njit(cache=True)
def tie(g,r,mask,x,y,z,u,v,w,ink):
 # An orthogonal brace only. Reject a diagonal that would cut through
 # a playable doorway or leave corner-only contact with the wall.
 sx,sy,sz=step(x,u),step(y,v),step(z,w)
 for passno in range(2):
  i,j,k=x,y,z
  while i!=u or j!=v or k!=w:
   if j!=v:j+=sy
   elif i!=u:i+=sx
   else:k+=sz
   if cell(g,r,i,j,k):
    if passno and j>=128 and x//2==i//2 and z//2==k//2 and y//2==j//2:continue
    break
   if not clearance(mask,i,j,k):return False
   if passno:fill(g,r,i,j,k,ink)
 return True

@njit(cache=True)
def seat(g,r,surface,mask,coords,ink,offsets,start,number):
 # First bridge small export cracks, nearest attached surfaces first.
 # A 25 cm cap on an existing pier is preferable to a new post in a room.
 best=len(offsets);choice=-1;ax=ay=az=0
 for k in range(start,start+number):
  x,y,z=coords[k]
  for j in range(best):
   dx,dy,dz,dist=offsets[j]
   if dist>(3 if number<7 else 5 if number<40 else 9):break
   u,v,w=x+dx,y+dy,z+dz
   if not cell(g,r,u,v,w):continue
   if not clearance(mask,u,v,w):continue
   choice=k;best=j;ax=u;ay=v;az=w
   break
  if best<7:break
 if choice!=-1:
  x,y,z=coords[choice]
  if tie(g,r,mask,x,y,z,ax,ay,az,ink[choice]):return True
 # A cut through a facade may have left an entire storey without its
 # pilasters. Fit up to four spread-out supports under the lowest courses.
 if number<5:return False
 sites=np.zeros((4,3),np.int32)
 count=0
 low=999
 for k in range(start,start+number):low=min(low,coords[k,1])
 wanted=4 if number>=850 else (2 if number>=148 else 1)
 for n in range(wanted):
  choice=-1;rating=-1e8;depth=0
  for k in range(start,start+number):
   x,y,z=coords[k]
   if y>low+6:continue
   dist=3600
   for j in range(n):dist=min(dist,(x-sites[j,0])**2+(z-sites[j,2])**2)
   if n>0 and dist<64:continue
   bottom=max(0,int(np.floor((surface[x,z]+8.0)*4)))
   if bottom>=y:bottom=y-1
   while bottom<y and cell(g,r,x,bottom,z):bottom+=1
   v=y-1
   while v>=bottom and not cell(g,r,x,v,z) and clearance(mask,x,v,z):v-=1
   if v>=bottom and not cell(g,r,x,v,z):continue
   length=y-v-1
   if length>(3 if number<24 else 10 if number<92 else 23 if number<205 else 220):continue
   # Do not raise accidental loose fragments out of the navigable sea.
   if surface[x,z]<-4.3 and length>22:continue
   value=-length-.3*(y-low)+np.sqrt(dist)*.53
   if value>rating:rating=value;choice=k;depth=v+1
  if choice==-1:break
  x,y,z=coords[choice]
  sites[n]=coords[choice]
  radius=1 if y-depth>=9 and number>=420 else 0
  for j in range(depth,y):
   for u in range(x-radius,x+radius+1):
    for w in range(z-radius,z+radius+1):
     if clearance(mask,u,j,w) and not cell(g,r,u,j,w):
      fill(g,r,u,j,w,ink[choice] if y-depth<5 else (0x6777 if j==depth or j==y-1 else 0x7666))
  count+=1
 return count>0

@njit(cache=True)
def restore(g,r,surface,mask,coords,ink,offsets,first,count,order):
 kept=0
 for j in order:
  a,n=first[j],count[j]
  if seat(g,r,surface,mask,coords,ink,offsets,a,n):
   for k in range(a,a+n):
    x,y,z=coords[k]
    fill(g,r,x,y,z,ink[k])
   kept+=n
 return kept

def foundations(g,roof,surface,mask,retry=True):
 base,top,ids,first,count=detached(g,roof,surface)
 if not len(ids):return
 # Preserve component order while switching between fine and upper addresses.
 at=np.empty((len(ids),3),np.int32)
 ink=np.empty(len(ids),np.uint16)
 for grid,select,source in [(g,ids<base.size,base),(roof,ids>=base.size,top)]:
  index=source[ids[select]-(0 if grid is g else len(base))]
  at[select]=np.stack(np.unravel_index(index,grid.shape),1)
  ink[select]=grid.flat[index]
  grid.flat[index]=0
  if grid is roof:at[select]=at[select]*2+[0,128,0]
 shifts=np.stack(np.mgrid[-9:10,-9:10,-9:10],-1).reshape(-1,3)
 distance=np.sum(np.abs(shifts),1)
 sequence=np.argsort(distance,kind='stable')
 offsets=np.column_stack((shifts,distance))[sequence].astype('i4')
 kept=restore(g,roof,surface,mask,at,ink,offsets,first,count,np.argsort(-count))
 print('Foundations:',len(count),'disconnected clusters,',kept,'rejoined cells,',len(ids)-kept,'isolated cells removed',flush=True)
 # Missing contacts must never be silently accepted as a budget fallback.
 base,top,left,starts,sizes=detached(g,roof,surface)
 if len(left):
  if retry:return foundations(g,roof,surface,mask,False)
  if max(sizes)>16:raise ValueError(f'unattached geometry: {len(left)} cells, largest {max(sizes)}')
  g.flat[base[left[left<len(base)]]]=0
  roof.flat[top[left[left>=len(base)]-len(base)]]=0
 print('All occupied groups have a support path to terrain',flush=True)

@njit(cache=True)
def put_runs(grid,x,y,z,raw):
 for i in range(0,len(raw),6):
  a,b,c,n=raw[i:i+4]
  grid[x+a,y+b,z+c:z+c+n]=int(raw[i+4])+int(raw[i+5])*256

def read_snapshot(path):
 """Expand a -bearingscan export with the actual, mode-specific runs."""
 import struct
 with open(path,'rb') as f:
  magic,side=struct.unpack('<ii',f.read(8))
  assert magic==0x37425453 and side==1089
  h=np.fromfile(f,'<i2',side*side).reshape(side,side)*.01
  g=np.zeros((2560,128,2048),'u2')
  r=np.zeros((1280,256,1024),'u2')
  while True:
   kind=struct.unpack('<i',f.read(4))[0]
   if kind==-1:break
   a,b,c,size=struct.unpack('<4i',f.read(16))
   assert 0<=kind<=1 and size%6==0
   raw=np.fromfile(f,'u1',size)
   target=(g,r)[kind]
   assert all(0<=p<=d-64 for p,d in zip((a,b,c),target.shape))
   put_runs(target,a,b,c,raw)
  # Include the actual solid load-bearing parts supplied by the game,
  # such as the fixed ring at the base of the 2B dome.
  n=f.read(4)
  if n:
   pairs=np.fromfile(f,[('key','<i4'),('bits','<u8')],struct.unpack('<i',n)[0])
   core=pairs['bits']
   for bit in range(64):
    k=pairs['key'][(core&(1<<bit))!=0]
    g[k>>16,((k&15)<<6)+bit,(k>>4)&4095]=0x6999
  return g,r,h

if __name__=='__main__':
 import sys
 from Contours67 import floor_at
 if len(sys.argv)==1:raise SystemExit('Usage: python Art/Bearing67.py <capture.bearing> [...]')
 errors=0
 for path in sys.argv[1:]:
  print(path,flush=True)
  g,r,h=read_snapshot(path)
  errors+=len(report(g,r,floor_at(h),7))
  del g,r,h
 if errors:raise SystemExit(f'Unsupported groups in snapshots: {errors}')
