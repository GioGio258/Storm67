"""Common on-disk layout for the small desktop knife library."""
from pathlib import Path
import io
import struct
import zipfile


def write_blade(target, vertices, indices, images, motion, sounds):
    if not len(indices) or len(indices) % 3 or max(indices) >= len(vertices):
        raise ValueError("Invalid knife geometry")
    model = io.BytesIO()
    model.write(struct.pack("<4sII", b"KB67", len(vertices), len(indices)))
    for vertex in vertices:
        model.write(struct.pack("<8f", *vertex))
    model.write(struct.pack(f"<{len(indices)}I", *indices))
    target = Path(target)
    tmp = target.with_suffix(".pack.partial")
    with zipfile.ZipFile(tmp, "w") as stream:
        def put(key, data):
            item = zipfile.ZipInfo(key, (2026, 1, 1, 0, 0, 0))
            item.compress_type = zipfile.ZIP_STORED if key.endswith(".png") else zipfile.ZIP_DEFLATED
            stream.writestr(item, data)
        put("blade.mesh", model.getvalue())
        for name, png in images.items():
            if not png.startswith(b"\x89PNG"):
                raise ValueError(name)
            put(name+".png", png)
        if motion:
            if len(motion) != 453 * (7 + 2 * 22 * 3) * 4:
                raise ValueError("Invalid action library")
            put("performance", motion)
        for name, pcm in sounds.items():
            put(name+".pcm", pcm)
    with zipfile.ZipFile(tmp) as stream:
        if stream.testzip():
            raise IOError("Blade pack CRC")
    tmp.replace(target)
    print("S67_BLADE_PACK", target.name, len(vertices), len(indices)//3, target.stat().st_size, flush=True)
