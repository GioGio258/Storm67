"""Read back the saved Blender library and independently compare game placements."""
from pathlib import Path
# Run inside Blender after opening Art/67风云.blend, with no other file loaded.
import bpy, json, math
from mathutils import Vector
src=Path(bpy.data.filepath).resolve()
out=src.parents[1]/'Assets/Resources/Tide/Storm.json'
data=json.loads(out.read_text(encoding="utf-8-sig"))["models"]
groups={c.name:c for c in bpy.data.collections}
assert data and len(groups)==len(data) and set(groups)=={m["name"] for m in data}, "Model list differs from Storm.json"
bpy.context.view_layer.update()
boxes=0
count=0
worst=0
def verify3(x,y):
 global worst
 assert len(x)==len(y)==3
 delta=max(abs(a-b) for a,b in zip(x,y))
 worst=max(worst,delta)
 assert math.isfinite(delta) and delta<0.00002,(m["name"],j["key"],x,y,delta)
for m in data:
 g=groups[m['name']]
 origin=Vector(g["origin"])
 joints={o["joint"]:o for o in g.objects}
 assert len(joints)==len(g.objects)==len(m["joints"])
 for j in m["joints"]:
  ob=joints[j["key"]]
  assert ob.type=="MESH"
  # One closed cuboid occupies eight vertices and six faces, in authoring order.
  points=ob.data.vertices
  fs=ob.data.polygons
  assert len(points)==8*len(j["blocks"]) and len(fs)==6*len(j["blocks"])
  pivot=ob.matrix_world.translation-origin
  verify3((pivot.x,pivot.z,-pivot.y),j['pivot'])
  for b,item in enumerate(j["blocks"]):
   data3=[ob.matrix_world@points[b*8+k].co-origin for k in range(8)]
   assert all(math.isfinite(x) for v in data3 for x in v)
   a=[min(p[k] for p in data3) for k in range(3)]
   z=[max(p[k] for p in data3) for k in range(3)]
   x,y,t=[(a[i]+z[i])*.5 for i in range(3)]
   verify3((x,t,-y),item['p'])
   dims=[z[k]-a[k] for k in (0,2,1)]
   verify3(dims,item["s"])
   assert min(dims)>0 and all(math.isfinite(x) for x in dims)
   names={ob.data.materials[fs[6*b+n].material_index].name for n in range(6)}
   assert names=={item["c"]}, (m['name'],j['key'],b)
   boxes+=1
  count+=1
assert boxes>0 and count>0
print('S67_BLEND_OK models=%d joints=%d blocks=%d faces=%d maxDelta=%.9f'%(len(groups),count,boxes,boxes*6,worst))

# Independently recover identities from the source mesh import and the
# parameter permutation. A shared audio preset must never rename a model.
import ast,re
def literal(path,name):
    tree=ast.parse((src.parent/path).read_text(encoding="utf-8-sig"))
    for node in tree.body:
        if isinstance(node,ast.Assign) and node.targets[0].id==name:
            value=node.value
            if isinstance(value,ast.Call) and isinstance(value.func,ast.Attribute) and value.func.attr=='split':
                return ast.literal_eval(value.func.value).split()
            return ast.literal_eval(value)
    raise KeyError(name)
sourceNames=literal('ReadKits67.py','names')
keys=literal('KitBlocks67.py','KEYS')
order=literal('Tune67.py','order')
assert len(keys)==len(sourceNames)==len(set(keys))==20 and sorted(order)==list(range(12))
sourceMap=dict(zip(keys,sourceNames))
catalogue=(src.parents[1]/'Assets/Scripts/Loadout.cs').read_text(encoding='utf-8-sig')
catalogue=catalogue.split('[] armory={',1)[1].split('};',1)[0]
cards=re.findall(r'\("([^"]+)","([^"]+)","([^"]*)"\)',catalogue)
assert len(cards)==23 and len(set(key for key,title,kind in cards))==23
library=json.loads((src.parent/'Fit67.json').read_text(encoding='utf-8-sig'))
parts={model['name']:model['joints'][0]['blocks'] for model in data}
for slot,index in enumerate(order):
    key,label,kind=cards[slot]
    assert (key,label)==(keys[index],sourceNames[index]) and kind, (slot,key,label,keys[index],sourceNames[index])
    print('S67_ID slot=%02d model=%s title=%s'%(slot,key,label))
for k in (14,20,21,22):
    key,label,_=cards[k]
    assert sourceMap[key] in label,(k,key,label,sourceMap[key])
matched=0
for k in keys:
    targets=[k,k+'LOD'] if k+'LOD' in library else [k]
    for key in targets:
        actual=[box['p']+box['s']+[box['c']] for box in parts[key]]
        # The library stores five-decimal centres and dimensions. Blender
        # derives dimensions from both end vertices, hence one rounded unit.
        assert len(actual)>=len(library[key]) and (key in ('Fog','Gren','Bag','Depot') or len(actual)==len(library[key])),key
        for original,baked in zip(library[key],actual):
            assert original[6]==baked[6],key
            verify3(original[:3],baked[:3])
            verify3(original[3:6],baked[3:6])
        matched+=1
print('S67_ID_OK firearms=12 sourceModels=%d withLOD=%d equipment=%d'%(len(keys),matched,len(cards)))
