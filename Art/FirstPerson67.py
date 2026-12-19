"""Blender 5.x background export. Read only the five supplied local character meshes.

blender -b --factory-startup --disable-autoexec --python-exit-code 1 \
    -P Art/FirstPerson67.py -- <Blender预览> <Assets/StreamingAssets/LocalBody67.pack>
"""
from collections import defaultdict
from pathlib import Path
import sys
import bpy
import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
from ActorPack67 import mesh, write_pack

# Prefer the corrected travel rig. Its right boot and ankle use the same rest
# coordinates as the base character but the artist repaired the weight groups.
FILES = {
    "Citlali": ("茜特拉莉-夏日", "茜特拉莉_夏日_mesh"),
    "Chinatsu": ("千夏-午后茶歇", "千夏皮肤_mesh"),
    "Maiden": ("少女", "少女_mesh"),
    "Vanessa": ("沃雅妮莎", "沃雅妮莎_mesh"),
    "Vesna": ("薇斯纳", "薇斯纳_mesh"),
}
# The shared animation clips are absolute, not hierarchical. Merge helper joints
# onto the closest animated parent *before* retaining the four greatest weights.
ARM = ["肩", "腕", "腕捩", "ひじ", "手捩", "手首", "親指０", "親指１", "親指２"]
ARM += [finger + "指" + n for finger in "人中薬小" for n in "１２３"]
LEG = ["足", "足D", "ひざ", "ひざD", "足首", "足首D", "足先EX"]
TRUNK = ["腰", "下半身", "上半身", "上半身2", "首", "頭"]
ARMS = [s + name for s in "左右" for name in ARM]
LEGS = [s + name for s in "左右" for name in LEG]
CORE = set(TRUNK + ARMS + LEGS)
# Blender character faces -Y. The determinant is negative, so reverse winding.
TO_UNITY = np.array([[-1., 0., 0.], [0., 0., 1.], [0., -1., 0.]])


def column(seq, property_name, width=1, dtype=np.float32):
    raw = np.empty(len(seq) * width, dtype=dtype)
    seq.foreach_get(property_name, raw)
    return raw.reshape(-1, width) if width > 1 else raw


