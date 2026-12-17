"""Sample visible surfaces in supplied editable Blender files. Keep only game-colour triangles in Logs."""
from pathlib import Path
import bpy, math, sys, json, hashlib, re, numpy as np
root=Path(__file__).resolve().parents[1]
src=Path(sys.argv[sys.argv.index('--')+1]) if '--' in sys.argv else Path("C:/ACG Blender")
out=root/'Logs'/'Shapes05'
out.mkdir(parents=True,exist_ok=True)
names=["G36","M4A1","P90","185KSK","SVCh","M250","MRAD","Raging Hunter","PW7A2","QBZ-192","AK4D","M87A1","加特林","Browning M2","Karambit","补给站","医疗包","烟雾弹","破片手雷","RPG-7"]
files=list((src/"战地风云6 枪械").rglob("*.blend"))+list((src/"战地风云6 投掷物与支援装备").glob("*.blend"))
def digest(f):
    with f.open("rb") as stream:return hashlib.file_digest(stream,'sha256').hexdigest() if hasattr(hashlib,'file_digest') else hashlib.sha256(stream.read()).hexdigest()
def get(data,field,d,dtype=np.float32):
    a=np.empty(len(data)*d,dtype)
    data.foreach_get(field,a)
    return a.reshape(-1,d)
def surface(id,path):
    before=digest(path)
    bpy.ops.wm.open_mainfile(filepath=str(path),load_ui=False,use_scripts=False)
    sc=bpy.context.scene
    deps=bpy.context.evaluated_depsgraph_get()
    imgs=[np.full((128,128,3),124,dtype='uint8')]
    lookup={None:0}
    def texture(m):
        if not m:return 0
        if m.name in lookup:return lookup[m.name]
        cand=[]
        if m.node_tree:
            for node in m.node_tree.nodes:
                if node.type!='TEX_IMAGE' or not node.image:continue
                pic=node.image
                if pic.colorspace_settings.name=='Non-Color' or re.search(r'normal|noise|roughness|_mask|_nm|_ao|法线|遮罩|_n\.|_r\.',pic.name,re.I):continue
                if pic.size[0]<16 or pic.size[1]<16:continue
                cand.append(pic)
        if cand:
            pic=cand[0]
            key='img.'+pic.name
            if key in lookup:
                lookup[m.name]=lookup[key]
                return lookup[key]
            w,h=pic.size[:]
            arr=np.zeros(w*h*4,dtype=np.float32)
            pic.pixels.foreach_get(arr)
            mat=arr.reshape(h,w,4)[np.arange(128)[:,None]*h//128,np.arange(128)*w//128,:3]
            col=np.uint8(np.clip(mat*255,0,255))
            del arr
            lookup[key]=len(imgs)
        else:
            c=np.asarray(m.diffuse_color[:3])
            col=np.broadcast_to(np.uint8(np.clip(c,0,1)**.46*255),(128,128,3)).copy()
        lookup[m.name]=len(imgs);imgs.append(col)
        return len(imgs)-1
    rows=[]
    for o in sc.objects:
        if o.name.lower().startswith(('cha000','icosphere','plane')):continue
        if o.type!='MESH' or o.hide_render or not len(o.data.polygons):continue
        if len(o.data.polygons)<4 and 'plane' in o.name.lower():continue
        if o.users_collection and all(c.hide_render for c in o.users_collection):continue
        ob=o.evaluated_get(deps)
        m=ob.to_mesh()
        m.calc_loop_triangles()
        p=get(m.vertices,'co',3)
        mat=np.array(ob.matrix_world,dtype=np.float32)
        world=p@mat[:3,:3].T+mat[:3,3]
        loop=get(m.loops,'vertex_index',1,np.int32).reshape(-1)
        ix=get(m.loop_triangles,'loops',3,np.int32)
        tri=world[loop[ix]]
        uv=m.uv_layers.active
        tuv=get(uv.data,'uv',2)[ix] if uv else np.zeros((len(ix),3,2),np.float32)
        ids=[texture(s.material) for s in ob.material_slots] or [0]
        face=np.asarray(ids,dtype=np.int32)[np.minimum(get(m.loop_triangles,'material_index',1,np.int32).reshape(-1),len(ids)-1)]
        rows.append((tri,tuv,face))
        ob.to_mesh_clear()
    assert rows,id
    triangles,uv,material=[np.concatenate(group,axis=0) for group in zip(*rows)]
    cloud=triangles.reshape(-1,3)
    print("S67_SHAPE",id,"meshes",len(rows),"tri",len(triangles),"mats",len(imgs)-1,
          "lo",np.round(cloud.min(0),3),"hi",np.round(cloud.max(0),3),"span",np.round(np.ptp(cloud,axis=0),3),flush=True)
    np.savez(out/('%02d'%id),p=triangles,uv=uv,tex=np.array(imgs),m=material)
    assert before==digest(path)
for i,label in enumerate(names):
    options=[p for p in files if p.stem.lower().endswith(label.lower())]
    assert len(options)==1,(label,len(options))
    surface(i,options[0])
print('S67_KITS_OK',len(names),flush=True)
