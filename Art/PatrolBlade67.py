"""Build the original patrol knife and camera-space performance for public builds.

Uses only numerical shapes and hand-authored motion. It never reads a local
model, game archive or Blender file. Run with Python, numpy, scipy and Pillow.
"""
import io
from pathlib import Path
from math import pi, sin, cos
import numpy as np
from PIL import Image
from scipy.spatial.transform import Rotation
from BladePack67 import write_blade

IRON, STEEL, EDGE, COPPER, GRIP, INLAY, SHADE = range(7)
PALETTE = [0x202933, 0x7E92A5, 0xDFE9ED, 0xC28947, 0x135A50, 0x37A28D, 0x141B27]


def make_mesh():
    vertices, faces = [], []

    def row(v, n, tone, u=.5):
        vertices.append((*np.array(v)*.001, *n, u, 1-(tone+.5)/len(PALETTE)))
        return len(vertices)-1

    def strip(seq, tone, smooth=True):
        # Section loops in millimetres. Smooth rounded parts, use a sharp
        # highlight boundary along each facet of the blade's bevel.
        a = np.array(seq, dtype=float)
        n = np.cross(np.roll(a, -1, axis=1)-a, np.gradient(a, axis=0))
        if smooth:
            n += np.roll(n, 1, axis=1)
        n /= np.maximum(1e-9, np.linalg.norm(n, axis=2, keepdims=True))
        for i in range(len(a)-1):
            for j in range(a.shape[1]):
                k = (j+1) % a.shape[1]
                ids = [row(a[t, r], n[t, r if smooth else j], tone(i, j) if callable(tone) else tone,
                           (t+.5)/len(a)) for t, r in ((i,j),(i,k),(i+1,k),(i+1,j))]
                faces.extend(ids[r] for r in (0,1,2,2,3,0))

    angles = np.arange(24)*2*pi/24
    def sleeve(start, length, x, y, tone, edge=1):
        section = []
        for z, f in [(start-length/2,.82),(start-length/2+edge,1),(start+length/2-edge,1),(start+length/2,.82)]:
            section.append([(x*f*cos(a), f*y*sin(a)+9, z) for a in angles])
        strip(section, tone)

    # Continuous finger ring with two bright chamfers.
    section = []
    for a in np.linspace(0,2*pi,61):
        section.append([(x, r*cos(a), r*sin(a)) for x,r in
                        [(-2,13.9),(2,13.9),(3.8,15.1),(3.8,18.3),(2.4,19.6),
                         (-2.4,19.6),(-3.8,18.3),(-3.8,15.1)]])
    strip(section, lambda i,j: COPPER if j in (0,3) else STEEL if j in (1,5) else IRON, False)
    sleeve(-57,87,8.4,14.3,GRIP)
    for j in range(10):
        sleeve(-22.5-j*7.55,3.7,9,15,INLAY if j%3==0 else SHADE,.75)
    for z in (-17,-96):
        sleeve(z,7,9,17,IRON)
        sleeve(z,2.2,9.4,17.5,COPPER,.5)
    # The swept tang, deep fuller, short gold line and cutting facet.
    sections=[]
    for t in np.linspace(0,1,43):
        width=16*(1-t**2)+.06
        y,z=8-69*t**2,-91-110*t+16*t*t
        slope=np.arctan2(138*t,110-32*t)
        thick=3*(1-t**3)+.06
        sections.append([(x*thick,y+k*width*cos(slope),z-k*width*sin(slope)) for x,k in [
            (-.1,-1),(.9,-.62),(1,-.13),(.72,.08),(.73,.25),(1,.41),(.68,.95),
            (-.68,.95),(-1,.41),(-.73,.25),(-.72,.08),(-1,-.13),(-.9,-.62)]])
    strip(sections,lambda i,j: EDGE if j in (0,12) else COPPER if i<22 and j in (3,9)
          else IRON if j in (2,3,4,8,9,10) else STEEL,False)
    # Small rivets on the ricasso.
    for side in (-1,1):
        for z in (-107,-114,-121):
            strip([[(side*x,6+2*cos(a),z+2*sin(a)) for a in angles]
                   for x in (2.6,3.5,3.6)], COPPER)
    # A narrow, repeatable satin finish stored in a single colour atlas.
    atlas=np.zeros((len(PALETTE)*32,256,3),np.uint8)
    for i,c in enumerate(PALETTE):
        rgb=np.array([c>>16,c>>8&255,c&255])
        gain=1+.034*np.sin(np.arange(256)*2.013)+.033*np.cos(np.arange(256)*.057)
        atlas[32*i:32*(i+1)]=np.uint8(rgb*gain[:,None])
    image=io.BytesIO()
    Image.fromarray(atlas).save(image,format="PNG")
    return vertices, faces, {"surface":image.getvalue()}


