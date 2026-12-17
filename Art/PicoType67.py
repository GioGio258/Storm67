"""Small OFL Chinese font for the headset. Keep letters, controls, map labels and callsigns."""
from pathlib import Path
from fontTools.ttLib import TTFont
from fontTools import subset
from fontTools.varLib.instancer import instantiateVariableFont
import sys,json
root=Path(__file__).resolve().parents[1]
src=Path(sys.argv[1]) if len(sys.argv)>1 else Path("C:/Windows/Fonts/NotoSansSC-VF.ttf")
out=root/"Production"/"Pico"
font=TTFont(src)
licence=font['name'].getDebugName(13) or ''
assert "SIL Open Font License" in licence and "SIL OPEN FONT LICENSE" in (out/'OFL.txt').read_text(encoding='utf8')
chars=set(chr(i) for i in range(32,127))
def collect(val):
    if isinstance(val,str):chars.update(val)
    if isinstance(val,list):
        for item in val:collect(item)
    if isinstance(val,dict):
        for item in val.values():collect(item)
for folder in (root/"Assets"/"Scripts",):
    for file in folder.rglob("*.cs"):collect(file.read_text(encoding="utf-8-sig"))
for file in (root/"Assets"/"Resources"/"Tide").glob("*Sites.json"):
    collect(json.loads(file.read_text(encoding='utf-8-sig')))
chars.difference_update('\n\r\t\ufeff')
mapping=font.getBestCmap()
missing={c for c in chars if ord(c) not in mapping}
assert not {c for c in missing if 0x3400<=ord(c)<0xa000},missing
for weight,label in ((450,"Book"),(700,"Bold")):
    work=TTFont(src)
    opt=subset.Options()
    opt.name_IDs=['*'];opt.layout_features=[];opt.drop_tables+=["DSIG"]
    sub=subset.Subsetter(options=opt)
    sub.populate(unicodes={ord(c) for c in chars})
    sub.subset(work)
    work=instantiateVariableFont(work,{'wght':weight},inplace=True)
    # The subset uses a distinct name and retains the copyright and OFL notices.
    name='Storm67SC'+label
    names=work["name"]
    for idx in (1,2,3,4,6,16,17,25):
        names.removeNames(nameID=idx)
    for idx,value in ((1,name),(2,"Regular"),(3,name+'-2.04'),(4,name),(6,name)):
        names.setName(value,idx,3,1,0x409)
    work['OS/2'].fsSelection=(work['OS/2'].fsSelection & ~33)|64
    work['head'].macStyle=0
    target=out/(name+'.ttf')
    work.save(target)
    saved=TTFont(target)
    assert set(map(ord,chars-missing))<=saved.getBestCmap().keys()
    print('S67_PICO_TYPE',target.name,len(saved.getBestCmap()),'bytes',target.stat().st_size,'missing',sorted(missing))
