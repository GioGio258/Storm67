"""Bake the supplied Karambit 1P scene, without writing to the source project.

blender --background --factory-startup --disable-autoexec --python-exit-code 1
        --python Art/Karambit67.py -- path/to/source.blend path/to/LocalBlade67.pack
Only the rigid knife, two surface maps, sampled grip landmarks and four short
cues are needed. The scene's reference character never enters the game.
"""
from pathlib import Path
import math
import sys
import struct
import wave
import bpy
from mathutils import Matrix

sys.path.insert(0, str(Path(__file__).resolve().parent))
from BladePack67 import write_blade


def geometry(knife):
    mesh = knife.data
    mesh.calc_loop_triangles()
    uv = mesh.uv_layers.active.data
    vertices, indices, ids = [], [], {}
    for tri in mesh.loop_triangles:
        for i in reversed(tri.loops):
            v = mesh.vertices[mesh.loops[i].vertex_index]
            n = mesh.corner_normals[i].vector
            row = (*v.co.xy, -v.co.z, *n.xy, -n.z, *uv[i].uv)
            if row not in ids:
                ids[row] = len(vertices)
                vertices.append(row)
            indices.append(ids[row])
    images = {}
    for node in mesh.materials[0].node_tree.nodes:
        if node.type != "TEX_IMAGE" or not node.image:
            continue
        img = node.image
        images["normal" if img.colorspace_settings.is_data else "surface"] = img.packed_file.data
    if set(images) != {"normal", "surface"}:
        raise ValueError("Missing packed blade surface")
    return vertices, indices, images


def performance(scene, knife, rig):
    if scene.render.fps != 60 or scene.frame_end != 453:
        raise ValueError("Expected the supplied 60 fps / 453 frame montage")
    flip = Matrix.Diagonal((1.0, 1.0, -1.0, 1.0))
    samples = []
    bones = []
    for side in ["Left", "Right"]:
        names = ["Hand", "ForeArm"]
        for finger in ["Index", "Middle", "Ring", "Pinky", "Thumb"]:
            names.extend("Hand" + finger + str(n) for n in range(1, 5))
        bones.extend(rig.pose.bones[side + name] for name in names)
    for frame in range(1, 454):
        scene.frame_set(frame)
        view = flip @ scene.camera.matrix_world.inverted()
        space = view @ rig.matrix_world
        pose = view @ knife.matrix_world @ flip
        samples.append((pose.translation, pose.to_quaternion(), [space @ b.head for b in bones]))

    # The last inspection strip is an additive clip played as absolute values
    # in the source timeline. Its final transform is the reference, not a pose.
    # Translate in camera space, rotate in the rest weapon's frame. Carry the
    # wrist and each gripping digit in handle space while the off-hand returns.
    idle, held, end = samples[0], samples[219], samples[273]
    def local(row, i):
        return row[1].inverted() @ (row[2][i] - row[0])

    for n in range(54):
        delta, turn, _ = samples[220 + n]
        t = n / 53
        w = t*t*(3-2*t)
        point = idle[0] + delta - end[0]
        q = (idle[1] @ end[1].inverted() @ turn).normalized()
        pts = [a.lerp(b, w) for a, b in zip(held[2], idle[2])]
        for i in range(22, 44):
            if i != 23:
                pts[i] = point + q @ local(held, i).lerp(local(idle, i), w)
        pts[23] += (pts[22] - held[2][22].lerp(idle[2][22], w)) * .38
        samples[220+n] = point, q, pts

    # Align endpoints in short ease windows rather than blending unrelated
    # attack clips. Index positions in the pack stay aligned to source frames.
    for last in (13, 67, 80, 116, 129, 220, 274, 365):
        a, b = samples[last-1], samples[last]
        angle = a[1].rotation_difference(b[1]).angle
        print("JOIN", last, round((a[0]-b[0]).length, 4), round(math.degrees(min(angle, math.tau-angle)), 2))
        if last not in (220, 13, 67, 116):
            continue
        end_delta = a[1].inverted() @ b[1]
        for k in range(4):
            v, r, pts = samples[last-4+k]
            t = (k+1)*.2
            w = t*t*(3-2*t)
            turn = r.slerp(r @ end_delta, w)
            origin = v+(b[0]-a[0])*w
            for i in range(44):
                if i in (23,) or i<22:
                    pts[i] += (b[2][i] - a[2][i])*w
                else:
                    offset = r.inverted() @ (pts[i]-v)
                    pts[i] = origin + turn @ (offset + (local(b,i)-local(a,i))*w)
            samples[last-4+k] = origin, turn, pts
    # The first keyed swing originally moves the wrist by 8 cm in one
    # sample. Ease into that impulse over seven samples in grip space.
    start = samples[13]
    for k in range(1, 8):
        row = samples[13+k]
        v = k/8
        w = v*v*(3-2*v)
        center = start[0].lerp(row[0], w)
        rot = start[1].slerp(row[1], w)
        hand = [a.lerp(b, w) for a,b in zip(start[2],row[2])]
        for i in range(22,44):
            if i != 23:
                hand[i] = center + rot @ local(start,i).lerp(local(row,i), w)
        samples[13+k] = center, rot, hand
    data = bytearray()
    for i, (p, q, pts) in enumerate(samples):
        if 13 <= i <= 273 and (p.z < .12 or p.z > .70):
            raise ValueError("Blade behind camera in inspect frame " + str(i+1))
        data += struct.pack("<7f", *p, q.x, q.y, q.z, q.w)
        for pt in pts:
            data += struct.pack("<3f", *pt)
    return data


def cues(root):
    sounds = {}
    for key, file in (("bladeDraw", "拔刀"), ("bladeAway", "收刀"),
                      ("bladeTurn", "检视_右到左"), ("bladeReturn", "检视_左到右")):
        with wave.open(str(root / "WAV" / (file + "_01.wav"))) as f:
            if f.getsampwidth() != 2 or f.getnchannels() != 1:
                raise ValueError(file)
            sounds[key] = struct.pack("<I", f.getframerate()) + f.readframes(f.getnframes())
    return sounds


if __name__ == "__main__":
    src, dst = (Path(x).resolve() for x in sys.argv[sys.argv.index("--")+1:])
    bpy.ops.wm.open_mainfile(filepath=str(src), load_ui=False, use_scripts=False)
    knife = bpy.data.objects["爪子刀 · Karambit 1P"]
    rig = bpy.data.objects["Viewmodel"]
    write_blade(dst, *geometry(knife), performance(bpy.context.scene, knife, rig), cues(src.parent))
