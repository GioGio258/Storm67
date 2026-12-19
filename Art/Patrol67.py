"""Generate the original, smooth uniform for builds without local character files.
Run with Python, Pillow and numpy. No character assets or source rigs are read.
"""
from pathlib import Path
import io
import math
import numpy as np
from PIL import Image
from ActorPack67 import mesh, write_pack

COLORS = [0x22282A, 0x383D39, 0x505346, 0x6B725D, 0x252E2B, 0x414B43, 0x7F8A77, 0xC19F60]
RUBBER, LEATHER, TWILL, KHAKI, BAND, LINING, THREAD, BRASS = range(len(COLORS))


def textile():
    rng = np.random.default_rng(67)
    pixels = np.zeros((64 * len(COLORS), 128, 3), np.uint8)
    y, x = np.indices((64, 128))
    for i, tone in enumerate(COLORS):
        rgb = np.array([tone >> 16, (tone >> 8) & 255, tone & 255])
        scale = .86 + .17 * np.sin(x / 128 * math.pi) + rng.uniform(-.035, .035, x.shape)
        if TWILL <= i <= LINING:
            scale += .068 * np.cos((x + 2 * y) * math.pi / 3)
            scale += .14 * (np.sin(x * .16 + y * .12 + np.cos(y * .26) * 2) > .6)
        pixels[i*64:(i+1)*64] = (rgb * scale[:, :, None]).astype(np.uint8)
    data = io.BytesIO()
    Image.fromarray(pixels[::-1]).save(data, format="PNG")
    return data.getvalue()


class Suit:
    def __init__(self):
        self.v, self.n, self.tris, self.uv, self.skin = [], [], [], [], []
        self.joints = {}

    def rings(self, tone, rows, along_x=False, count=16):
        """Loft a sequence of elliptical cross sections, with optional blended weights."""
        first = len(self.v)
        for i, (x, y, z, a, b, weights) in enumerate(rows):
            for j in range(count + 1):
                t = j * 2 * math.pi / count
                cos, sin = math.cos(t), math.sin(t)
                u, w = a * cos, b * sin
                normal = np.array([cos / a, 0, sin / b])
                self.v.append((x, y + u, z + w) if along_x else (x + u, y, z + w))
                normal /= np.linalg.norm(normal)
                self.n.append(normal[[1, 0, 2]] if along_x else normal)
                self.uv.append((.06 + .88 * j / count, (tone + .1 + .8 * i / (len(rows) - 1)) / len(COLORS)))
                self.skin.append({weights: 1} if isinstance(weights, str) else weights)
                if i and j:
                    k = len(self.v) - 1
                    self.tris.extend(((k-count-2, k-1, k), (k-count-2, k, k-count-1)))
        for row in (first, first + (len(rows)-1) * (count+1)):
            for j in range(1, count-1):
                self.tris.append((row, row+j, row+j+1))

    def surface(self, name):
        return mesh(name, 1, self.v, self.n, self.uv, self.tris, self.joints, self.skin, 0)


