import struct,pathlib,re,subprocess,sys,json,os,tempfile,mmap,io,bisect,math
import numpy as np
from scipy.interpolate import LinearNDInterpolator
from scipy.ndimage import distance_transform_edt
from scipy.spatial.transform import Rotation
from PIL import Image
f=pathlib.Path(sys.argv[1]).resolve()
with tempfile.TemporaryFile() as plain:
    subprocess.run(['zstd','-dq','-c',str(f)],stdout=plain,check=True)
    d=mmap.mmap(plain.fileno(),0,access=mmap.ACCESS_READ)
    assert d[:17]==b'BLENDER17-01v0502'
    blocks={}; occurrences={}; kinds={}; o=17
    while o+32<=len(d):
        c,sd,ptr,size,n,p=struct.unpack_from('<4sIQQII',d,o);o+=32
        if c==b'ENDB': break
        assert size>=0 and size+o<=len(d),(c,o,size)
        c=c.rstrip(b'\x00').decode('ascii','replace')
        blocks[ptr]=(c,o,size,n,sd)
        occurrences.setdefault(ptr,[]).append(blocks[ptr])
        kinds.setdefault(c,[]).append((ptr,o,size,n,sd))
        o+=size
    if False and 'TEST' in kinds:
        _,o,sz,_,_=kinds['TEST'][0];w,h=struct.unpack_from('<II',d,o)
        if sz==w*h*4+8:Image.frombytes('RGBA',(w,h),d[o+8:o+sz]).transpose(Image.Transpose.FLIP_TOP_BOTTOM).save(f.parent.parent/(f.name+'.preview.png'))
    _,o,sz,_,_=kinds['DNA1'][0]
    x=d[o:o+sz]; k=0
    def tag(v):
        global k
        assert x[k:k+4]==v,(x[k:k+4], v)
        k+=4
    def read(fmt):
        global k
        out=struct.unpack_from('<'+fmt,x,k);k+=struct.calcsize(fmt);return out
    def strings():
        global k
        n,=read('I');a=[]
        for _ in range(n):
            b=x.index(0,k);a.append(x[k:b].decode('utf-8','replace'));k=b+1
        k=(k+3)&~3
        return a
    tag(b'SDNA');tag(b'NAME');names=strings();tag(b'TYPE');types=strings();tag(b'TLEN');lengths=read('H'*len(types));k=(k+3)&~3
    tag(b'STRC');nd,=read('I');table=[]; fields={}
    for j in range(nd):
        t,count=read('HH');name=types[t];table.append(name);off=0;entries={}
        for _ in range(count):
            u,i=read('HH');n=names[i];ptr=n.startswith('*') or n.startswith('(*')
            dims=re.findall(r'\[(\d+)\]',n);total=(8 if ptr else lengths[u])
            for c in dims:total*=int(c)
            nn=n.split('[')[0].lstrip('*');entries[nn]=(off,total,types[u],ptr);off+=total
        fields[name]=entries
        if off!=lengths[t]: print('padding size',name,off,lengths[t],file=sys.stderr)
    def dat(addr,t,n,fmt=None):
        if n not in fields[t]: return None
        o,L,_,ptr=fields[t][n]
        if fmt:
            out=struct.unpack_from('<'+fmt,d,addr+o)
            return out[0] if len(out)==1 else [round(v,5) if isinstance(v,float) else v for v in out]
        return d[addr+o:addr+o+L].split(b'\0')[0].decode('utf-8','replace')
    def ID(o,t):
        return dat(o+fields[t]['id'][0],'ID','name')
    def ptr_name(p):
        b=blocks.get(p)
        return ID(b[1],table[b[4]]) if b and 'id' in fields[table[b[4]]] else str(p)
    def lb(o,t,n):
        v=fields[t].get(n)
        return dat(o+v[0],'ListBase','first','Q') if v else None
    def list_at(first,t):
        seen=set()
        while first and first not in seen:
            seen.add(first); item=blocks.get(first)
            if not item:break
            o=item[1]; yield o
            first=dat(o,t,'next','Q')
    edge=(1089//2)
    prefix='wake' if '威克岛' in f.name else 'strip'
    # Register on the game's documented interface frame, not on an old height field.
    ox,oz,baseline,a,k=(192,-155,101.0018,0,.75) if prefix=='wake' else (-79,-177.82337649,49.86,45,1)
    cs=math.cos(math.radians(a)); sn=math.sin(math.radians(a))
    def register(p):
        p=np.asarray(p).copy();dx=p[...,0]-ox;dz=p[...,1]-oz
        p[...,0]=(cs*dx+sn*dz)*k
        p[...,1]=(-sn*dx+cs*dz)*k
        p[...,2]-=baseline
        return p
    idends=sorted([b[1] for b in blocks.values() if b[0] not in ('DATA','DNA1','TEST','GLOB')])
    def local(ptr,lo,hi):
        if not ptr:return None
        a=occurrences.get(ptr,[])
        found=[v for v in a if lo<=v[1]<hi]
        return found[0] if found else (a[0] if len(a)==1 else None)
    def floatattr(mesh,match,dim,count=None):
        lo=mesh;nexti=bisect.bisect_right(idends,lo);hi=idends[nexti] if nexti<len(idends) else len(d)
        off=mesh+fields['Mesh']['attribute_storage'][0]
        q=local(dat(off,'AttributeStorage','dna_attributes','Q'),lo,hi)
        if not q:return None
        for i in range(q[3]):
            at=q[1]+24*i
            name=local(dat(at,'Attribute','name','Q'),lo,hi)
            if not name or d[name[1]:name[1]+name[2]].split(b'\0')[0].decode(errors='replace')!=match:continue
            a=local(dat(at,'Attribute','data','Q'),lo,hi)
            if not a or a[2]!=32:continue
            n=dat(a[1],'AttributeArray','size','q')
            raw=local(dat(a[1],'AttributeArray','data','Q'),lo,hi)
            if not raw or raw[2]!=n*dim*4 or count is not None and n!=count:continue
            return np.frombuffer(d,dtype='<f4' if match!='.corner_vert' else '<i4',count=n*dim,offset=raw[1]).reshape(-1,dim)
    def world_positions(p,obj):
        y=dat(obj,'Object','size','3f')
        if y is None:return p
        mode=dat(obj,'Object','rotmode','h')
        quat=dat(obj,'Object','quat','4f')
        if mode==0:
            rot=Rotation.from_quat([quat[1],quat[2],quat[3],quat[0]]) if abs(sum(k*k for k in quat)-1)<.06 else Rotation.identity()
        elif mode==1: rot=Rotation.from_euler('xyz',dat(obj,'Object','rot','3f'))
        else:rot=Rotation.from_euler('xyz',dat(obj,'Object','rot','3f'))
        return rot.apply(p*np.array(y))+np.array(dat(obj,'Object','loc','3f'))
    materials={}
    def source_image(mesh):
        m=blocks.get(dat(mesh,'Mesh','mat','Q'))
        if not m or m[2]<8:return None
        ptr=struct.unpack_from('<Q',d,m[1])[0];mi=blocks.get(ptr)
        if not mi:return None
        if ptr in materials:return materials[ptr]
        mats=mi[1]
        tree=blocks.get(dat(mats,'Material','nodetree','Q')) if 'nodetree' in fields['Material'] else None
        if not tree:return None
        for o in list_at(lb(tree[1],'bNodeTree','nodes'),'bNode'):
            if dat(o,'bNode','idname')!='ShaderNodeTexImage':continue
            ib=blocks.get(dat(o,'bNode','id','Q'))
            if not ib:continue
            im=ib[1]
            pack=blocks.get(dat(im,'Image','packedfile','Q'))
            if not pack:
                group=blocks.get(lb(im,'Image','packedfiles'))
                if group:pack=blocks.get(dat(group[1],'ImagePackedFile','packedfile','Q'))
            if not pack:continue
            payload=blocks.get(dat(pack[1],'PackedFile','data','Q'))
            if not payload or payload[2]<100:continue
            try:
                a=np.asarray(Image.open(io.BytesIO(d[payload[1]:payload[1]+payload[2]])).convert('RGB'))
            except Exception:
                continue
            materials[ptr]=a
            return a
    N=1089;H=np.full((N,N),np.nan,np.float32);A=np.zeros((N,N,3),np.uint8)
    groups=[];center=[];texture_hits=0
    bounds={}
    categories=[
        ('terminal',r'aircontrol|mil_radarbunker|airport|radardome|radardishlarge'),
        ('hotel',r'paradise_hotel|lvhotel|wuu_olympus_core|wuu_olympus_lobby'),
        ('hall',r'concretehangarwall|warehousewall|hangarroof|paviliondome|olympusplazaroof'),
        ('bridge',r'walkbridge|(^|_)bridge_|culvert|tunnelconcrete'),
        ('round',r'silooil|oilwell|coolingtower|fueltank|storagetank'),
        ('port',r'shippingcontainer|cargo|wreck.*hull|barges|bollard|breakwater'),
        ('facade',r'facade|building|lowrise|outbuilding|house|residential|barracks|storagewall|concreteshed|storefront'),
        ('road',r'roadbarrier|asphaltbroken|asphaltchunks|trafficstreet|trafficsignal|roadedge|streetlamp'),
        ('trees',r'palmcoconut|fanpalm|palmdwarf|broadleafurban|cypress'),
        ('public',r'planter|bench|lamp|statue|fountain|gazebo|archway|signwall'),
        ('yard',r'sandbag|militarycrate|concretebarrier|retainingwall|fencemetal|concretewall|rubblestone')
    ]
    for ptr,ob,_,_,ot in kinds.get('OB',[]):
        if dat(ob,'Object','type','h')!=1:continue
        key=ID(ob,'Object')
        mp=dat(ob,'Object','data','Q')
        ms=blocks.get(mp)
        if not ms or ms[0]!='ME':continue
        mesh=ms[1]
        n=dat(mesh,'Mesh','totvert','i')
        if not 2<n<5_000_000:continue
        isground=re.fullmatch(r'OBT-?\d+_-?\d+(?:\.\d+)?',key)
        x,z,y=dat(ob,'Object','loc','3f')
        if isground:
            p=floatattr(mesh,'position',3,n)
            if p is None:continue
            p=register(world_positions(p,ob));x0,z0=np.maximum(np.ceil(p[:,:2].min(0)).astype(int),-edge);x1,z1=np.minimum(np.floor(p[:,:2].max(0)).astype(int),edge)
            if x1<=x0 or z1<=z0:continue
            xg,zg=np.meshgrid(np.arange(x0,x1+1,dtype=np.float32),np.arange(z0,z1+1,dtype=np.float32))
            interp=LinearNDInterpolator(p[:,:2],p[:,2])
            core=H[z0+edge:z1+edge+1,x0+edge:x1+edge+1]
            height=interp(xg,zg).astype('float32')
            ok=np.isfinite(height);core[ok]=height[ok]
            groups.append([key[2:],int(n),int(ok.sum())])
            try:
                uv=floatattr(mesh,'UVMap',2)
                if uv is None:uv=floatattr(mesh,'UVMap.001',2)
                corners=floatattr(mesh,'.corner_vert',1)
                pixels=source_image(mesh)
                if uv is None or corners is None or len(uv)!=len(corners) or pixels is None:continue
                corners=corners.flatten()
                if corners.min()<0 or corners.max()>=len(p):continue
                each=np.zeros((n,2));each[corners]=uv
                transform=LinearNDInterpolator(p[:,:2],each)
                uv=transform(xg,zg)
                ok&=np.isfinite(uv[...,0]);uv=np.clip(np.nan_to_num(uv),0,.999999)
                tex=pixels[np.intp((.999999-uv[...,1])*pixels.shape[0]),np.intp(uv[...,0]*pixels.shape[1])]
                area=A[z0+edge:z1+edge+1,x0+edge:x1+edge+1];area[ok]=tex[ok];texture_hits+=int(ok.sum())
            except (KeyError,IndexError,ValueError):
                continue
            continue
        x,z,y=register([x,z,y]);
        if abs(x)>556 or abs(z)>550:continue
        key=key[2:].lower()
        if key.startswith(('fx','decal','cableset','lfx','carrier','de_')):continue
        cat=next((c for c,m in categories if re.search(m,key)),None)
        if not cat:continue
        if mp not in bounds:
            raw=floatattr(mesh,'position',3,n)
            bounds[mp]=np.asarray([raw.min(0),raw.max(0)]) if raw is not None else None
        b=bounds[mp]
        if b is None:continue
        ends=register(world_positions(np.asarray([[a,c,e] for a in b[:,0] for c in b[:,1] for e in b[:,2]]),ob))
        lo=ends.min(0);hi=ends.max(0)
        center.append([cat,key.split('_')[:5],*(list(lo[[0,1,2]])+list(hi[[0,1,2]])),n])
    m=np.isfinite(H);print(prefix,'tiles',len(groups),'covered',int(m.sum()),'textured',texture_hits,'features',len(center),flush=True)
    if m.sum()<10000:raise ValueError("terrain coverage")
    if (~m).any():
        dist,near=distance_transform_edt(~m,return_indices=True);H=H[tuple(near)]
        if prefix=='wake':H=np.where(dist>18,np.minimum(H,-4.25)-np.minimum(dist*.09,14),H)
    np.savez_compressed(prefix+'-reference.npz',height=H,coverage=m,color=A)
    pathlib.Path(prefix+'-reference-objects.json').write_text(json.dumps({'tiles':groups,'objects':center},separators=(',',':')))
