"""Pre-bake changed tiles with the SAME greedy mesh, ambient, contact and LOD writer used by the original maps."""
from Bake import *
import gzip
sys.path.insert(0,str(root/'Art'))
from Setbacks67 import encode,decode
from io import BytesIO
def delta(src,out):
 # Copy long byte spans from the original tile. Only new geometry instructions
 # and short unmatched literals are shipped, not a second copy of either map.
 lookup={src[i:i+12]:i for i in range(0,len(src)-11,2)}
 dif=bytearray();i=lit=0
 while i+12<=len(out):
  j=lookup.get(out[i:i+12])
  if j is None:i+=1;continue
  n=12
  while i+n+64<=len(out) and src[j+n:j+n+64]==out[i+n:i+n+64]:n+=64
  while i+n<len(out) and j+n<len(src) and src[j+n]==out[i+n]:n+=1
  if i>lit:dif.extend(struct.pack('<i',lit-i)+out[lit:i])
  dif.extend(struct.pack('<ii',n,j));i+=n;lit=i
 if lit<len(out):dif.extend(struct.pack('<i',lit-len(out))+out[lit:])
 return bytes(dif)
def pack(name,stockFolder):
 stock=Stock(stockFolder/(name+'.v67'))
 data=(root/'Production/PointRepairs/Survey'/(name+'Openings67.bytes')).read_bytes();count=struct.unpack_from('<H',data,4)[0];p=6; rows=[]
 for _ in range(count):
  k,m,x,z,y,w,h,yaw,n=struct.unpack_from('<BB6fH',data,p);p+=28; edits={}
  for ix,iy,iz,a,b in struct.iter_unpack('<3h2H',data[p:p+10*n]):
   tile=(ix//64,(iy+32)//64,iz//64)
   edits.setdefault(tile,[]).append((ix%64,(iy+32)%64,iz%64,a,b))
  p+=10*n;rows.append(((k,m,x,z,y,w,h,yaw),edits))
 assert p==len(data)
 base=12+6*1089**2+1280*1024
 for d in [2,2,3,6,6,6,4]:base+=4+4*d*struct.unpack_from('<i',stock.buf,base)[0]
 base+=4+struct.unpack_from('<i',stock.buf,base)[0]; starts={}
 while struct.unpack_from('<i',stock.buf,base)[0]!=-1:
  t,x,y,z,s,a,b,c,d,n=struct.unpack_from('<i4f5i',stock.buf,base)
  end=base+40+8*(a+b+c+d)+6*n
  if t==0:starts[(round(x/16),round((y+8)/16),round(z/16))]=(base,end)
  base=end
 # The Strip surveys overlap, but their unique edits are disjoint. Both
 # game types use every opening and pier, from one shared resource.
 for mode in ([None] if name=='Strip' else [0,1]):
  subset=rows if mode is None else [r for r in rows if r[0][1]&(1<<mode)]
  # Cross-tile features are admitted or rejected as an entire group.
  groups=[]
  for header,ed in subset:
   keys=set(ed); hits=[g for g in groups if keys&g[0]]
   group=(keys,[(header,ed)])
   for g in hits:group[0].update(g[0]);group[1].extend(g[1]);groups.remove(g)
   groups.append(group)
  out=BytesIO()
  def put(fmt,*x):out.write(struct.pack('<'+fmt,*x))
  put('4sqH',b'PD67',len(stock.buf),len(groups))
  for tiles,features in groups:
   put('HH',len(features),len(tiles))
   for head,e in features:put('B6f',head[0],*head[2:])
   for key in sorted(tiles):
    o,n=stock.tiles[key];a,b=starts[key]; original=stock.buf[a:b]
    g=decode(stock.buf[o:o+6*n])
    for _,e in features:
     for x,y,z,old,new in e.get(key,[]):
      assert g[x,y,z]==old;g[x,y,z]=new
    q=encode(g,key[0]*16,key[1]*16-8,key[2]*16)
    gz=gzip.compress(delta(original,q),6,mtime=0)
    put('qiii',a,b-a,len(q),len(gz));out.write(hashlib.sha256(original).digest());out.write(gz)
  key=name+('' if mode is None else 'Breach' if mode else 'Conquest')+'Repair67.bytes'
  (dest/key).write_bytes(out.getvalue());print(key,len(groups),len(out.getvalue()),flush=True)
if __name__=='__main__':
 for m in ['Wake','Strip']:pack(m,pathlib.Path(sys.argv[1]))
