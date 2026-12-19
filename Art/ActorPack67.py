"""Mesh writer for Storm67's first-person rigs. No Unity or Blender dependency."""
import io
import os
from pathlib import Path
import struct
import zipfile
import numpy as np


def label(s):
    b = s.encode("utf-8")
    return struct.pack("<I", len(b)) + b


def mesh(name, image, vertices, normals, uv, faces, joints, weights, cut=.32):
    """All inputs use +Y up, +Z forward in metres, bones in absolute bind space."""
    n = len(vertices)
    tris = np.asarray(faces, "<i4").reshape(-1, 3)
    if not n or len(tris) == 0 or tris.min() < 0 or tris.max() >= n:
        raise ValueError("Invalid triangle in " + name)
    out = io.BytesIO()
    out.write(label("") + label(name))
    out.write(struct.pack("<10f3ifi", 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, image, 0, n, cut, tris.size))
    for a, k in ((vertices, 3), (normals, 3), (uv, 2)):
        v = np.asarray(a, "<f4").reshape(n, k)
        if not np.isfinite(v).all():
            raise ValueError("Non-finite coordinate in " + name)
        out.write(v.tobytes())
    out.write(tris.tobytes())
    ids = {k: i for i, k in enumerate(joints)}
    out.write(struct.pack("<i", len(ids)))
    for key, pivot in joints.items():
        bind = np.eye(4, dtype="<f4")
        bind[:3, 3] = -np.asarray(pivot)
        out.write(label(key) + bind.tobytes())
    index = np.zeros((n, 4), "<i4")
    coeff = np.zeros((n, 4), "<f4")
    for i, influence in enumerate(weights):
        for j, (joint, w) in enumerate(sorted(influence.items(), key=lambda x: -x[1])[:4]):
            index[i, j] = ids[joint]
            coeff[i, j] = w
    sums = coeff.sum(1)
    if not np.isfinite(sums).all() or sums.min() < .001 or coeff.min() < 0:
        raise ValueError("Missing bind weights in " + name)
    out.write(index.tobytes())
    out.write((coeff / sums[:, None]).tobytes())
    return out.getvalue()


class Library:
    def __init__(self, archive):
        self.file = archive
        self.names = []
        self.images = {}

    def put(self, path, data):
        record = zipfile.ZipInfo(path, date_time=(2026, 1, 1, 0, 0, 0))
        record.compress_type = zipfile.ZIP_STORED if path.endswith(".png") else zipfile.ZIP_DEFLATED
        self.file.writestr(record, data)

    def image(self, key, data):
        if key not in self.images:
            if not data.startswith(b"\x89PNG\r\n\x1a\n"):
                raise ValueError("Missing packed PNG " + str(key))
            self.images[key] = len(self.images) + 1
            self.put(str(self.images[key]) + ".png", data)
        return self.images[key]

    def character(self, name, arms, body):
        if not arms or not body or name in self.names:
            raise ValueError("Missing or duplicate character " + name)
        self.names.append(name)
        for prefix, parts in (("Arms", arms), ("Legs", body)):
            self.put(prefix + name + ".mesh", struct.pack("<i", len(parts)) + b"".join(parts))


def write_pack(destination, populate):
    target = Path(destination)
    target.parent.mkdir(exist_ok=True, parents=True)
    tmp = target.with_suffix(".pack.partial")
    try:
        with zipfile.ZipFile(tmp, "w") as stream:
            pack = Library(stream)
            populate(pack)
            if not pack.names:
                raise ValueError("No characters")
            pack.put("players", "\n".join(pack.names).encode("utf-8"))
            pack.put("storm67-actors-v1", b"1")
        with zipfile.ZipFile(tmp, "r") as stream:
            corrupt = stream.testzip()
            if corrupt:
                raise ValueError("Read-back failed for " + corrupt)
        os.replace(tmp, target)
        print("S67_ACTORS", target.name, len(pack.names), len(pack.images), target.stat().st_size, flush=True)
    finally:
        if tmp.exists():
            tmp.unlink()
