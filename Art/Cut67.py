"""Join the two fixed-step Unity takes and their stereo mixes in the Blender sequencer."""
import sys
import wave
import json
import re
from pathlib import Path
import bpy

base=Path(__file__).resolve().parents[1]
folder=base / "Production" / "Take67"
final=base / "67风云-实机演示.mp4"
fps=30
total=1800
scene=bpy.context.scene
scene.name="风眼 · 67"
render=scene.render
render.resolution_percentage=100
render.fps=fps
render.fps_base=1
render.use_sequencer=True
render.resolution_x=1920
render.resolution_y=1080
scene.frame_start=1
scene.frame_end=total
scene.view_settings.view_transform="Standard"
edit=scene.sequence_editor_create()
tracks=edit.strips
if "--verify" in sys.argv:
    take=tracks.new_movie("实机", str(final), 1, 1)
    sound=tracks.new_sound("原声", str(final), 2, 1)
    print("S67_DECODE",take.frame_duration,take.fps,sound.frame_duration,take.elements[0].orig_width,take.elements[0].orig_height)
    assert take.frame_duration==total and abs(take.fps-fps)<.05
    assert abs(sound.frame_duration-total)<3
    assert take.elements[0].orig_width==1920 and take.elements[0].orig_height==1080
    # Extract only stills used by the current edition of the local gallery.
    html=(base/"Production"/"现场对照.html").read_text("utf-8-sig")
    cards=json.loads(re.search(r'<script id="frames" type="application/json">(.*?)</script>',html,re.S)[1])
    stills=sorted({int(c[key][4:]) for c in cards for key in ("frame","after","fix")
                   if re.fullmatch(r"Film[0-9]{3,4}",c.get(key,""))})
    assert stills and 0<stills[0]<=stills[-1]<=total
    for frame in stills:
        scene.frame_set(frame)
        render.image_settings.media_type="IMAGE"
        render.image_settings.file_format="PNG"
        render.filepath=str(base/"Captures"/f"Film{frame:03d}.png")
        bpy.ops.render.render(write_still=True)
        print(f"S67_PHOTO Film{frame:03d}")
    print("S67_REEL_VERIFIED", final.stat().st_size)
else:
    for frame in range(total):
        f=folder/f"{frame:04d}.jpg"
        assert f.is_file() and f.stat().st_size>10000,f
    line=tracks.new_image("67风云",str(folder/"0000.jpg"),1,1)
    for k in range(1,total):
        line.elements.append(f"{k:04d}.jpg")
    line.frame_final_duration=total
    for j,key in enumerate(["Wake","Strip"]):
        src=folder/(key+".wav")
        with wave.open(str(src),"rb") as wav:
            assert wav.getnchannels()==2 and wav.getframerate()==22050 and wav.getnframes()==30*22050
        tracks.new_sound(key,str(src),2,1+j*900)
    render.image_settings.media_type="VIDEO"
    render.image_settings.file_format="FFMPEG"
    settings=render.ffmpeg
    settings.format="MPEG4"
    settings.codec="H264"
    settings.constant_rate_factor="HIGH"
    settings.ffmpeg_preset="GOOD"
    settings.gopsize=30
    settings.audio_codec="AAC"
    settings.audio_bitrate=192
    settings.audio_mixrate=48000
    settings.audio_channels="STEREO"
    render.filepath=str(final)
    if "--probe" in sys.argv:
        render.filepath=str(folder/"probe.mp4")
        scene.frame_end=18
    print("S67_SEQUENCER",scene.frame_end,len(line.elements),line.frame_final_duration,render.filepath,flush=True)
    bpy.ops.render.render(animation=True)
    print("S67_REEL_OUTPUT",render.filepath,Path(render.filepath).stat().st_size,flush=True)
