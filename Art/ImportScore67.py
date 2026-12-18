"""Run with Blender in background. Build only the desktop score cues used by Score67.cs."""
from pathlib import Path
import math
import sys
import tempfile
import uuid
import wave

import aud
import numpy as np

# An exact filename or a unique prefix under the shared battle music folder.
TRACKS = {
    'wake': '威克岛/威克岛 BGM（混音）.wav',
    'strip': '拉斯维加斯/拉斯维加斯 BGM（混音）.wav',
    'menu': 'optionmenu - optionmenu_generic_',
    'carrier': 'insertion - insertion_carrierstrike_',
    'deploy': 'insertion - insertion_operationssov_',
    'sector1': 'operations - operations_sectoropen1_',
    'sector2': 'operations - operations_sectoropen2_',
    'sector3': 'operations - operations_sectoropen3_',
    'final': 'operations - operations_sectoropenfinal_',
    'ahead': 'urgency - urgency_winning-',
    'behind': 'urgency - urgency_loosing-',
    'press': 'sectormode - sectormode_matchurgency-winning_',
    'hold': 'sectormode - sectormode_matchurgency-loosing_',
    'extraAttack': 'sectormode - sectormode_overtime-winning_',
    'extraDefend': 'sectormode - sectormode_overtime-loosing_',
    'win': 'eor - eor_won-',
    'loss': 'eor - eor_lost-',
    'breakWin': 'sectormode - sectormode_eom-victory_',
    'breakLoss': 'sectormode - sectormode_eom-lost_',
    'report': 'eor - eor_loop-',
}
ROOT = Path(__file__).resolve().parents[1]


def source_path(root, token):
    if token.endswith('.wav'):
        return (root / token).resolve(strict=True)
    found = list((root / '通用对战音乐').glob(token + '*.wav'))
    if len(found) != 1:
        raise ValueError(f'Expected exactly one match for {token}, got {len(found)}')
    return found[0]


def level(path):
    # A constant gain per cue keeps the dynamics and stereo balance intact.
    total = peak = 0.
    with wave.open(str(path)) as src:
        if (src.getframerate(), src.getsampwidth(), src.getnchannels()) != (48000, 2, 2):
            raise ValueError(f'Expected 48 kHz PCM16 stereo: {path.name}')
        frames = src.getnframes()
        while chunk := src.readframes(48000):
            samples = np.frombuffer(chunk, '<i2').astype(np.float64) / 32768.
            peak = max(peak, abs(samples).max())
            total += np.sum(samples * samples)
    if not frames or not total:
        raise ValueError(f'Empty audio: {path.name}')
    gain = min(10 ** (-19. / 20) / math.sqrt(total / (2 * frames)), .92 / peak)
    return frames / 48000., float(gain)


def metadata(key):
    guid = uuid.uuid5(uuid.NAMESPACE_URL, 'storm67/score/' + key).hex
    return f"""fileFormatVersion: 2
guid: {guid}
AudioImporter:
  externalObjects: {{}}
  serializedVersion: 7
  defaultSettings:
    serializedVersion: 2
    loadType: 2
    sampleRateSetting: 0
    sampleRateOverride: 48000
    compressionFormat: 1
    quality: 0.68
    conversionMode: 0
    preloadAudioData: 0
  platformSettingOverrides: {{}}
  forceToMono: 0
  normalize: 0
  loadInBackground: 1
  ambisonic: 0
  3D: 0
  userData:
  assetBundleName:
  assetBundleVariant:
"""


def run(root):
    target = ROOT / 'Assets/Resources/LocalScore67'
    cache = ROOT / 'Logs/Score67'
    cache.mkdir(exist_ok=True, parents=True)
    plan = {k: source_path(root, name) for k, name in TRACKS.items()}
    size = 0
    with tempfile.TemporaryDirectory(dir=cache) as work:
        for key, path in plan.items():
            duration, gain = level(path)
            dest = Path(work) / (key + '.ogg')
            sound = aud.Sound.file(str(path)).volume(gain)
            sound.write(str(dest), 48000, aud.CHANNELS_STEREO, aud.FORMAT_FLOAT32,
                        aud.CONTAINER_OGG, aud.CODEC_VORBIS, 192000, 65536)
            check = aud.Sound.file(str(dest))
            if abs(check.length / 48000. - duration) > .15 or check.specs != (48000, aud.CHANNELS_STEREO):
                raise ValueError(f'Wrong length or format: {key} {check.specs} {check.length}')
            del check
            size += dest.stat().st_size
            print(f'S67_MUSIC {key:13} {duration:6.2f}s gain={gain:.3f}', flush=True)
        target.mkdir(exist_ok=True, parents=True)
        for key in plan:
            name = key + '.ogg'
            (Path(work) / name).replace(target / name)
            (target / (name + '.meta')).write_text(metadata(key), encoding='utf-8')
        (target.parent / 'LocalScore67.meta').write_text(
            'fileFormatVersion: 2\nguid: 44f717c037c141caa3768d09805f8287\nfolderAsset: yes\n'
            'DefaultImporter:\n  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n',
            encoding='utf-8')
    print(f'S67_MUSIC_OK {len(plan)} cues, {size} bytes')


if __name__ == '__main__':
    run(Path(sys.argv[sys.argv.index('--') + 1]).resolve(strict=True))