def smooth(a,b,x):
    u=max(0,min(1,(x-a)/(b-a)))
    return u*u*(3-2*u)


def grip(relax):
    # Wrist and elbow are separate from the four landmarks per digit.
    points=[[0,77,-73],[0,0,0]]
    for j in range(4):
        z=-j*24
        closed=np.array([[29,17,z],[1,-11,z-1],[-21,4,z+2],[-14,31,z+3]])
        opened=np.array([[29,17,z],[30,-16,z-7],[29,-37,z-12],[28,-53,z-15]])
        points.extend(closed+relax*(opened-closed)*(j!=0))
    points += [[-12,63,-52],[-18,47,-13],[-20,22,6],[-15,0,10]]
    return np.array(points)*.001


def performance():
    # Reverse grip, roll out to examine the bevel, turn the ring, settle.
    # All coordinates and curves below are authored here for the patrol kit.
    rows=[]
    for frame in range(1,454):
        t=max(0,min(1,(frame-14)/260))
        raise_hand=smooth(0,.19,t)*(1-smooth(.81,1,t))
        cross=smooth(.25,.43,t)*(1-smooth(.59,.79,t))
        turn=smooth(.52,.77,t)
        relax=smooth(.48,.55,t)*(1-smooth(.73,.81,t))
        origin=np.array([.101-.04*raise_hand-.104*cross,
                         -.044+.056*raise_hand-.017*sin(4*pi*t),
                         .385-.059*raise_hand+.048*cross])
        spin=360*turn
        yaw=48+35*raise_hand-59*cross
        roll=168+9*raise_hand-33*cross
        lift=21+18*raise_hand+12*cross
        if frame>=275:
            a=(frame-275)/90 if frame<366 else (frame-366)/87
            sign=1 if frame<366 else -1
            # The live swing contacts at about 20% of the sampled clip.
            # Reach out to that point and ease back during the recovery.
            phase=.5*smooth(0,.20,a) if a<.20 else .5+.5*smooth(.20,.773,a)
            swing=sin(pi*phase)
            reach=sin(2*pi*phase)
            origin+=np.array([.19*reach*sign,swing*(.035 if sign>0 else .09),swing*.096])
            roll+=sign*56*swing
            lift+=sign*74*reach
        hand=Rotation.from_euler("ZXY",[roll,lift,yaw],degrees=True)
        blade=hand*Rotation.from_euler("X",spin,degrees=True)
        right=origin+hand.apply(grip(relax))
        right[1]=right[0]+np.array([.066,-.18,-.16])
        left=grip(.32)*np.array([-1,1,1])
        left=Rotation.from_euler("XZ",[-50,160],degrees=True).apply(left)+np.array([-.179,-.122-.25*raise_hand,.24])
        left[1]=left[0]+np.array([-.07,-.19,-.11])
        rows.append(np.concatenate([origin,blade.as_quat(),left.ravel(),right.ravel()]))
    return np.array(rows,dtype="<f4").tobytes()


if __name__=="__main__":
    write_blade(Path(__file__).resolve().parents[1]/"Assets/StreamingAssets/PatrolBlade67.pack",
                *make_mesh(),performance(),{})