def uniform(pack):
    pack.image("canvas", textile())
    body, hands = Suit(), Suit()
    hip, chest = "下半身", "上半身"
    body.joints.update({hip: (0, .91, 0), chest: (0, .975, 0)})
    body.rings(TWILL, [(0, y, z, a, b, w) for y,z,a,b,w in [
        (.842, -.01, .157, .091, hip), (.925, 0, .186, .129, hip), (.971, 0, .18, .119, hip),
        (1.036, 0, .181, .123, chest), (1.091, .005, .194, .144, chest),
        (1.22, 0, .21, .15, chest), (1.35, -.025, .211, .133, chest)]], count=32)
    for y, a, b, tone, bone in [(.941, .194, .142, BAND, hip), (1.023, .197, .145, LINING, chest),
                                 (1.125, .204, .159, LINING, chest), (1.185, .211, .159, LINING, chest)]:
        body.rings(tone, [(0, y+h, 0, a*r, b*r, bone) for h,r in
                          [(-.026, .95), (-.021, 1.), (.021, 1.), (.026, .95)]], count=32)
    for s, prefix in ((-1, "左"), (1, "右")):
        thigh, knee, ankle = (prefix+k for k in ("足D", "ひざD", "足首D"))
        x = .096*s
        body.joints.update({thigh:(x,.91,0), knee:(x,.492,.032), ankle:(x,.102,0)})
        fold = {thigh:.48, knee:.52}
        body.rings(KHAKI, [(x,y,z,a,b,bone) for y,z,a,b,bone in [
            (.15,0,.057,.062,knee), (.208,0,.081,.083,knee), (.235,0,.074,.073,knee),
            (.271,0,.084,.086,knee), (.348,.012,.078,.081,knee), (.42,.025,.069,.071,knee),
            (.473,.032,.076,.082,knee), (.49,.033,.078,.079,fold), (.52,.032,.077,.082,thigh),
            (.61,.016,.083,.088,thigh), (.68,.01,.094,.098,thigh), (.775,.002,.096,.106,thigh),
            (.85,0,.099,.114,thigh), (.925,0,.086,.092,{hip:.67, thigh:.33})]], count=24)
        body.rings(TWILL, [(x,y,.092,a,b,bone) for y,a,b,bone in [
            (.404,.038,.012,knee), (.443,.061,.031,knee), (.49,.07,.043,fold),
            (.538,.064,.031,thigh), (.561,.041,.017,thigh)]])
        for y, width, bone in [(.405,.077,knee), (.578,.086,thigh), (.729,.098,thigh)]:
            body.rings(BAND, [(x,y+h,.013,width*r,(width+.006)*r,bone)
                             for h,r in [(-.016,.96),(-.013,1.03),(.013,1.03),(.016,.96)]])
        body.rings(RUBBER, [(x,y,.048,a,b,ankle) for y,a,b in [
            (0,.063,.128), (.013,.071,.138), (.036,.071,.137), (.04,.067,.132)]], count=24)
        body.rings(LEATHER, [(x,y,z,a,b,ankle) for y,z,a,b in [
            (.038,.048,.068,.131), (.066,.047,.067,.131), (.082,.041,.066,.122),
            (.102,.014,.058,.088), (.144,0,.059,.066), (.182,0,.06,.066)]], count=24)
        for y in (.118,.144,.17):
            body.rings(BAND, [(x,y+h,.002,.064,.073,ankle) for h in (-.006,.006)])

        elbow, twist, wrist = (prefix+k for k in ("ひじ", "手捩", "手首"))
        hands.joints.update({elbow:(.16*s,0,0), twist:(.29*s,0,0), wrist:(.38*s,0,0)})
        def cuff(tone, rows):
            hands.rings(tone, [(s*x,0,0,a,b,j) for x,a,b,j in rows], True)
        cuff(TWILL, [(.144,.054,.058,elbow), (.208,.061,.061,elbow), (.254,.05,.055,elbow),
                     (.296,.054,.056,twist), (.32,.046,.048,twist), (.343,.043,.046,twist),
                     (.359,.039,.039,{twist:.65,wrist:.35})])
        cuff(BAND, [(.33,.046,.049,twist), (.342,.047,.049,twist), (.364,.039,.042,wrist)])
        cuff(THREAD, [(.345,.047,.049,twist), (.348,.047,.049,twist)])
        cuff(LEATHER, [(.35,.036,.036,wrist), (.384,.032,.036,wrist), (.414,.024,.046,wrist),
                       (.45,.021,.046,wrist), (.457,.014,.039,wrist)])
        for i, digit in enumerate("人中薬小親"):
            z = [.028,.008,-.012,-.032,.033][i]
            start = [.447,.45,.448,.441,.39][i]
            length = [.029,.033,.031,.026,.03][i]
            keys = [prefix+digit+"指"+"０１２３"[k+int(i<4)] for k in range(3)]
            for j, key in enumerate(keys):
                hands.joints[key] = (s*(start+length*(0,1,1.72)[j]),0,z)
            rows = [(s*start,0,z,.013,.011,keys[0])]
            for d, width, bone in [(.73,.012,0),(1,.011,1),(1.45,.0107,1),
                                    (1.72,.0098,2),(2.18,.0088,2),(2.34,.005,2)]:
                rows.append((s*(start+length*d),0,z,width,width*.88,keys[bone]))
            hands.rings(LEATHER if i==4 else RUBBER, rows, True, 12)
    pack.character("Patrol", [hands.surface("Hands/Patrol")], [body.surface("Garment/Patrol")])


if __name__ == "__main__":
    write_pack(Path(__file__).resolve().parents[1] / "Assets/StreamingAssets/Patrol67.pack", uniform)
