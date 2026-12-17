"""67风云 · Original uniforms, fitted voxel gear, vehicles and regional vegetation in metres."""
import os, json, math, random
import bpy
from mathutils import Vector

root=os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
bpy.ops.wm.read_factory_settings(use_empty=True)
random.seed(9033)
D='132035'; T='1D2E43'; K='101827'; R='FD5456'; S='46EFCD'; A='FFB737'; W='FFF3DB'; C='C8DBDE'
B='3974B1'; G='2A5977'; P='D8304B'; L='941E43'; M='627687'
K='111A20'; D='19252D'; T='2C3941'; M='627680'; W='E0DDC6'; C='9FB4B8'; G='1E4559'
S='49F3CA'; H='A8A9AA'; X='90FAFF'; Y='FFF7AF'; J='743D29'; A='FFB42D'
catalog=[]
def model(name):
    global mesh, name0, joints
    name0=name;mesh={};joints={}
    catalog.append((name0,mesh,joints))
def pivot(j,x,h,z):
    joints[j]=(x,h,z)
def b(x,h,z,w,t,d,c,j='body'):
    assert min(w,t,d)>0 and len(c)==6
    mesh.setdefault(j,[]).append((x,h,z,w,t,d,c))

def frame(role):
    model(['Lancer','Medic','Builder','Oracle'][role])
    cloth=['4D5842','67705D','60563F','465041'][role]
    accent=['C4A667','BFCEAB','D99C48','9A9F85'][role]
    plating=['7C7559','A5A589','8F7349','525B42'][role]
    for i,side in [(-1,'L'),(1,'R')]:
        leg='leg'+side; calf='shin'+side; arm='arm'+side; fore='fore'+side
        x=i*.123
        pivot(leg,x,.89,0);pivot(calf,x,.495,.012)
        pivot(arm,i*.298,1.395,0);pivot(fore,i*.325,1.103,.029)
        b(x,.71,0,.203,.401,.224,cloth,leg)
        b(x,.742,.018,.213,.204,.221,T,leg)
        b(x,.723,.138,.166,.197,.047,cloth,leg)
        for y in [.617,.768]:
            b(x,y,0,.22,.038,.251,D,leg)
            b(i*.238,y,-.021,.028,.025,.054,M,leg)
        b(i*.235,.709,.012,.074,.181,.17,L if role!=2 else J,leg)
        b(i*.266,.734,.012,.026,.067,.176,P,leg)
        b(i*.277,.739,.011,.014,.026,.039,accent,leg)
        b(x,.532,0,.179,.121,.212,K,leg)
        b(x,.36,-.012,.179,.322,.189,cloth,calf)
        b(x,.498,.102,.164,.149,.12,D,calf)
        b(x,.519,.145,.153,.072,.062,plating,calf)
        b(x,.456,.144,.123,.07,.057,L,calf)
        for j in range(3):b(x,.288+.049*j,.09,.16,.042,.054,T,calf)
        b(i*.219,.326,-.008,.026,.205,.172,M,calf)
        b(i*.236,.336,-.005,.014,.119,.052,S,calf)
        b(x,.202,-.027,.192,.086,.206,K,calf)
        b(x,.136,-.039,.212,.126,.226,T,calf)
        b(x,.095,.044,.213,.124,.337,D,calf)
        b(x,.074,.174,.198,.077,.131,cloth,calf)
        b(x,.036,.044,.222,.059,.353,K,calf)
        for j in range(3):b(x,.161,.027+j*.028,.113,.029,.016,M,calf)
        for j in range(6):b(i*.231,.028,-.092+j*.053,.013,.024,.036,T,calf)
        b(i*.297,1.351,.002,.171,.172,.226,D,arm)
        b(i*.322,1.259,.01,.163,.218,.173,cloth,arm)
        b(i*.338,1.398,0,.188,.161,.251,plating,arm)
        b(i*.349,1.477,0,.163,.051,.212,P,arm)
        b(i*.395,1.311,.003,.097,.092,.218,L,arm)
        b(i*.444,1.39,.006,.026,.116,.178,T,arm)
        b(i*.459,1.412,.012,.011,.049,.138,S,arm)
        for j in range(role+1):b(i*.46,1.359,.041-j*.031,.013,.024,.016,accent,arm)
        b(i*.325,1.142,.022,.175,.094,.18,K,arm)
        b(i*.326,1.113,-.028,.137,.107,.166,M,fore)
        b(i*.328,1.01,.021,.173,.247,.184,D,fore)
        b(i*.376,1.022,.03,.105,.174,.201,L,fore)
        b(i*.417,1.043,.034,.057,.118,.209,plating,fore)
        b(i*.449,1.065,.024,.018,.046,.16,S,fore)
        b(i*.328,.932,.027,.184,.053,.19,M,fore)
        b(i*.328,.885,.027,.17,.029,.176,accent,fore)
        b(i*.328,.815,.029,.135,.125,.139,K,fore)
        for j in range(4):b(i*.316,.763,-.024+j*.037,.107,.084,.032,cloth,fore)
        b(i*.264,.813,.078,.057,.084,.078,T,fore)
        # Articulated glove. Small knuckle pads follow the wrist, leaving the grip clear.
        for j in range(3):
            b(i*.394,.802,-.014+j*.039,.018,.052,.029,plating,fore)
        b(i*.392,.892,.038,.047,.061,.092,T,fore)
        b(i*.42,.892,.038,.009,.028,.057,S,fore)
    b(0,.916,-.009,.448,.17,.271,cloth)
    b(0,.991,-.008,.462,.099,.302,K)
    b(0,.986,.15,.123,.063,.029,C)
    b(0,1.145,-.009,.394,.324,.279,T)
    b(0,1.264,-.01,.453,.276,.281,cloth)
    b(0,1.39,-.023,.482,.133,.281,plating)
    b(0,1.462,-.002,.316,.101,.271,T)
    for i in [-1,1]:
        b(i*.184,1.284,.132,.068,.333,.077,D)
        b(i*.179,1.368,.159,.079,.062,.047,C)
        b(i*.182,1.188,.163,.071,.139,.036,L)
        b(i*.219,1.002,.079,.075,.123,.137,M)
        for j in range(2):
            b(i*(.054+.115*j),1.105,.161,.099,.143,.095,cloth)
            b(i*(.054+.115*j),1.139,.201,.103,.059,.033,T)
            b(i*(.054+.115*j),1.115,.218,.051,.028,.012,C)
        b(i*.199,1.416,-.074,.095,.113,.184,L)
    b(0,1.299,.15,.295,.178,.066,P)
    b(0,1.33,.183,.246,.073,.028,L)
    b(0,1.348,.203,.174,.019,.015,H)
    b(0,1.284,.186,.156,.05,.034,cloth)
    b(0,1.241,-.196,.41,.437,.151,D)
    b(0,1.251,-.277,.372,.356,.063,P)
    b(0,1.206,-.313,.282,.209,.029,L)
    for i in [-1,1]:
        b(i*.173,1.203,-.298,.062,.308,.085,T)
        for j in range(3):b(i*(.062+j*.031),1.114+j*.039,-.342,.04,.021,.026,S)
        if role==0:
            b(i*.223,1.31,-.246,.073,.285,.145,M)
            b(i*.226,1.341,-.252,.079,.106,.161,A)
            b(i*.225,1.14,-.257,.073,.039,.071,S)
        if role==2:
            b(i*.199,1.237,-.242,.119,.518,.143,M)
            for k in range(4):b(i*.199,1.083+k*.09,-.287,.127,.069,.101,accent if k%2==0 else D)
        if role==3:b(i*.163,1.524,-.208,.028,.495 if i==1 else .371,.025,K)
    if role==1:
        for j in [-1,1]:b(0,1.227,-.354,.221 if j<0 else .071,.071 if j<0 else .221,.021,accent)
    else:
        for j in range(3):b(0,1.242+j*.046,-.331,.159,.022,.028,accent if j==2 else M)
    b(0,1.447,-.299,.268,.044,.032,S)
    pivot('head',0,1.531,0)
    def h(x,y,z,w,t,d,c):b(x,y,z,w,t,d,c,'head')
    h(0,1.626,.016,.334,.244,.33,K)
    h(0,1.749,-.023,.375,.182,.359,plating)
    h(0,1.841,-.035,.307,.067,.301,plating)
    h(0,1.874,-.047,.195,.026,.24,P)
    for i in [-1,1]:
        h(i*.158,1.78,-.056,.087,.138,.286,L)
        h(i*.183,1.652,-.021,.079,.172,.19,T)
        h(i*.223,1.686,-.028,.027,.089,.129,plating)
        h(i*.239,1.688,-.025,.014,.037,.077,S)
        h(i*.135,1.622,.123,.083,.093,.122,L)
        h(i*.114,1.578,.147,.079,.113,.067,T)
        h(i*.077,1.832,.098,.041,.067,.127,M)
    h(0,1.649,-.169,.288,.17,.098,D)
    h(0,1.709,-.211,.219,.054,.028,S)
    h(0,1.598,.16,.196,.146,.094,T)
    h(0,1.55,.168,.132,.087,.056,M)
    for j in range(3):h(0,1.577+j*.027,.211,.119-j*.011,.016,.016,K)
    h(0,1.712,.171,.375,.131,.067,K)
    h(0,1.711,.201,.347,.093,.033,'273E46')
    h(0,1.709,.219,.322,.07,.017,'2A5977')
    h(0,1.68,.228,.241,.021,.016,'111D20')
    h(0,1.696,.23,.041,.046,.017,'36332A')
    h(-.073,1.731,.231,.126,.009,.014,'98AFAD')
    h(0,1.798,.179,.389,.053,.112,plating)
    h(0,1.809,.19,.219,.036,.108,'33362F')
    h(0,1.845,.156,.061,.092,.063,K)
    h(0,1.848,.194,.039,.037,.014,'727666')
    for s in [-1,1]:
        h(s*.139,1.758,.115,.066,.037,.148,cloth)
        h(s*.196,1.744,-.008,.048,.03,.256,'474836')
        h(s*.196,1.695,.091,.073,.131,.054,'525544')
        h(s*.211,1.668,.126,.018,.062,.041,D)
        for k in range(4):
            h(.127*s,1.815,-.132+.065*k,.07,.028,.046,(cloth,'93885B','797655','635B42')[k])
        for k in range(3):
            b(.133*s,1.381-k*.082,.182,.056,.042,.032,'473F2B')
            b(.16*s,1.381-k*.082,.186,.014,.046,.033,'897E67')
            b(.314*s,.986+.045*k,.119,.099,.042,.019,cloth,'foreL' if s<0 else 'foreR')
    h(.184,1.629,.161,.044,.023,.108,K)
    h(.142,1.622,.226,.103,.024,.021,K)
    h(.087,1.616,.23,.051,.035,.038,'393A33')
    h(0,1.544,.073,.297,.056,.26,cloth)
    h(0,1.581,.172,.158,.068,.07,'5F5D49')
    for k in range(4):
        h((k-1.5)*.032,1.582,.211,.017,.041,.017,'302E25')
    if role==3:
        for i in [-1,1]:
            h(i*.096,1.734,.253,.139,.137,.067,D)
            h(i*.096,1.736,.291,.084,.085,.016,S)
        h(-.227,1.868,0,.031,.316,.025,T)
    if role==1:
        h(0,1.84,.182,.159,.062,.053,accent)
        h(0,1.838,.181,.041,.109,.055,accent)
    if role==2:h(0,1.819,.247,.399,.034,.094,A)