def import_character(pack, base, actor, stem, object_name):
    src = base / (stem + ".blend")
    if actor == "Citlali":
        gait = base / "茜特拉莉-夏日 移动动作" / "茜特拉莉-夏日 战地6移动动作.blend"
        if gait.is_file():
            src = gait
    bpy.ops.wm.open_mainfile(filepath=str(src), load_ui=False, use_scripts=False)
    obj = bpy.context.scene.objects[object_name]
    rig = obj.find_armature()
    bones = rig.data.bones
    bind = {k: TO_UNITY @ (rig.matrix_world @ bones[k].head_local) for k in TRUNK + ARMS + LEGS if k in bones}
    for s in "左右":
        for k in ("足D", "ひざD", "足首D", "手首", "ひじ", "中指１"):
            if s + k not in bind:
                raise ValueError(f"{actor}: missing {s}{k}")
    geo = obj.data  # rest geometry, independent of the active action and timeline
    geo.calc_loop_triangles()
    mat = np.array(obj.matrix_world)
    basis = TO_UNITY @ mat[:3, :3]
    vertices = column(geo.vertices, "co", 3) @ basis.T + TO_UNITY @ mat[:3, 3]
    normals = column(geo.corner_normals, "vector", 3) @ np.linalg.inv(basis)
    normals /= np.maximum(1.e-8, np.linalg.norm(normals, axis=1, keepdims=True))
    uv = column(geo.uv_layers["UVMap"].data, "uv", 2)
    loop_ids = column(geo.loops, "vertex_index", dtype=np.int32)
    corners = column(geo.loop_triangles, "loops", 3, np.int32)[:, [0, 2, 1]]
    ids = loop_ids[corners]
    materials = column(geo.loop_triangles, "material_index", dtype=np.int32)

    aliases = {}
    for group in obj.vertex_groups:
        parent = bones.get(group.name)
        if parent is None:
            continue  # MMD edge, morph and physics groups are not skin influences
        while parent and parent.name not in CORE:
            parent = parent.parent
        aliases[group.index] = parent.name if parent else "下半身"
    skin = []
    proportions = np.zeros((len(vertices), 2))
    hand = set(ARMS) - {"左肩", "右肩"}
    for i, vert in enumerate(geo.vertices):
        weights = defaultdict(float)
        for g in vert.groups:
            if g.group in aliases and g.weight > .00001:
                weights[aliases[g.group]] += g.weight
        total = sum(weights.values())
        if total < .0001:
            weights["下半身"] = total = 1.
        for bone in weights:
            weights[bone] /= total
            if bone in hand:
                proportions[i, 0] += weights[bone]
            if bone in ("頭", "首"):
                proportions[i, 1] += weights[bone]
        skin.append(weights)

    hip = .5 * (bind["左足D"] + bind["右足D"])
    neck = bind["首"][1]
    # Project the garment drape onto the two thigh chains. Front pleats travel
    # with raised knees while the back of long coats is free to trail the hips.
    def cloth(i):
        x, y, z = vertices[i] - hip
        original = skin[i]
        if y > .075 or any(b in LEGS for b in original):
            return original
        forward = np.clip((z + .11) / .16, 0, 1)
        follow = np.clip((.081 - y) / .136, 0, 1) * (.17 + .83 * forward)
        right = np.clip(.5 + x / .13, 0, 1)
        # Long ribbons should fold when the hips lower. Pin the lowest hem to
        # a floor-relative joint instead of following the pelvis below ground.
        hem = np.clip((-y - .30) / .38, 0, 1)
        hem = hem * hem * (3 - 2 * hem)
        return {"下半身": (1 - follow) * (1 - hem), "衣摆": hem,
                "左布": (1 - hem) * follow * (1 - right), "右布": (1 - hem) * follow * right}

    arms = (proportions[ids, 0] > .43).all(1)
    torso = (~arms & (proportions[ids, 1] < .4).all(1) &
             (vertices[ids, 1] < neck).all(1) & (proportions[ids, 0] < .64).all(1))
    # Keep original garment silhouettes and UV seams. Drop auxiliary highlight
    # passes, hair, face layers and props, which belong outside the eye view.
    parts = [[], []]
    totals = []
    for mode, visible in enumerate((arms, torso)):
        batches = defaultdict(list)
        skeleton = {k: bind[k] for k in TRUNK + (ARMS if mode == 0 else LEGS) if k in bind}
        if mode:
            skeleton.update({"左布": bind["左足D"], "右布": bind["右足D"], "衣摆": hip})
        for j, material in enumerate(geo.materials):
            selection = np.flatnonzero(visible & (materials == j))
            if len(selection) == 0 or not material:
                continue
            name = material.name
            if name.startswith(("髮", "前髪", "前髮", "翼", "麦克风", "头饰", "照れ", "颜")):
                continue
            if name.endswith(("+", "内", "s", "s2")):
                continue
            if actor == "Citlali" and name == "肌2":
                continue  # duplicate hand surface, avoid coplanar flicker
            image = next((node.image for node in material.node_tree.nodes
                          if node.type == "TEX_IMAGE" and node.image and node.image.name.endswith(".png")), None)
            if image is None or not image.packed_file:
                raise ValueError(f"{actor} {name} needs a packed albedo")
            batches[image.name].append(selection)
        for image, rows in batches.items():
            data = bpy.data.images[image].packed_file.data
            image_id = pack.image((actor, image), data)
            loops = corners[np.concatenate(rows)].ravel()
            # Index corners by vertex and UV to retain split seams and normals.
            keys = np.column_stack((loop_ids[loops], uv[loops], normals[loops].round(5)))
            _, chosen, faces = np.unique(keys, axis=0, return_index=True, return_inverse=True)
            chosen = loops[chosen]
            iv = loop_ids[chosen]
            weights = []
            for i in iv:
                influences = cloth(i) if mode else skin[i]
                mapped = defaultdict(float)
                for b, w in influences.items():
                    if b not in skeleton:
                        b = "上半身2" if b in ARMS else "下半身"
                    mapped[b] += w
                weights.append(mapped)
            key = ("Garment/" if mode else "Hands/") + actor + "/" + image
            parts[mode].append(mesh(key, image_id, vertices[iv], normals[chosen], uv[chosen], faces,
                                    skeleton, weights))
        totals.append(sum(len(selection) for group in batches.values() for selection in group))
    if min(totals) < 1500:
        raise ValueError(f"{actor}: incomplete geometry {totals}")
    pack.character(actor, *parts)
    print("S67_CHARACTER", actor, src.name, "hands/body", totals, flush=True)


def main(args):
    root, target = map(Path, args)
    if target.name != "LocalBody67.pack":
        raise ValueError("Local models must stay in the git-ignored LocalBody67.pack")
    def populate(pack):
        for actor, (stem, name) in FILES.items():
            import_character(pack, root, actor, stem, name)
    write_pack(target, populate)


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:])
