"""Build Storm67's local Windows weapon pack from your own compatible Unity player.
Usage: python import_arms.py <folder containing the original Windows game> [--project PATH]
Requires Python 3.10+, UnityPy 1.25.4 and its fmod-toolkit dependency. No network I/O.
"""
import argparse
from array import array
from hashlib import sha256
from io import BytesIO
import json
from pathlib import Path
import struct
import sys
import tempfile
import wave
import zipfile

import UnityPy
from UnityPy.helpers.MeshHelper import MeshHandler
import fmod_toolkit

KEYS = "G36 M250 M4A1 MRAD RagingHunter P90 185KSK SVCh PW7A2 QBZ-192 AK4D M87A1".split()


def text(out, value):
    raw = value.encode("utf8")
    out.write(struct.pack("<i", len(raw)) + raw)


def numbers(out, kind, groups):
    data = array(kind, (x for row in groups for x in row))
    if sys.byteorder != "little":
        data.byteswap()
    out.write(data.tobytes())


HEROES = "Citlali Chinatsu Maiden Vanessa Vesna".split()


class Export:
    def __init__(self, data, archive):
        self.root, self.archive = data, archive
        self.env = UnityPy.load(str(data / "data.unity3d"))
        container = next(o.read().m_Container for o in self.env.objects if o.type.name == "ResourceManager")
        self.refs = {(n.lower(), ref.type.name):ref for n, ref in container if ref.path_id}
        self.images = set()
        self.counts = {}
        self.hashes = {}

    def emit(self, name, block):
        if name in self.hashes or not block:
            raise ValueError(name)
        self.archive.writestr(name, block)
        self.hashes[name] = sha256(block).hexdigest()

    def find(self, key, kind="GameObject"):
        ptr = self.refs.get(("range/" + key.lower(), kind))
        return ptr.read() if ptr else None

    def raw(self, name):
        return self.find(name, "TextAsset").m_Script.encode("utf-8", errors="surrogateescape")

    def audio(self, name):
        sample = self.find(name, "AudioClip")
        stream = sample.m_Resource
        with (self.root / "resources.resource").open("rb") as file:
            file.seek(stream.m_Offset)
            buf = file.read(stream.m_Size)
        wav = next(iter(fmod_toolkit.raw_to_wav(buf, name, sample.m_Channels, sample.m_Frequency).values()))
        with wave.open(BytesIO(wav)) as track:
            if track.getsampwidth()!=2 or track.getnframes()<1:
                raise ValueError("Expected 16-bit PCM: " + name)
            self.emit(name + ".pcm", struct.pack("<ii", track.getnchannels(), track.getframerate())
                      + track.readframes(track.getnframes()))

    def image(self, ptr):
        if not ptr or not ptr.path_id:
            return 0
        uid = ptr.path_id
        if uid not in self.images:
            t = ptr.read()
            if t.m_TextureFormat not in (4, 10, 12):
                raise ValueError("Expected Windows DXT or RGBA textures")
            block = t.get_image_data()
            if not block:
                raise ValueError("Empty texture")
            self.emit(str(uid)+".tex", struct.pack("<4i", t.m_Width,t.m_Height,t.m_TextureFormat,t.m_MipCount)+bytes(block))
            self.images.add(uid)
        return uid

    def costume(self, renderer, mesh, mh, lower):
        # Only export the surfaces that can be seen from the player's eyes.
        # Attach secondary cloth joints to the closest animated ancestor.
        ids = [b.path_id for b in renderer.m_Bones]
        if not hasattr(self, "skeletons"):
            self.skeletons = {}
        key = tuple(ids), lower
        if key not in self.skeletons:
            tracks = self.legs if lower else self.arms
            nodes = [b.read() for b in renderer.m_Bones]
            names = [n.m_GameObject.read().m_Name for n in nodes]
            lookup = {pid:i for i,pid in enumerate(ids)}
            parents = [lookup.get(n.m_Father.path_id) for n in nodes]
            belongs, aliases = [], []
            for index in range(len(nodes)):
                ancestor = index
                chain = []
                while ancestor is not None and ancestor not in chain:
                    chain.append(ancestor)
                    ancestor = parents[ancestor]
                labels = [names[j] for j in chain]
                if lower:
                    belongs.append(any("足" in n or "ひざ" in n or n.startswith(("Bone_Knee","Bone_Dress","Bone_Let")) for n in labels))
                else:
                    belongs.append(any(any(token in n for token in ("ひじ","手","指","腕")) for n in labels))
                aliases.append(next((j for j in chain if names[j] in tracks), names.index("下半身")))
            self.skeletons[key]=names, belongs, aliases
        names, belongs, aliases = self.skeletons[key]
        height=-mesh.m_BindPose[names.index("頭")].e13+.065
        keep = [sum(w for i,w in zip(indices,weights) if belongs[i]) > (.35 if lower else .43)
                and (not lower or pt[1]<height*.59)
                for pt,indices,weights in zip(mh.m_Vertices,mh.m_BoneIndices,mh.m_BoneWeights)]
        tris=[tri for tri in mh.get_triangles()[0] if all(keep[j] for j in tri)]
        if not tris:
            return None
        selected=sorted({j for tri in tris for j in tri})
        mapping={j:k for k,j in enumerate(selected)}
        triangles=[tuple(mapping[j] for j in tri) for tri in tris]
        indices=[tuple(aliases[j] for j in mh.m_BoneIndices[i]) for i in selected]
        return selected, triangles, indices, names

    def track_names(self, asset):
        data=BytesIO(self.raw(asset))
        count,_=struct.unpack("<ii",data.read(8))
        names=set()
        for _ in range(count):
            n,=struct.unpack("<i",data.read(4))
            names.add(data.read(n).decode())
            data.read(28)
        return names

    def model(self, name, source=None, skin=False, lower=False):
        root = self.find(source or name)
        out = BytesIO()
        count = 0

        def visit(go, parent):
            nonlocal count
            if not go.m_IsActive or 'charm' in go.m_Name.lower():
                return
            cmp = {x.component.type.name:x.component for x in go.m_Component}
            tr = cmp["Transform"].read()
            if "SkinnedMeshRenderer" in cmp:
                if not skin:
                    return
                renderer = cmp["SkinnedMeshRenderer"].read()
                mesh = renderer.m_Mesh.read()
            elif "MeshRenderer" in cmp:
                renderer = cmp["MeshRenderer"].read()
                mesh = cmp["MeshFilter"].read().m_Mesh.read()
            else:
                for child in tr.m_Children:
                    obj = child.read().m_GameObject.read()
                    visit(obj, obj.m_Name if go is root else parent)
                return
            if not renderer.m_Enabled:
                return
            if len(mesh.m_SubMeshes)!=1 or len(renderer.m_Materials)!=1:
                raise ValueError("Unexpected mesh layout " + go.m_Name)
            material = renderer.m_Materials[0].read()
            if skin and not lower and source=="Maiden" and material.m_Name!="肌":
                return
            props = material.m_SavedProperties
            floats = dict(props.m_Floats)
            if '镜片' in go.m_Name or '分划' in go.m_Name or floats.get("_Reticle",0)>0:
                return
            maps = {k:v.m_Texture for k,v in props.m_TexEnvs}
            mh = MeshHandler(mesh)
            mh.process()
            if skin:
                selection=self.costume(renderer,mesh,mh,lower)
                if not selection:
                    return
                selected,tris,indices,names=selection
            else:
                selected=range(len(mh.m_Vertices))
                tris=mh.get_triangles()[0]
            pts = [mh.m_Vertices[j] for j in selected]
            color = self.image(maps.get("_MainTex"))
            normal = self.image(maps.get("_NormalTex"))
            if not pts or not tris:
                return
            text(out, parent)
            text(out, go.m_Name)
            p,q,s=tr.m_LocalPosition,tr.m_LocalRotation,tr.m_LocalScale
            out.write(struct.pack("<10fiiifi",p.x,p.y,p.z,q.x,q.y,q.z,q.w,s.x,s.y,s.z,color,normal,
                                  len(pts),floats.get("_Cut",0),len(tris)*3))
            numbers(out,"f",pts)
            numbers(out,"f",[mh.m_Normals[j] for j in selected] if mh.m_Normals else [(0,1,0)]*len(pts))
            numbers(out,"f",[mh.m_UV0[j][:2] for j in selected] if mh.m_UV0 else [(0,0)]*len(pts))
            numbers(out,"i",tris)
            if skin:
                out.write(struct.pack("<i", len(renderer.m_Bones)))
                for bone, bind in zip(names,mesh.m_BindPose,strict=True):
                    text(out,bone)
                    out.write(struct.pack("<16f",*(getattr(bind,f"e{i}{j}") for i in range(4) for j in range(4))))
                numbers(out,"i",indices)
                numbers(out,"f",[mh.m_BoneWeights[j] for j in selected])
            count+=1
        visit(root,"")
        if not count:
            raise ValueError("Empty geometry: " + name)
        self.emit(name+".mesh",struct.pack("<i",count)+out.getvalue())
        self.counts[name]=count

    def build(self):
        stats = {v["key"]:v for v in json.loads(self.raw("Loadouts"))["weapons"]}
        if set(KEYS)-stats.keys():
            raise ValueError("Source game does not contain the full firearm set")
        self.emit("Optics.json",self.raw("Optics"))
        self.emit("SightCatalog.json",self.raw("SightCatalog"))
        self.arms=self.track_names("G36_motion")
        self.legs=self.track_names("HeroActions")
        self.emit("Travel.anim",self.raw("HeroActions"))
        self.emit("players", "\n".join(HEROES).encode())
        for hero in HEROES:
            self.model("Arms"+hero,hero,skin=True)
            self.model("Legs"+hero,hero,skin=True,lower=True)
            print(hero, self.counts["Arms"+hero], self.counts["Legs"+hero],flush=True)
        for key in KEYS:
            self.model(key)
            self.emit(key+".anim",self.raw(key+"_motion"))
            if self.find(key+"Parts"):
                self.model(key+"Parts")
                self.emit(key+"Parts.anim",self.raw(key+"Parts_motion"))
            if self.find("botlod/"+key):
                self.model(key+"LOD","botlod/"+key)
            if self.find("optic"+key):
                self.model("Optic"+key)
            self.audio(key+"Fire")
            if stats[key]["reload"]>0:
                self.audio(key+"Reload")
            print(key,self.counts[key],"surfaces",flush=True)
        for item in json.loads(self.raw("SightCatalog"))["items"]:
            for suffix in ("_1p","_3p"):
                name = item["id"]+suffix
                if self.find("sights/"+name):
                    self.model(name,"sights/"+name)
        self.emit("storm67-armory-v1", "\n".join(KEYS).encode())
        print(len(self.images),"textures,",len(self.counts),"models")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("game",type=Path)
    parser.add_argument("--project",type=Path,default=Path(__file__).resolve().parents[1])
    args=parser.parse_args()
    root=args.game.resolve(strict=True)
    data=root if (root/"data.unity3d").is_file() else root/"未命名行动_Data"
    if not (data/"resources.resource").is_file():
        parser.error("Select the original player directory or its _Data directory")
    folder=args.project.resolve(strict=True)/"Assets"/"StreamingAssets"
    if not folder.is_dir():
        parser.error("Expected the Storm67 Unity project")
    dest=folder/"LocalArms67.pack"
    with tempfile.TemporaryDirectory(prefix="storm67-") as scratch:
        temp=Path(scratch)/dest.name
        with zipfile.ZipFile(temp,"w",compression=zipfile.ZIP_STORED) as writer:
            job=Export(data,writer)
            job.build()
        with zipfile.ZipFile(temp) as reader:
            for name,expected in job.hashes.items():
                if sha256(reader.read(name)).hexdigest()!=expected:
                    raise ValueError("Checksum failed: "+name)
        import shutil
        # The temporary directory may be on another drive. Replace the last good pack only after validation.
        with tempfile.NamedTemporaryFile(dir=folder, prefix="LocalArms67-", suffix=".partial",delete=False) as dst:
            pending=Path(dst.name)
            try:
                with temp.open("rb") as src:
                    shutil.copyfileobj(src,dst,1024*1024)
                dst.close()
                pending.replace(dest)
            finally:
                dst.close()
                pending.unlink(missing_ok=True)
        print("Verified",len(job.hashes),"entries:",dest)


if __name__=="__main__":
    main()