for i in range(4):frame(i)


def incorporate(filename):
    path=os.path.join(root,'Art',filename)
    with open(path,'r',encoding='utf-8-sig') as source:
        exec(compile(source.read(),path,'exec'),globals())

incorporate('Outfit67.py')

incorporate('Transport67.py')

model('Lift')
for i in [-1,1]:
    b(i*.362,.298,-.142,.259,.474,.632,L)
    b(i*.379,.441,-.069,.309,.176,.393,P)
    b(i*.298,.732,-.169,.138,.429,.173,T)
    b(i*.298,.986,-.184,.058,.176,.069,S)
b(0,.213,0,.488,.371,.623,T)
b(0,.421,0,.397,.088,.525,C)
b(0,.435,.048,.12,.028,.365,S);b(0,.435,.046,.319,.03,.127,S)

model('Needle')
b(0,.044,0,.8,.089,.784,T);b(0,.268,0,.554,.501,.483,P)
b(0,1.118,0,.121,1.673,.129,M)
for k in range(4):b(0,1.371+.154*k,0,.441-.049*k,.059,.433-.048*k,S)
b(0,1.921,0,.262,.245,.262,D)
b(0,2.12,0,.128,.207,.128,S)

model('Core')
for k in range(-7,8):
    r=.067*(8-abs(k))
    b(0,k*.065,0,r,.067,r,S if k%3 else Y)
