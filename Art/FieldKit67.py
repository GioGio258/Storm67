"""Join the voxelised art, plus original animated support props, to the editable art library."""
with open(os.path.join(root,'Art','Fit67.json'),'r',encoding='utf-8-sig') as source:
    voxels=json.load(source)
catalog[:]=[entry for entry in catalog if entry[0] not in voxels]
for key,rows in voxels.items():
    model(key)
    mesh['body']=list(rows)
    if key=='Bag':
        # Permanent medical patches on both broad faces.
        b(0,-.256,0,.32,.034,.204,'384233')
        for s in (-1,1):
            b(0,-.043,.125*s,.22,.188,.05,'45513F')
            b(0,-.04,.153*s,.163,.154,.014,'E0E2D2')
            b(0,-.04,.163*s,.044,.126,.008,'AC3D31')
            b(0,-.04,.163*s,.122,.043,.009,'AC3D31')
            b(.121*s,-.073,0,.029,.22,.282,'303F31')
    if key=='Depot':
        for s in (-1,1):
            b(.543*s,.655,0,.054,.394,.43,'2A423C')
            b(.577*s,.655,0,.017,.24,.082,'ACF6DA')
            b(.576*s,.655,0,.017,.081,.239,'ACF6DA')
            b(0,.1,.765*s,1.08,.085,.064,'97835E')
    if key in ['Fog','Gren']:
        for s in (-1,1):
            b(.03*s,.013,0,.008,.021,.058,'D6DCD6' if key=='Fog' else 'DA9D56')

def kit67():
    black='171E21'; iron='393E40'; edge='5D6662'; bone='C3C4B1'; coal='212B2A'; mint='61FFD2'; flame='E9953C'
    def shell(x,h,z,w,t,d,c):
        b(x,h,z,w,t*.81,d,c);b(x,h,z,w*.81,t,d*.91,c)
    def screen(x,y,z,w,h,color):
        b(x,y,z,w,h,.027,black)
        b(x,y,z-.015,w-.021,h-.019,.005,'132B2C')
        for k in range(3):b(x-w*.39+w*.16*k,y-h*.13,z-.019,w*.112,.013,.004,color)
        for k in range(6):b(x+(k-2.5)*w*.12,y+h*.147,z-.019,w*.075,.005,.004,edge if k>3 else bone)
    model("Stim")
    for j in range(18):
        w=.054 if j in (0,1,7,13,16) else .044
        shell(0,-.04,-.104+.014*j,w,w,.015,iron if j<7 else flame if j<9 else bone if j<14 else coal)
    for s in (-1,1):
        for j in range(4):b(.023*s,-.033,.016*j+.015,.004,.012,.011,mint)
        b(.022*s,-.056,-.044,.009,.022,.103,'9E582B')
    shell(0,-.04,-.123,.042,.042,.029,flame)
    model("Reviver")
    for s in (-1,1):
        x=.104*s
        shell(x,0,0,.117,.081,.185,'BAA481')
        b(x,.042,.003,.104,.018,.167,iron)
        b(x,.051,.003,.087,.005,.14,'8D9290')
        b(x,-.047,.003,.097,.016,.144,coal)
        for z in (-.059,.063):b(x,-.091,z,.059,.093,.027,black)
        for n in range(10):b(x,-.135,(n-4.5)*.014,.054,.039,.016,iron if n%2 else coal)
        b(x,.004,-.096,.076,.048,.019,black)
        b(x,.007,-.107,.046,.017,.005,mint if s<0 else flame)
        for n in range(15):
            b(x*(1-n/14),-.038-.073*math.sin(n*.226),.08+.023*math.sin(n*.214),.022,.025,.02,coal)
    model("Welder")
    shell(0,-.012,0,.116,.127,.195,'775739')
    shell(0,-.011,.101,.084,.085,.114,iron)
    for n in range(7):
        shell(0,.015+.009*n,.16+.017*n,.05,.05,.027,edge if n<5 else flame)
    b(0,-.098,-.021,.067,.137,.085,black)
    for n in range(5):b(0,-.059-n*.019,-.021,.078,.01,.093,iron)
    b(0,-.174,-.021,.114,.046,.132,'89532F')
    for s in (-1,1):
        for j in range(9):b(.059*s,-.007,.014*j-.068,.012,.054,.008,flame if j%3==0 else iron)
    screen(0,.002,-.104,.097,.072,mint)
    model("Charge")
    shell(0,-.004,0,.209,.146,.114,'6A7054')
    for s in (-1,1):
        b(.073*s,-.004,0,.028,.157,.123,'30392D')
        b(.073*s,.019,-.065,.033,.031,.009,'918562')
    screen(0,.008,-.064,.109,.089,flame)
    b(0,-.046,-.065,.076,.013,.007,'9F4638')
    model("Scan")
    shell(0,-.089,0,.183,.186,.126,'49594A')
    for s in (-1,1):
        b(.069*s,-.084,0,.029,.203,.127,'263432')
        b(.073*s,-.199,0,.049,.036,.159,iron)
        b(.071*s,.047,0,.019,.106,.024,black)
        b(.071*s,.104,0,.022,.018,.026,mint)
    screen(0,-.056,-.068,.135,.091,mint)
    for j in range(3):
        for i in range(4):b(.024*(i-1.5),-.106-.021*j,-.068,.018,.014,.015,iron if i!=3 else bone)
    for k in range(3):shell(0,.011+.022*k,0,.113-.018*k,.024,.094-.009*k,iron if k!=1 else mint)

kit67()
