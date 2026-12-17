"""Read the two supplied .blend scenes, preserving transforms, per-face colours and packed surface UVs.
The unpacked working set stays under Logs. No writes in the artist's input directory."""
from pathlib import Path
import bpy,sys,numpy as np,mathutils,json,re,hashlib,time
from collections import Counter
idx=int(sys.argv[sys.argv.index('--')+1])
root=Path(__file__).resolve().parents[1]
src=Path(bpy.data.filepath)
dest=root/'Logs'/('input%d'%idx);dest.mkdir(exist_ok=True,parents=True)
t=time.time()
def info(*a):print('SCENERY',idx,*a,flush=True)
def arr(c,name,n=1,kind=np.float32):
    z=np.empty(len(c)*n,dtype=kind)
    c.foreach_get(name,z)
    return z.reshape((-1,n))
def seq(a):
    i=fp.tell()
    fp.write(np.ascontiguousarray(a).tobytes())
    return [i,a.dtype.str,list(a.shape)]
images=[]
unique={}
materials=[]
slots={}
def image_id(im):
    if im.name not in unique:
        if im.packed_file:
            data=im.packed_file.data
            entry=[fp.tell(),'file',len(data),data[:8].hex()]
            fp.write(data)
        else:
            info('image without packed pixels',im.name)
            return -1
        unique[im.name]=len(images)
        images.append([im.name,entry])
    return unique[im.name]
def get_material(m):
    if m is None:return -1
    if m in slots:return slots[m]
    image=-1
    if m.node_tree:
        for node in m.node_tree.nodes:
            if node.type!='TEX_IMAGE' or not node.image or node.image.colorspace_settings.name=='Non-Color':continue
            if re.search('normal|noise|roughness|_mask|_nm|_ao|法线|遮罩',node.image.name,re.I):continue
            image=image_id(node.image)
            if image>=0:break
    slots[m]=len(materials)
    materials.append([m.name,image, list(m.diffuse_color[:3])])
    return slots[m]
def export_mesh(m):
    pos=arr(m.vertices,'co',3)
    v=arr(m.loops,'vertex_index',1,np.int32).reshape(-1)
    m.calc_loop_triangles()
    loops=arr(m.loop_triangles,'loops',3,np.int32)
    slots=arr(m.loop_triangles,'material_index',1,np.int32).astype(np.int16).reshape(-1)
    uv=m.uv_layers.active
    tex=arr(uv.data,'uv',2)[loops] if uv else np.zeros((0,3,2),np.float32)
    return [seq(pos),seq(v[loops]),seq(tex),seq(slots)]
layer={o.name:c.name for c in bpy.data.collections for o in c.objects}
scene=bpy.context.scene
objects=[]
unique_meshes={}
types=Counter();fail=Counter();lt=0
info('start',src.name,scene.name,len(scene.objects))
with (dest/'survey.bin').open('wb') as fp:
    for o in scene.objects:
        types[o.type]+=1
        if o.type!='MESH':continue
        if o.hide_render or not len(o.data.polygons):fail['not visible']+=1;continue
        b=np.asarray([tuple(o.matrix_world@mathutils.Vector(p)) for p in o.bound_box])
        lo=b.min(axis=0);hi=b.max(axis=0)
        cat=layer.get(o.name,'')
        terrain=cat.startswith('地形') or re.fullmatch(r'T-?\d+_-?\d+(\.\d+)?',o.name)
        if cat.startswith('水面'):fail['water']+=1;info('water',lo,hi);continue
        if not terrain and cat not in ('场景物件','gameplay','conquest','all_mp_inclusion',''):
            fail['mode variant']+=1;continue
        if not terrain and (max(hi-lo)>580 or re.match('fxm_|cableset_|decal_|de_com_|ob_fx_|waterscreenplane|fx_',o.name,re.I)):
            fail['non-physical']+=1;continue
        k=o.data.name
        if k not in unique_meshes:unique_meshes[k]=export_mesh(o.data)
        mats=[get_material(s.material) for s in o.material_slots]
        objects.append([o.name,k,cat,list(lo)+list(hi),np.array(o.matrix_world).tolist(),mats])
        if len(objects)%5000==0:info(len(objects),'objects',len(unique_meshes),'meshes',fp.tell()//1048576,'MiB')
manifest=dict(source=src.name,signature=hashlib.sha256(src.read_bytes()).hexdigest(),scene=scene.name,
              totals=types,ignored=fail,materials=materials,images=images,meshes=unique_meshes,objects=objects,
              properties={k:str(scene.get(k))[:320] for k in scene.keys()})
(dest/'survey.json').write_text(json.dumps(manifest,ensure_ascii=False,separators=(',',':')),encoding='utf-8')
info('DONE',len(objects),len(unique_meshes),len(materials),len(images),'skipped',dict(fail),'seconds',round(time.time()-t,2))
