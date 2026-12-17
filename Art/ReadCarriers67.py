"""Blender background pass: use only the artist's carrier collection, never save the source."""
import bpy,sys,mathutils,numpy as np,json
from pathlib import Path
dst=Path(sys.argv[-1]);dst.mkdir(exist_ok=True,parents=True)
rows=[]
with (dst/'deck.bin').open('wb') as stream:
    for ob in bpy.data.collections['航母 Carriers'].objects:
        if ob.type!='MESH' or ob.hide_render:continue
        mesh=ob.data
        mesh.calc_loop_triangles()
        p=np.empty(len(mesh.vertices)*3,np.float32)
        mesh.vertices.foreach_get('co',p)
        m=np.array(ob.matrix_world,dtype=np.float32)
        p=(p.reshape(-1,3)@m[:3,:3].T+m[:3,3]-[192.,-155.,101.0018])*[.75,.75,1.]
        p=np.ascontiguousarray(p[:,[0,2,1]],dtype=np.float32)
        tris=np.empty(len(mesh.loop_triangles)*3,np.int32);mesh.loop_triangles.foreach_get('vertices',tris)
        rows.append([ob.name,stream.tell(),len(p),len(tris)//3,m[:2,:2].tolist(),[m.name for m in ob.material_slots][:8]])
        stream.write(p.tobytes());stream.write(tris.tobytes())
(dst/'deck.json').write_text(json.dumps(rows,ensure_ascii=False),'utf8')
print('S67_CARRIERS',len(rows),sum(x[3] for x in rows))
