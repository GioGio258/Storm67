"""Encode local Unity gallery frames at their original resolution; never alter the sources."""
from concurrent.futures import ThreadPoolExecutor
from io import BytesIO
from pathlib import Path
import json
import os
import re
import stat
from PIL import Image, ImageChops, ImageStat, features

base = Path(__file__).resolve().parents[1]
dest = base / "Logs" / "PhotoExport67"
raw = base / "Captures"


def normal(path):
    """Reject junctions, symlinks and other redirections before reading or writing."""
    if path.is_symlink() or (path.exists() and getattr(path.lstat(), "st_file_attributes", 0)
                             & stat.FILE_ATTRIBUTE_REPARSE_POINT):
        raise ValueError(f"Unexpected linked path {path}")
    return path


def encode(stem):
    if not re.fullmatch("[a-zA-Z0-9_-]+", stem):
        raise ValueError(stem)
    path = normal(raw / (stem + ".png"))
    out = normal(dest / (stem + ".webp"))
    with Image.open(path) as source:
        if source.format != "PNG" or source.size != (1920, 1080):
            raise ValueError(path)
        if "A" in source.getbands() and source.getchannel("A").getextrema() != (255, 255):
            raise ValueError(f"Unexpected transparent pixels: {stem}")
        rgb = source.convert("RGB")
    buf = BytesIO()
    rgb.save(buf, format="WEBP", quality=94, method=4)
    out.write_bytes(buf.getbuffer())
    with Image.open(out) as test:
        if test.format != "WEBP" or test.size != rgb.size:
            raise ValueError(out)
        deviation = max(ImageStat.Stat(ImageChops.difference(test.convert("RGB"), rgb)).rms)
        if deviation > 14:
            raise ValueError(f"Frame fidelity check failed: {stem} ({deviation:.2f})")
    return path.stat().st_size, out.stat().st_size, deviation


if __name__ == "__main__":
    for directory in (dest.parent, raw, dest):
        normal(directory)
    if not features.check("webp"):
        raise RuntimeError("WebP support is required for publishing the gallery.")
    page = (base / "Production" / "现场对照.html").read_text("utf-8-sig")
    cards = json.loads(re.search(r'<script id="frames" type="application/json">(.*?)</script>', page, re.S)[1])
    names = sorted({c[k] for c in cards for k in ("frame", "after", "fix") if k in c})
    if len(cards) != len({c["frame"] for c in cards}) or not names:
        raise ValueError("Check the gallery manifest")
    dest.mkdir(exist_ok=True)
    with ThreadPoolExecutor(max_workers=min(3, os.cpu_count() or 1)) as pool:
        sizes = list(pool.map(encode, names))
    print("S67_ENCODE", f"files={len(sizes)}", f"png={sum(a for a,b,d in sizes)}",
          f"webp={sum(b for a,b,d in sizes)}", f"maxRMS={max(d for a,b,d in sizes):.2f}")
