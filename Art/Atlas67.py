"""Adapt the supplied control table. Only geometry and game labels are exported."""
from Stamp67 import *
from html.parser import HTMLParser
class DataBlock(HTMLParser):
    def __init__(self):
        super().__init__()
        self.active=False
        self.payload=''
    def handle_starttag(self,tag,attrs):
        self.active=tag=='script' and dict(attrs).get('id')=='data'
    def handle_endtag(self,tag):
        if tag=='script':self.active=False
    def handle_data(self,data):
        if self.active:self.payload+=data

# Source order is a serialization order. The playable lanes are ordered separately.
# Each pair of consecutive entries in breach is a sector, labels restart at A.
SETS=[
  [
    [(2,'北岸营区',(-1,0)),(3,'一号机库',(-.4,.8)),(4,'南岸库区',(.4,.8)),(5,'储油区',(1,.1)),(7,'沉船平台',(1,.6))],
    [(1,'雷达阵地',(-1,.4)),(5,'北湾滩头',(-.7,.7)),
     (2,'北岸营区',(-1,.3)),(6,'营区码头',(-1,.2)),
     (3,'沉船平台',(1,.6)),(8,'一号机库',(-.2,1)),
     (10,'南岸库区',(.45,.8)),(11,'储油区',(1,.5)),
     (9,'西侧仓区',(1,-.3)),(7,'西港船坞',(.5,-1))]],
  [
    [(2,'奥林匹斯',(-1,-.4)),(1,'克拉广场',(-.4,-1)),(5,'排水隧道',(-1,-.2)),(4,'礼堂花园',(-1,-.45)),(3,'艺廊酒店',(-1,-.34))],
    [(1,'酒店大堂',(-1,-.4)),(5,'空中庭院',(-1,.4)),
     (2,'排水隧道',(-1,-.1)),(6,'礼堂花园',(-1,-.5)),
     (3,'西侧艺廊',(-.55,-1)),(7,'东侧艺廊',(-1,-.55))]]
]
# Adjacent alternatives for open-water, subterranean and elevated markers.
# Applied only to staging points. Flag coordinates and authored outlines retain their registration.
FORWARD=[
 [
 [ (94,180),(179,145) ], [ (221,7),(215,-99) ],[(215,-169),(111,-183)],[(69,-186),(-27,-164)],[(70,28),(118,51)]
 ],[
 [(-108,213),(-14,181)],[(-125,159),(-35,153)],[(94,180),(189,145)],[(76,153),(176,127)],
 [(70,28),(118,51)],[(221,7),(215,-99)],[(215,-169),(111,-183)],[(69,-186),(-27,-164)],
 [(-105,-113),(-183,-51)],[(-186,-39),(-271,-25)]]]
VEGAS=[
 [[(-111,-86),(-8,-57)],[(-124,74),(-16,104)],[(-14,46),(26,108)],[(62,-42),(152,14)],[(82,126),(174,184)]],
 [[(-111,-86),(-8,-57)],[(-49,-145),(45,-132)],[(-14,47),(81,67)],[(55,-17),(157,22)],
 [(64,144),(159,197)],[(91,110),(189,144)]]]
out=root/'Assets/Resources/Tide/Routes.json'
def table(path):
    d=DataBlock()
    d.feed(Path(path).read_text(encoding='utf-8-sig'))
    maps=json.loads(d.payload)['maps']
    regions=[]
    for i,key in enumerate(('mp_atoll','mp_paradise')):
        entry=next(m for m in maps if m['id']==key)
        modes={}
        zero,M=axes(i)
        def local(v):
            x,h,z=(np.array(v)-zero)@M
            return [round(float(c),4) for c in (x,z,h)]
        def flat(pts):
            return [n for p in pts for n in p[:2]]
        for k,mode in enumerate(('conquest','breakthrough')):
            src=next(m for m in entry['modes'] if m['id']==mode)
            def rows(kind):return [r for r in src['records'] if r['kind']==kind]
            cp=rows('capture')
            if not k and not i:
                assert [v['group'] for v in cp[:7]]==list("ABCDEFG")
            if k:
                selected={entry[0] for entry in SETS[i][k]}
                assert selected=={n+1 for n,r in enumerate(cp) if r['shapes']},'Source flags have changed'
            points=[]
            for n,(index,label,direction) in enumerate(SETS[i][k]):
                r=cp[index-1]
                flag=local(r['co'])
                ring=flat([local(v) for v in max(r['shapes'],key=len)])
                assert abs(flag[0])<304 and abs(flag[1])<237 and len(ring)>=6
                raw='ABCDE'[n] if not k else str(n//2+1)+'AB'[n%2]
                ab=(FORWARD if not i else VEGAS)[k][n]
                points.append(dict(name=label,id=raw,source=index,x=flag[0],z=flag[1],alt=flag[2],
                                  outline=ring,entries=flat(ab),spawns=[]))
            if k:
                hq=[[-112,217],[-270,-24]] if not i else [local(rows('hq')[1]['co']),[167,218]]
            else:
                hq=[local(cp[x]['co']) for x in [0,5]] if not i else [local(rows('hq')[x]['co']) for x in (1,0)]
            headquarters=[dict(x=p[0],z=p[1],spawns=[]) for p in hq]
            # Resolve only trustworthy group tags. Otherwise choose a neighbouring dry candidate.
            pool=points+headquarters
            for r in rows('spawn'):
                x,z,y=local(r['co'])
                if abs(x)>303 or abs(z)>237:continue
                if not i and not k and r['group'] in list('ABCDEFG'):
                    index='BCDEGAF'.index(r['group'])
                else:index=min(range(len(pool)),key=lambda j:(x-pool[j]['x'])**2+(z-pool[j]['z'])**2)
                # The shipwreck has five explicit spawn markers. Do not mix in unlabeled sea or boat markers.
                if not i and not k and index==4 and r['group']!='G':continue
                p=pool[index]
                if (x-p['x'])**2+(z-p['z'])**2>62**2:continue
                p['spawns']+=[x,z]
            if not i and not k:
                wreck=points[4]
                assert wreck['source']==7 and wreck['id']=='E' and len(wreck['outline'])==8
                assert len(wreck['spawns'])==10,'Expected five G spawns'
            modes[mode]=dict(points=points,headquarters=headquarters)
            print('S67_ROUTE',key,mode,len(points),'flags',sum(len(p['spawns'])//2 for p in pool),'spawn candidates',flat(hq))
        if i==0:
            # Runtime tables use the complete reference lettering. New flags
            # borrow our already-vetted breakthrough staging; existing local
            # conquest spawns and HQs stay byte-for-byte the same.
            con=modes['conquest']
            old=con['points']
            breach=modes['breakthrough']['points']
            con['points']=[dict(v,id=letter,source=j+1) for j,(letter,v) in
                enumerate(zip('ABCDEFG',[breach[0],*old[:4],breach[9],old[4]]))]
        regions.append(modes)
    return dict(regions=regions)
if __name__=='__main__':
    source=Path(sys.argv[1]) if len(sys.argv)>1 else Path('C:/ACG Blender/战地风云6 地图/据点与复活点.html')
    d=table(source)
    out.write_text(json.dumps(d,separators=(',',':'),ensure_ascii=False),encoding='utf8')
