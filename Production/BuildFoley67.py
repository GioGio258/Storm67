#!/usr/bin/env python3
"""Build the documented CC0 foley layer from the original files.

    python Production/BuildFoley67.py PATH_TO_ORIGINALS [OUTPUT]
Requires ffmpeg. No network access or Python dependencies.
"""
from pathlib import Path
import argparse
import hashlib
import math
import struct
import subprocess

# Order matches SoundForge67.Foley.
CLIPS = (
    ("small_rock_impact.wav", "913ac9b5f4bd2839eca00f84490a766e6907dd1e024f0745377d1b8838354c65", 0.215),
    ("break_stone.wav", "8e3ed312e12791be6d6bbcf02a1889fb3913e420b85c796e4236319e23414df2", 0.46),
    ("swim_0.wav", "6c82ea3645fd5adc55c6e9e615d301de29ddf1f452f655dac4166e1056993054", 0.39),
    ("tick_0.wav", "feb8b7ccae54cb5d33d037960c42d7fb04976c2b2dd98a3903d863969226f164", 0.055),
    ("click_1.wav", "01f0a5cfbc0bf3e9785fd3e8b57bf5406573ac3bd794ab6c06f1e6fd5b0e4ec0", 0.205),
)
RATE = 12000


def convert(file: Path, sha: str, duration: float) -> tuple[int, bytes]:
    if hashlib.sha256(file.read_bytes()).hexdigest() != sha:
        raise ValueError(f"{file.name}: not the documented CC0 source file")
    data = subprocess.check_output([
        "ffmpeg", "-nostdin", "-v", "error", "-i", str(file), "-vn", "-ac", "1", "-ar", str(RATE),
        "-c:a", "pcm_s16le", "-f", "s16le", "pipe:1",
    ])
    wave = [sample[0] for sample in struct.iter_unpack("<h", data)]
    limit = max(abs(x) for x in wave) * 0.038
    onset = max(0, next(i for i, sample in enumerate(wave) if abs(sample) > limit) - 16)
    wave = wave[onset:onset + round(duration * RATE)]
    center = sum(wave) / len(wave)
    peak = max(abs(x - center) for x in wave)
    assert len(wave) > 16 and peak > 0
    tail = max(24, round(len(wave) * 0.16))
    samples = [
        round((x - center) * 25850 / peak * min(1, i / 24) * math.sin(
            math.pi * 0.5 * min(1, (len(wave) - i - 1) / tail)
        ))
        for i, x in enumerate(wave)
    ]
    return len(samples), struct.pack(f"<{len(samples)}h", *samples)


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("sources", type=Path)
    parser.add_argument("output", nargs="?", type=Path, default=Path("Assets/Resources/Tide/Foley67.bytes"))
    args = parser.parse_args()
    bank = bytearray(struct.pack("<4sII", b"SFX1", RATE, len(CLIPS)))
    for name, checksum, duration in CLIPS:
        count, payload = convert(args.sources / name, checksum, duration)
        bank += struct.pack("<I", count) + payload
    args.output.write_bytes(bank)
    print(f"{args.output}: {len(bank)} bytes; {hashlib.sha256(bank).hexdigest()}")


if __name__ == "__main__":
    main()