for i in [-1,1]:
    b(i*.374,0,0,.097,.097,.102,P)
    b(0,0,i*.374,.091,.102,.103,L)
    b(0,.609*i,0,.1,.11,.09,W)

# Eight foliage families, instanced at the measured origins in the two Blender scenes.
def palm(city):
    model('FanPalm' if city else 'Coconut')
    height=11.15 if city else 9.1
    bend=.27 if city else 1.24
    bark=['785536','654530','8F6D46','98784E']
    for j in range(25):
        t=(j+.37)/25
        w=.345+.144*(1-t)+.233*(j<2)+.18*(j>21)
        x=bend*math.sin(1.6*t);y=height*t
        b(x,y,0,w,height/25+.025,w,bark[(3*j)%4])
        b(x,y+.172,0,w+.058,.065,w+.058,'5B4738')
    for j in range(4):
        b(bend-.3+j*.21,height-.37,.218,.221,.256,.214,'A38C34' if j%2 else '875125')
    for j in range(14):
        a=j*2.399
        u,v=math.sin(a),math.cos(a)
        h=.715+2.35*j/14
        r=(2.84 if city else 3.64)*(1-.32*j/14)
        palette=['255234','387044','59863C','759A37','88AD47'] if city else ['1D5947','2B7752','418A4B','6FA939','9CBE40']
        for k in range(10):
            t=(k+.5)/10
            width=.135+math.sin(t*math.pi)*(.56 if city else .516)
            rise=h*t-(2.22-1.04*j/14)*t*t
            x=bend+r*u*t;z=r*v*t
            y=height+rise+.06*math.cos(j)
            tone=min(4,j//4+int(k>5))
            b(x,y,z,.29+abs(u)*r*.044+abs(v)*width,.226+.12*(k>=7),.29+abs(v)*r*.044+abs(u)*width,palette[tone])
            if k%2==0 and k>1:
                b(x+.54*width*v,y-.135,z-.54*width*u,.324,.292,.294,palette[max(0,tone-1)])
            if k<6 and j%2:b(x,y+.144,z,.115+abs(u)*.29,.109,.115+abs(v)*.29,palette[min(4,tone+1)])
palm(False);palm(True)
model('Cypress')
b(0,1.3,0,.33,2.61,.33,'705039')
for j in range(16):
    t=j/16
    w=.196+1.35*math.sin(.6+2.52*t)
    b(0,1.83+j*.38,0,w,.66,w,['234137','2A533D','3F683D','537536'][j//4])
    for k in range(3):
        a=k*2.084+j*.925
        b(w*.506*math.sin(a),1.9+j*.373,w*.534*math.cos(a),.475,.68,.386,['2D5038','436339','53753D','748938'][j//4])
model('LiveOak')
b(0,2.16,0,.534,4.4,.554,'664530')
for j in range(46):
    a=j*2.39;r=random.uniform(.8,3.8);h=7.76-.183*r*r+random.uniform(-.91,.73)
    x=r*math.cos(a);z=r*math.sin(a);w=random.uniform(.8,2.41)
    if j%6==0:b(x*.54,h*.715,z*.54,abs(x)+.2,.355,abs(z)+.2,'674E37')
    b(x,h,z,w,w*.75,w,random.choice(['2B5736','537436','567D4A','7F9743']))
    b(x,h+w*.46,z,w*.693,.534,w*.77,'739348')
model('Banana')
for j in range(9):
    u=math.sin(2.4*j);v=math.cos(2.4*j)
    for k in range(5):
        t=k*.25;y=.42+t*(1.12+.133*j)-.89*t*t
        b(t*u,y,t*v,.34+.21*abs(v),.62-.063*k,.31+.19*abs(u),['275538','426F2C','6E9A43','95B943'][j//3+(k==4)])
model('BoxHedge')
b(0,.623,0,2.3,1.24,.816,'33563D')
for j in range(9):
    b(j*.266-1.064,1.2,0,.267,.153+random.random()*.15,.896,'618540' if j%3 else '739934')
for blooms in [False,True]:
    model('Petal' if blooms else 'BeachShrub')
    for j in range(16):
        x=random.uniform(-.748,.748);z=random.uniform(-.68,.68)
        h=random.uniform(.46,1.19)-.33*(x*x+z*z)
        b(x,h*.5,z,.44,h,.46,random.choice(['356444','406B32','587937','73933C','829D42']))
        if j%2==0:b(x,h+.027,z,.162,.148,.176,random.choice(['E25E66','A63349','FF8B82']) if blooms else '89AD56')

model('Marker')
b(0,.27,0,.461,.552,.461,D)
b(0,2.574,0,.158,4.894,.158,M)
for k in range(4):b(0,1.06+k*.239,0,.181,.113,.181,A if k%2 else K)
b(0,4.871,.486,.212,.149,1.284,T)
b(0,4.846,1.103,.644,.246,.667,'46545B')
b(0,4.698,1.103,.592,.073,.636,Y)
for i in [-1,1]:b(i*.304,4.863,1.116,.056,.155,.681,A)
model('Case')
b(0,.519,0,1.273,1.044,1.311,'997347')
for i in [-1,1]:
    b(0,.509,i*.659,1.142,.942,.05,'836038')
    for j in range(6):
        b(i*.639,.524,-.522+j*.207,.063,.844,.163,'A98557')
        b(-.529+j*.215,.525,i*.682,.176,.789,.04,'BB9356')
        b((j-2.5)*.177,.194+j*.125,i*.729,.224,.141,.081,'715038')
    for j in [-1,1]:
        b(i*.611,.518,j*.621,.158,1.111,.176,'563927')
        b(.372*i,.524+.477*j,0,.116,.156,1.451,T)
    b(0,.564,i*.75,.447,.253,.03,W)
    for k in range(6):b((k-2.5)*.049,.547,i*.778,.02,.094,.037,K)
model('Reel')
for k in range(-5,6):
    w=1.043-.024*k*k
    b(0,.591+k*.088,0,w,.093,w,T if k%2 else D)
for k in [-1,1]:
    b(0,.593+k*.512,0,1.191,.151,1.184,'B48954')
    b(0,.591+k*.582,0,.363,.061,.356,K)
model('Depot')
b(0,.389,0,1.839,.786,1.123,T)
b(0,.829,0,1.866,.163,1.147,P)
for i in [-1,1]:
    for j in [-1,1]:
        b(.873*i,.461,.499*j,.214,.914,.21,D)
        b(.877*i,.931,.501*j,.184,.078,.199,A)
    b(0,.414,.576*i,1.419,.456,.063,L)
    for j in range(7):b((j-3)*.153,.433,.621*i,.077,.226,.08,S if j%2 else K)
for j in range(3):b(.383*(j-1),.934,0,.176,.065,.709,S)
model('Barrel')
for k in range(13):
    w=.692 if k in [0,4,8,12] else .641
    b(0,.044+k*.081,0,w,.084,w,T if w>.65 else 'C6572D' if k<6 else 'DC6730')
b(0,.536,0,.656,.134,.656,W)
b(.161,1.074,.146,.134,.051,.131,D)
incorporate('FieldKit67.py')
# One editable Blender mesh per articulated part. Vertices are contiguous per brick.
materials={}
def mat(code):
    if code not in materials:
        m=bpy.data.materials.new(code)
        m.diffuse_color=tuple((int(code[i:i+2],16)/255.)**2.2 for i in (0,2,4))+(1,)
        materials[code]=m
    return materials[code]
def world(v):return Vector((v[0],-v[2],v[1]))
for idx,(name,parts,axes) in enumerate(catalog):
    col=bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(col)
    origin=Vector(((idx%6-2.5)*14,(idx//6-2)*14,0));col['origin']=origin[:]
    for joint,boxes in parts.items():
        pivot3=world(axes.get(joint,(0,0,0)))
        v=[];faces=[];slots=[]
        for x,y,z,w,h,d,c in boxes:
            o=world((x,y,z))-pivot3
            k=len(v)
            v.extend([o+Vector((i*w/2,j*d/2,l*h/2)) for l in (-1,1) for j in (-1,1) for i in (-1,1)])
            faces.extend([tuple(k+i for i in q) for q in [(0,2,3,1),(4,5,7,6),(0,1,5,4),(1,3,7,5),(3,2,6,7),(2,0,4,6)]])
            if c not in slots:slots.append(c)
        me=bpy.data.meshes.new(name+'.'+joint);me.from_pydata(v,[],faces)
        for key in slots:me.materials.append(mat(key))
        for k,poly in enumerate(me.polygons):poly.material_index=slots.index(boxes[k//6][-1])
        obj=bpy.data.objects.new(name+' • '+joint,me);col.objects.link(obj)
        obj['joint']=joint;obj.location=origin+pivot3
        mod=obj.modifiers.new('Fine rim','BEVEL');mod.width=.003;mod.segments=1
bpy.context.view_layer.update()
def game(v):return [round(float(f),5) for f in (v.x,v.z,-v.y)]
records=[]
for group in bpy.data.collections:
    origin=Vector(group['origin'])
    joints=[]
    for obj in group.objects:
        blocks=[]
        verts=obj.data.vertices
        for i in range(len(verts)//8):
            points=[obj.matrix_world@verts[i*8+k].co-origin for k in range(8)]
            a=Vector([min(p[k] for p in points) for k in range(3)])
            d=Vector([max(p[k] for p in points) for k in range(3)])-a
            code=obj.data.materials[obj.data.polygons[i*6].material_index].name
            blocks.append(dict(p=game(a+d*.5),s=[abs(v) for v in game(d)],c=code))
        joints.append(dict(key=obj['joint'],pivot=game(obj.location-origin),blocks=blocks))
    records.append(dict(name=group.name,joints=joints))
with open(os.path.join(root,'Assets','Resources','Tide','Storm.json'),'w',encoding='utf8') as f:json.dump(dict(models=records),f,separators=(',',':'))
bpy.context.preferences.filepaths.save_version=0
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D':
            area.spaces.active.shading.color_type='MATERIAL'
            area.spaces.active.region_3d.view_distance=109
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(root,'Art','67风云.blend'))
print('STORM67_EXPORT',len(records),'assets',sum(len(p['blocks']) for r in records for p in r['joints']),'blocks')
