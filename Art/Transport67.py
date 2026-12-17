"""Original storm-response fleet. Every joint is exported on its own pivot."""
RUBBER='14191C';TIRE='202528';ROAD='303232';DUST='A49170';OLIVE='697159'
CARBON='282F30';STEEL='58605E';HARD='3D4947';OCHRE='A98656';SAND='C2AF85'
MOSS='7D805F';SMOKE='1C3642';BLUE='2A5977';ICE='4582A4';RED='FF323A'
WHITE='DDD7BE';YELLOW='ECB252';RIM='85897E';VOID='101515';TAN='AB976E'
def stripe67(x,y,z,step,axis,side,joint='body',col=WHITE):
    shape=['1110111','1000001','1110010','1010100','1110100']
    for r,line in enumerate(shape):
        for k,on in enumerate(line):
            if on=='0':continue
            u,v=(k-3)*step,(2-r)*step
            if axis=='x':b(x,y+v,z+u*side,.019,step*.979,step*.98,col,joint)
            elif axis=='z':b(x-u*side,y+v,z,step*.979,step*.98,.019,col,joint)
            else:b(x+u,y,z+v,step*.979,.019,step*.98,col,joint)

def tyre(x,y,z,r,w,s,key,spare=False):
    pivot(key,x,y,z)
    def box(a,h,d,u,v,j,c):
        if spare:b(x+d,y+h,z-a,j,v,u,c,key)
        else:b(x+a,y+h,z+d,u,v,j,c,key)
    for k in range(-7,8):
        t=k/7.56;d=math.sqrt(max(.06,1-t*t))
        box(0,t*r,0,w,.137*r,r*d*1.94,RUBBER)
        if abs(k)<6:
            a=math.sqrt(max(0,1-(k/5.6)**2))
            box(s*w*.491,t*r,0,.048,.134*r,1.365*a*r,TIRE)
    for k in range(24):
        a=k*math.tau/24;u=math.sin(a);v=math.cos(a)
        box(s*w*.056*(-1)**k,.94*r*u,.94*r*v,w*.93,r*.24,r*.23,ROAD if k%2 else TIRE)
    for k in range(-4,5):
        d=math.sqrt(max(0,1-(k/4.61)**2))
        box(s*(w*.5+.021),k*r*.124,0,.049,r*.128,r*1.14*d,STEEL if k%2 else HARD)
    for k in range(8):
        a=k*math.pi/4
        box(s*(w*.5+.051),.399*r*math.sin(a),.399*r*math.cos(a),.021,.067,.067,VOID)
        box(s*(w*.5+.056),.254*r*math.sin(a),.254*r*math.cos(a),.032,.034,.034,RIM)
    box(s*(w*.5+.06),0,0,.116,r*.409,r*.417,CARBON)
    box(s*(w*.5+.11),0,0,.035,.126,.127,TAN)
def beacon(x,y,z,s,h=1.1):
    b(x,y+.086,z,.115,.201,.109,RUBBER)
    b(x,y+h/2+.116,z,.026,h,.026,CARBON)
    b(x,y+h*.94+.12,z,.035,.125,.037,WHITE)
    b(x,y+h+.129,z,.038,.045,.039,S)
def glassbox(x,y,z,w,h,d):
    b(x,y,z,w,h,d,BLUE)
    b(x,y+.28*h,z,w+.005,.102*h,d+.005,ICE)
    b(x,y-.399*h,z,w+.006,.19*h,d+.005,SMOKE)
def supply(x,y,z,w,h,d,c):
    b(x,y,z,w,h,d,c)
    b(x,y+.38*h,z,w+.02,.078,d+.018,CARBON)
    for s in [-1,1]:
        b(x+w*.292*s,y,z,.044,h+.027,d+.036,OLIVE if c!=OLIVE else TAN)
    b(x,y+.008,z-d*.501,w*.35,h*.31,.023,WHITE)
    b(x,y+.028,z-d*.504,w*.27,.018,.026,STEEL)
def projector(y,z,style):
    # Fictional field array: rotating shoulder shell, articulated energy fins and ceramic panes.
    def c(x,h,a,w,height,d,col,j='crown'):b(x,y+h,z+a,w,height,d,col,j)
    pivot('crown',0,y,z)
    if style==1:
        pivot('lattice',0,y+.406,z+.94)
        c(0,.01,0,2.1,.334,2.043,HARD)
        c(0,.183,0,2.368,.242,2.363,OLIVE)
        c(0,.434,-.228,2.466,.511,2.594,L)
        c(0,.698,-.289,2.266,.117,2.439,MOSS)
        c(0,.791,-.132,1.976,.095,1.85,OLIVE)
        for side in [-1,1]:
            for n in range(6):
                a=.198+n*.12
                c(side*(1.363-.05*n),.445,a,.449,.498,.184,OLIVE if n%2 else MOSS)
                c(side*(1.27-.05*n),.717,a,.412,.092,.183,TAN if n==1 else OLIVE)
            for k in range(6):
                c(1.302*side,.443,-1.34+.249*k,.199,.498,.213,HARD if k==1 else MOSS)
                c(1.406*side,.461,-1.34+.249*k,.017,.103,.188,P)
            c(side*.806,.884,-.332,.583,.123,.631,CARBON)
            c(side*.806,.972,-.358,.493,.085,.525,OLIVE)
            c(side*.881,1.063,-.243,.19,.124,.114,STEEL)
            c(side*.881,1.07,-.18,.134,.067,.021,BLUE)
            c(side*.922,1.481,-1.244,.031,1.7,.029,CARBON)
            c(side*.922,2.327,-1.244,.042,.084,.042,WHITE)
            for k in range(5):c(side*.664,.392,-1.548,.067,.454,.047+k*.038,OLIVE)
            c(side*1.276,.667,-1.527,.106,.159,.079,RED)
            c(side*(.174),.408,1.28,.157,.385,.891,HARD,'lattice')
            for n in range(8):
                c(side*.104,.407,1.64+n*.21,.122,.163,.183,CARBON if n%3 else MOSS,'lattice')
                c(side*.169,.402,1.64+n*.21,.018,.068,.168,STEEL,'lattice')
            c(side*.097,.402,3.319,.148,.213,.377,STEEL,'lattice')
            c(side*.098,.406,3.511,.097,.092,.031,S,'lattice')
        c(0,.41,2.24,.099,.098,2.28,SMOKE,'lattice')
        for k in range(5):
            c(0,.41,1.48+k*.428,.387,.212,.064,DUST if k==4 else HARD,'lattice')
        c(0,.396,-1.574,.766,.361,.089,CARBON)
        stripe67(0,y+.396,z-1.63,.061,'z',-1,'crown')
    else:
        size=.78 if style==2 else .98 if style==3 else .86 if style==4 else 1.
        pivot('lattice',0,y+.291,z+.241)
        c(0,.017,0,.835*size,.154,.825*size,HARD)
        c(0,.109,0,.692*size,.088,.708*size,VOID)
        c(0,.207,0,.64*size,.191,.639*size,P)
        c(0,.32,-.125,.473*size,.331,.422*size,CARBON)
        c(0,.53,-.075,.424*size,.108,.398,OLIVE if style!=4 else TAN)
        for side in [-1,1]:
            c(side*.31*size,.293,-.064,.124,.315,.561,OLIVE if style!=4 else STEEL)
            c(side*.381*size,.271,-.15,.048,.119,.242,TAN)
            c(side*.193,.366,.193,.172,.177,.212,STEEL,'lattice')
            c(side*.19,.384,.31,.149,.106,.026,BLUE,'lattice')
            c(side*.181,.41,.327,.088,.036,.023,S,'lattice')
            for j in range(5):
                c(side*.085,.264,.316+j*.145,.107,.116,.126,CARBON if j%2 else HARD,'lattice')
            c(side*.093,.264,.956,.131,.135,.263,STEEL,'lattice')
            c(side*.093,.264,1.092,.061,.071,.016,S,'lattice')
        c(0,.314,.671,.047,.03,.776,SMOKE,'lattice')
        c(0,.341,-.356,.38,.172,.069,L)
        stripe67(0,y+.338,z-.399,.025,'z',-1,'crown')
def caravan():
    # 「苍原」 Eight independent hubs, a chamfered hull and an inset boarding ramp.
    model('Caravan')
    dune='9D8966';ash='636454';clay='B59D70';shade='514E40'
    b(0,.61,-.12,1.9,.52,4.52,CARBON)
    b(0,.93,-.04,2.24,.55,5.08,shade)
    b(0,1.26,-.04,2.72,.38,5.35,dune)
    for k in range(7):
        a=2.61-k*.185
        b(0,1.486+.069*k,(a-2.59)/2,2.635-k*.076,.074,a+2.59,clay if k in (0,5) else dune)
    b(0,1.975,-.573,2.008,.086,3.951,SAND)
    b(0,2.027,-.432,1.786,.044,3.358,ash)
    for k in range(7):
        b(0,1.244-.072*k,2.586-.117*k,2.439-k*.081,.083,.176,shade if k<5 else HARD)
    for s in (-1,1):
        for i,z in enumerate((-1.938,-.746,.617,1.853)):
            b(s*.96,.603,z,.545,.46,.239,HARD)
            tyre(s*1.181,.533,z,.519,.396,s,'w%d%d'%(i,int(s>0)))
            b(s*1.29,1.133,z,.382,.101,1.118,shade)
            b(s*1.347,1.257,z,.236,.214,1.051,clay if i%2 else dune)
            for x1 in (-.35,.35):b(s*1.472,1.253,z+x1,.02,.055,.07,STEEL)
            b(s*1.345,1.418,z,.158,.068,1.107,SAND)
            if i<3:
                b(s*1.287,1.589,z-.021,.127,.319,.982,HARD)
                b(s*1.339,1.591,z-.021,.062,.243,.916,P if i in (1,2) else ash)
                for off in (-.354,.354):b(s*1.382,1.6,z+off,.03,.203,.044,RIM)
                if i==1:stripe67(s*1.379,1.596,z-.014,.037,'x',s)
                if i!=1:
                    for m in range(4):b(s*1.375,1.519+.049*m,z,.023,.024,.597,shade)
            if i in (0,3):b(s*1.189,.7,z+(.56 if i==3 else -.56),.389,.743,.076,RUBBER)
        for k in range(3):
            b(s*.562,1.754+.056*k,1.911-.157*k,.728,.078,.199,SMOKE if k!=1 else ICE)
        b(s*.962,1.382,2.611,.411,.208,.114,CARBON)
        for i in (-1,1):b(s*.962+i*.091,1.409,2.676,.146,.1,.041,Y if i<0 else WHITE)
        b(s*1.26,1.389,2.554,.097,.097,.117,A)
        b(s*.767,.891,2.317,.147,.31,.267,CARBON)
        b(s*.931,1.461,-2.613,.461,.964,.15,ash)
        b(s*.934,1.575,-2.713,.337,.094,.069,RED)
        b(s*.928,1.458,-2.711,.335,.072,.062,Y)
        b(s*1.18,.82,-2.649,.381,.302,.076,CARBON)
        supply(s*.64,2.137,-1.939,.579,.282,.745,TAN if s==1 else OLIVE)
        beacon(s*.982,1.91,-2.231,s,.746 if s==1 else 1.042)
        b(s*.654,2.06,1.013,.607,.071,.382,shade)
        for i in range(4):b(s*.654,2.113,.86+i*.093,.48,.048,.045,STEEL)
        b(s*.954,1.846,.348,.227,.153,.443,shade)
        glassbox(s*.996,1.912,.31,.221,.092,.331)
        for k in range(4):b(s*.686,1.272+.164*k,-2.706,.062,.075,.043,HARD)
    b(0,1.276,-2.643,1.264,1.244,.109,shade)
    b(0,1.293,-2.715,1.128,1.131,.064,clay)
    for i in range(5):b(0,.862+i*.116,-2.753,.96,.031,.042,dune)
    b(0,1.604,-2.759,1.035,.329,.046,P)
    stripe67(0,1.605,-2.8,.051,'z',-1)
    b(0,.618,-2.694,1.66,.111,.256,CARBON)
    b(0,1.409,2.611,1.136,.203,.129,P)
    for k in range(-4,5):b(k*.101,1.381,2.684,.066,.132,.029,HARD)
    projector(2.089,-.24,0)
caravan()

def kestrel():
    # 「云隼」Stylised, single-seat swept delta with stepped facets, a glass spine
    # and contrasting team bands. +z faces forward; the underside is at h=0.
    model('Kestrel')
    fog='8B9BA0';sky='A7B7B6';steel='536572';blue='324756'
    canopy='195168';cyan='69CADB';char='1E2F39';dark='21323F'
    # Continuous varying cross sections around the waist.
    for i in range(48):
        z=-5.15+i*.226
        t=max(0,(z-.36)/5.25)
        a=max(0,(-z-3.23)/2.39)
        w=(1.16-.46*a)*(1-.938*t**1.36)
        h=.938-.232*a-.711*t**1.93
        mid=1.176-.242*t*t
        base=steel if t<.69 else dark
        b(0,mid,z,w*2,h*.85,.235,base)
        b(0,mid-.505*h,z,w*1.512,h*.182,.231,blue)
        b(0,mid+.46*h,z,w*1.826,h*.183,.23,fog if t<.68 else blue)
        b(0,mid+.62*h,z,w*1.302,h*.166,.229,sky if t<.68 else char)
        b(0,mid+.756*h,z,w*.897,h*.156,.229,steel if t<.67 else char)
        if -3.72<z<.4:
            b(0,mid+.86*h,z,.48,.082,.231,P if i<13 else fog)
    for i in range(20):
        z=.461+i*.174
        t=(i-9.5)/10
        w=.525*math.sqrt(1-t*t)
        top=2.395-.735*t*t-.418*t
        b(0,1.641,z,2*w+.151,.302-.164*t,.18,char)
        base=1.558-.382*max(0,t)**2
        b(0,(base+top)*.5,z,2*w,top-base,.183,canopy if i not in (2,11,18) else dark)
        b(0,top,z,1.54*w,.084,.178,'398FA9' if i not in (2,11,18) else steel)
        if 3<=i<=10:b(-.369*w,top+.051,z,.104,.019,.174,cyan)
    for s in (-1,1):
        # Individually stepped planform, painted upper and lower surfaces.
        for i in range(31):
            u=i/30
            x=s*(.888+.152*i)
            leading=2.009-4.337*u
            trailing=-3.624+.861*u
            chord=leading-trailing
            y=1.181-.115*u
            t=.436-.31*u
            b(x,y,(leading+trailing)/2,.161,t,chord,steel)
            col=fog if i<21 else P if i<27 else sky if i<29 else blue
            b(x,y+t*.49,(leading+trailing)/2,.155,.07,chord-.149,col)
            b(x,y+t*.555,leading-.122,.161,.08,.233,sky if i<24 else col)
            b(x,y+t*.56,trailing+.112,.157,.082,.199,dark if i%9 else P)
            b(x,y-t*.496,(leading+trailing)/2,.155,.04,chord*.812,P if 22<=i<27 else blue)
            if 3<i<15:
                b(x,y+t*.537,leading-.61,.161,.077,.102,steel)
                b(x,y+t*.529,trailing+.685,.16,.091,.143,blue if i<13 else P)
        stripe67(3.259*s,1.297,-1.632,.115,'y',s,col=WHITE)
        b(s*5.451,1.103,-2.526,.191,.179,.769,dark)
        b(s*5.536,1.131,-2.296,.07,.092,.195,RED if s<0 else S)
        for i in range(13):
            x=s*(.834+i*.195)
            z=-4.362-.096*i
            b(x,1.237,z,.205,.157,1.729-i*.107,steel)
            b(x,1.316,z,.2,.043,1.599-i*.107,sky if i<9 else P)
        for i in range(18):
            y=1.395+.121*i
            z=-3.687-.072*i
            w=2.635-.094*i
            x=s*(1.095+.029*i)
            b(x,y,z,.18,.129,w,blue if i<15 else P)
            if i<15:
                b(x+s*.092,y,z-.048,.033,.125,w-.361,steel if i<6 else fog)
                b(x+s*.115,y,z-.405*w,.038,.127,.149,dark)
            if i==12:b(x,y+.008,z,.24,.048,w+.02,Y)
        b(s*1.542,2.611,-4.413,.152,.532,.787,blue)
        stripe67(s*1.628,2.606,-4.413,.08,'x',s)
        b(s*1.07,1.183,-.802,.668,.823,4.035,blue)
        b(s*1.028,1.593,-.996,.583,.161,3.81,steel)
        for i in range(8):
            b(s*1.123,1.683,-1.337+i*.164,.3,.046,.078,char)
        for i in range(7):
            b(s*(1.399-i*.043),1.191,1.119+i*.094,.071,.811-i*.055,.224,fog)
        b(s*.984,1.178,1.293,.369,.56,.272,char)
        for i in range(8):
            z=-3.047-i*.312
            b(s*.686,1.228,z,.976-i*.029,.793,.34,steel if i<5 else char)
            b(s*.68,1.617,z,.688,.18,.326,blue if i%3 else fog)
        b(s*.685,1.222,-5.431,.736,.656,.352,K)
        b(s*.685,1.222,-5.637,.583,.501,.074,cyan)
        b(s*.685,1.222,-5.682,.407,.285,.051,Y)
        for i in range(6):b(s*.685+.107*(i-2.5),1.215,-5.704,.033,.423,.047,blue)
    b(0,.59,-.84,.522,.337,4.186,blue)
    b(0,.33,-.759,.341,.273,2.261,char)
kestrel()

def tracked():
    model('Bastion')
    b(0,.719,-.056,2.733,.939,5.326,HARD)
    b(0,1.121,-.086,3.257,.684,5.689,OLIVE)
    b(0,1.478,-.274,3.364,.216,5.019,MOSS)
    for k in range(6):
        b(0,1.473-.099*k,2.265+.135*k,2.519,.142,.392,MOSS if k%2 else OLIVE)
        b(0,1.561-.103*k,2.278+.135*k,1.147,.052,.293,OLIVE)
    for s in [-1,1]:
        # Side load panels, suspension cases, tracks and return sprocket profiles.
        b(1.465*s,.612,-.011,.396,.722,4.718,CARBON)
        b(1.46*s,1.189,.028,.683,.08,5.529,TIRE)
        b(1.456*s,.093,-.061,.709,.142,4.651,TIRE)
        for end in [-1,1]:
            for k in range(6):
                b(1.467*s,.157+.162*k,(2.386+.102*k)*end,.676,.225,.204,RUBBER)
        track='treadL' if s<0 else 'treadR'
        pivot(track,0,0,0)
        for k in range(30):
            z=-2.268+.153*k
            b(1.462*s,.047,z,.728,.078,.115,HARD if k%2 else ROAD,track)
            b(1.802*s,.109,z,.093,.119,.091,STEEL,track)
        for k in range(7):
            x=s*1.537;z=(k-3)*.794
            y=.692 if k in (0,6) else .552
            tag='wtrack'+str(s)+'_'+str(k)
            pivot(tag,x,y,z)
            for i in range(-4,5):
                d=math.sqrt(max(.08,1.-(i/4.61)**2))
                b(x,y+i*.084,z,.447,.087,d*.773,TIRE,tag)
                if abs(i)<4:b(x+.219*s,y+i*.083,z,.084,.085,d*.532,OLIVE,tag)
            b(x+.296*s,y,z,.114,.213,.217,STEEL,tag)
            for n in range(6):
                b(x+s*.279,y+math.sin(n*1.0472)*.182,z+math.cos(n*1.0472)*.182,.041,.046,.048,VOID,tag)
        for k in range(9):
            z=(k-4)*.607
            b(1.73*s,1.11,z,.319,.731,.585,OLIVE if k%3 else MOSS)
            b(1.846*s,.812,z,.145,.253,.581,HARD)
            b(1.897*s,1.285,z,.038,.239,.593,P if k!=5 else DUST)
            b(1.553*s,1.529,z,.609,.163,.587,MOSS)
            b(1.452*s,1.624,z,.173,.051,.23,HARD)
            for m in [-1,1]:
                b(1.898*s,1.43,z+m*.207,.038,.049,.043,RIM)
                b(1.902*s,.962,z+m*.207,.041,.044,.041,STEEL)
        b(1.571*s,1.13,2.891,.536,.556,.187,OLIVE)
        b(1.443*s,1.27,3.019,.31,.173,.141,CARBON)
        b(1.427*s,1.294,3.097,.231,.114,.039,Y)
        b(1.716*s,1.261,3.007,.088,.096,.073,YELLOW)
        b(1.422*s,.635,2.803,.569,.435,.169,ROAD)
        b(1.377*s,.592,-2.782,.687,.713,.139,ROAD)
        b(1.53*s,1.195,-2.832,.346,.43,.223,CARBON)
        b(1.53*s,1.241,-2.963,.278,.092,.057,RED)
        b(.713*s,1.349,-2.94,.917,.204,.071,P)
        b(1.531*s,1.108,-2.963,.278,.076,.057,YELLOW)
        for m in range(5):b(.619*s,.96+m*.119,-2.968,1.072,.061,.124,STEEL)
        b(.683*s,1.604,-2.241,1.118,.111,1.127,CARBON)
        for k in range(10):b(.675*s,1.686,-2.704+k*.101,1.05,.049,.039,HARD)
        b(.71*s,1.61,1.576,.856,.124,.664,CARBON)
        b(.719*s,1.718,1.578,.775,.121,.557,OLIVE)
        for j in range(4):b(s*(.446+j*.177),1.826,1.691,.161,.094,.168,BLUE)
        supply(1.321*s,1.854,-2.23,.63,.424,1.149,TAN if s==1 else OLIVE)
        beacon(1.128*s,1.66,-1.621,s,1.71 if s<0 else 1.212)
        b(.824*s,.826,-3.016,.181,.18,.213,OCHRE)
    b(0,.871,-2.998,.866,.361,.114,CARBON)
    stripe67(0,.877,-3.069,.055,'z',-1)
    projector(1.646,.138,1)
tracked()

def cyclone():
    model('Cyclone')
    # A compact airlift with a single main rotor, a stepped glazed nose and a long tapered tail.
    b(0,1.617,.193,2.489,1.578,4.538,HARD)
    b(0,.739,.27,2.148,.483,4.647,OLIVE)
    b(0,.491,.24,1.799,.162,3.892,CARBON)
    b(0,2.474,.234,2.332,.351,4.077,OLIVE)
    for k in range(10):
        y=.798+k*.177
        width=2.197-.079*abs(k-4)
        z=3.756-abs(k-3)*.153
        b(0,y,(2.021+z)/2,width,.197,z-2.021,BLUE if 3<=k<=8 else OLIVE)
        if 3<=k<=8:
            b(0,y,z+.016,.098,.189,.146,HARD)
            b(.272,y,z+.027,.339,.078,.064,ICE if k==7 else BLUE)
        for s in [-1,1]:
            b(s*(width*.5-.026),y,z-.015,.147,.194,.211,HARD if k>2 else MOSS)
            b(s*(width*.5+.027),y,(z+1.79)*.5,.139,.191,z-1.771,SMOKE if k in [3,8] else BLUE if k>2 else OLIVE)
    for j in range(5):
        b(0,.769-j*.064,2.481+j*.134,1.977-.119*j,.188,.225,HARD if j%2 else L)
    for s in [-1,1]:
        b(s*.91,1.36,3.642,.176,.153,.212,CARBON)
        b(s*.91,1.36,3.776,.142,.117,.088,Y)
        b(s*1.229,1.623,1.675,.172,1.412,.213,MOSS)
        b(s*1.221,1.933,1.982,.121,.901,.493,BLUE)
        b(s*1.287,1.249,1.476,.127,.651,.151,OLIVE)
        for j in range(3):
            z=1.006-j*.874
            b(s*1.239,1.616,z,.163,1.636,.855,OLIVE if j!=2 else MOSS)
            b(s*1.332,1.846,z,.065,.719,.724,VOID)
            glassbox(s*1.365,1.85,z,.045,.603,.621)
            b(s*1.336,1.101,z,.079,.411,.871,P)
            b(s*1.401,1.386,z-.235,.064,.043,.194,TIRE)
            if j==1:stripe67(s*1.387,1.101,z,.041,'x',s)
        b(s*1.26,2.427,.357,.191,.117,2.838,HARD)
        b(s*1.246,2.551,.217,.151,.068,2.51,CARBON)
        b(s*1.091,1.971,-1.562,.316,1.24,.473,MOSS)
        for j in range(6):b(s*1.255,1.662+.11*j,-1.538,.104,.045,.418,TIRE)
        b(s*.684,2.705,-.491,.778,.562,2.518,HARD)
        b(s*.685,2.971,-.479,.642,.219,2.161,OLIVE)
        b(s*.686,2.685,.811,.642,.412,.154,CARBON)
        for k in range(5):b(s*(.419+k*.134),2.735,.906,.049,.297,.037,TIRE)
        b(s*.681,2.669,-1.999,.598,.391,.611,STEEL)
        b(s*.681,2.667,-2.328,.457,.299,.112,VOID)
        # Symmetric short side fairings with four team-coloured light cells.
        b(s*1.938,1.105,.427,1.359,.226,1.283,HARD)
        b(s*1.977,1.241,.369,1.141,.088,.876,OLIVE)
        for i in (0,1):
            x=s*(1.84+i*.55)
            b(x,.876,.47,.437,.418,1.45,STEEL)
            b(x,.875,1.219,.383,.339,.067,CARBON)
            b(x,.875,1.263,.283,.219,.035,P)
            b(x,.875,1.291,.164,.123,.043,Y)
            b(x,.913,-.279,.36,.25,.081,L)
        # Skids and their articulated-looking tapered braces.
        b(s*1.395,.092,.211,.176,.191,4.439,CARBON)
        for j in range(4):b(s*1.392,.139+.079*j,2.42+.136*j,.159,.159,.188,STEEL)
        for e in [-1,1]:
            for j in range(4):b(s*(1.027+.118*j),.645-.149*j,1.244*e,.173,.197,.176,HARD)
        b(s*1.43,.317,-.167,.197,.114,2.32,STEEL)
        b(s*1.438,2.51,1.591,.281,.12,.166,RED if s<0 else S)
        b(s*.661,1.044,-1.987,.751,.543,.541,L)
        b(s*.541,1.604,-2.125,.758,.512,.225,OLIVE)
    for k in range(16):
        t=k/16.
        b(0,1.582+t*1.049,-1.93-k*.319,1.881-1.525*t,1.392-.969*t,.36,HARD if k%4 else OLIVE)
        if k>7 and k<12:
            b(0,1.59+t*1.051,-1.93-k*.319,1.91-1.513*t,1.411-.927*t,.331,P if k!=10 else DUST)
    for j in range(9):b(0,2.57+j*.221,-6.434-.081*j,.268, .246,1.256-.085*j,OLIVE if j<6 else YELLOW if j<8 else CARBON)
    b(0,2.429,-5.671,3.077,.129,.624,MOSS)
    for s in [-1,1]:b(s*1.416,2.471,-5.689,.209,.281,.611,P)
    b(0,3.232,.013,.541,.603,.513,CARBON)
    b(0,3.531,.013,.301,.591,.294,STEEL)
    b(0,3.68,.013,.858,.139,.864,CARBON)
    b(0,3.91,.013,.169,.208,.168,HARD)
    tag='rotorMain';pivot(tag,0,3.793,.013)
    for k in range(4):
        sign=-1 if k>1 else 1
        for offset,w,d,fill in [(.65,.231,1.27,STEEL),(3.069,.335,3.987,CARBON),(5.423,.287,.808,RUBBER),(5.944,.293,.277,YELLOW),(6.201,.267,.239,CARBON)]:
            if k%2:b(sign*offset,3.793,.013,d,.081,w,fill,tag)
            else:b(0,3.793,.013+sign*offset,w,.081,d,fill,tag)
    tag='tailFan';pivot(tag,-.269,3.267,-6.898)
    for s in [-1,1]:
        b(-.267,3.267+s*.554,-6.898,.085,1.105,.157,CARBON,tag)
        b(-.267,3.267,-6.898+s*.554,.085,.157,1.105,CARBON,tag)
        b(-.267,3.267+s*1.076,-6.898,.087,.164,.158,YELLOW,tag)
        b(-.267,3.267,-6.898+s*1.076,.087,.157,.164,YELLOW,tag)
    b(-.147,3.267,-6.898,.465,.186,.181,HARD)
    projector(.819,3.271,2)
cyclone()

def skiff():
    # Breakwater • wave-piercing voxel launch, chin flare, low bridge, twin wakes.
    model('Breakwater')
    grey='697D82';deck='929D92';keel='283E49';sill='475F65';mint='79C7CE'
    pitch=.174
    for i in range(44):
        z=-3.48+pitch*i
        u=max(0,(i-28)/15)
        w=2.98-.22*max(0,(4-i)/4)-2.65*u**1.57
        y=.714+.337*u*u
        for j in range(5):
            rank=j/4
            b(0,y-.92+j*.19,z,w*(.42+.558*rank),.214,pitch+.006,keel if j<2 else sill if j==2 else grey)
        b(0,y-.026,z,w,.115,pitch+.005,deck if i%7 else grey)
        b(0,y-.52,z,w*.81,.083,pitch+.01,L)
        for s in (-1,1):
            x=w*s*.492
            b(x,y-.302,z,.149,.255,pitch+.012,CARBON)
            b(x,y-.288,z,.168,.081,pitch+.018,RUBBER)
            b(x,y-.086,z,.101,.144,pitch+.007,P if 4<i<15 or 24<=i<=37 else sill)
            if i%4==1:b(x,y-.26,z,.18,.283,.047,STEEL)
            if i<38:
                b(s*w*.434,y+.064,z,.143,.127,.177,grey)
                if i%6==2:
                    b(s*w*.425,y+.217,z,.038,.276,.048,STEEL)
                    b(s*w*.421,y+.359,z,.144,.062,.145,WHITE)
                b(s*w*.424,y+.339,z,.036,.034,.184,STEEL)
    # Recessed aft work deck, twin thruster covers and ribbed swim step.
    b(0,.488,-3.775,2.514,.203,.49,keel)
    for i in range(12):b((i-5.5)*.195,.62,-3.841,.137,.067,.354,grey)
    for s in (-1,1):
        b(.813*s,.039,-3.641,.63,.811,.615,CARBON)
        b(.813*s,.361,-3.747,.591,.202,.541,sill)
        b(.813*s,.096,-3.966,.493,.358,.071,VOID)
        for j in range(3):b(.813*s,-.021+j*.115,-4.012,.436,.039,.042,STEEL)
        b(.794*s,.828,-3.101,.592,.258,.679,sill)
        for j in range(6):b(.794*s,.979,-3.328+j*.091,.491,.063,.057,CARBON)
        b(.762*s,.851,-3.463,.399,.102,.04,S)
        supply(.983*s,.912,-1.764,.448,.361,.784,OLIVE)
        b(1.241*s,1.15,-2.457,.115,.423,.73,P)
        for j in (-1,1):b(1.286*s,1.141,-2.457+.269*j,.049,.385,.084,H)
    # Faceted wheelhouse with brow, smoked layered glazing, side hatches and numbered panels.
    for j in range(6):
        w=2.277-j*.063
        b(0,.789+j*.132,-.207,w,.138,2.31-j*.084,sill if j<4 else grey)
    b(0,1.578,-.232,1.955,.32,1.826,keel)
    for s in (-1,1):
        for j in range(6):
            b(s*.446,1.633+j*.088,.725-j*.062,.813-j*.015,.1,.137,[SMOKE,BLUE,BLUE,ICE,ICE,BLUE][j])
            b(s*.907,1.636+j*.088,-.292-j*.025,.096,.096,1.757-j*.074,BLUE if j<4 else ICE)
            b(0,1.622+j*.089,.733-j*.062,.098,.094,.158,sill)
            b(.884*s,1.649+j*.089,.717-j*.062,.098,.121,.147,grey)
        for z in (-1.113,-.536):b(.938*s,1.815,z,.112,.654,.073,sill)
        b(1.063*s,1.221,-.237,.084,.493,1.614,P)
        b(1.12*s,1.045,-.215,.045,.086,1.356,L)
        stripe67(1.115*s,1.294,-.017,.055,'x',s)
        for j in range(5):b(s*1.123,1.144+.051*j,-.809,.052,.032,.251,CARBON)
        b(.957*s,1.851,-1.154,.085,.621,.123,grey)
        b(.774*s,1.827,-1.167,.281,.44,.116,BLUE)
        b(.664*s,1.365,.79,.227,.174,.176,HARD)
        b(.664*s,1.365,.883,.19,.128,.024,Y)
        b(.958*s,2.257,.376,.145,.097,.131,RED if s<0 else mint)
        # A small ring buoy with bright straps on both sides.
        for n in range(12):
            th=n*math.pi/6
            b(1.166*s,1.368+.188*math.sin(th),.493+.178*math.cos(th),.089,.105,.111,WHITE if n%3==0 else 'E67F3D')
    b(0,1.808,-1.172,1.026,.672,.091,sill)
    glassbox(0,1.884,-1.233,.778,.323,.057)
    b(0,2.176,-.365,2.164,.117,1.954,keel)
    b(0,2.253,-.368,1.943,.086,1.717,grey)
    b(0,2.318,-.436,1.552,.057,1.331,P)
    b(0,2.54,-.739,.277,.44,.288,keel)
    b(0,2.827,-.731,1.138,.163,.211,WHITE)
    b(0,2.933,-.725,.164,.061,.145,S)
    for s in (-1,1):
        b(.589*s,2.486,-.076,.303,.286,.272,sill)
        b(.589*s,2.511,.069,.191,.151,.029,ICE)
        beacon(.814*s,2.224,-1.009,s,.521)
    # Two animated deck stations. Side-by-side short and long shapes up front,
    # paired rising square cells aft. Separate centres keep the cabin visible.
    y=1.007;z=2.231
    pivot('crown',0,y,z);pivot('lattice',0,1.412,2.45)
    b(0,.852,z,1.213,.215,1.172,keel)
    b(0,.998,z,1.031,.178,1.067,sill,'crown')
    b(0,1.217,z,1.028,.328,.949,grey,'crown')
    b(0,1.516,z-.176,.904,.284,.583,sill,'crown')
    b(0,1.687,z-.199,.744,.101,.469,HARD,'crown')
    for s in (-1,1):
        b(.532*s,1.331,z,.148,.417,.79,P,'crown')
        b(.496*s,1.563,z-.16,.082,.084,.347,S,'crown')
    b(-.073,1.413,2.577,.377,.371,.434,CARBON,'lattice')
    for k in range(6):
        b(-.073,1.416,2.873+.184*k,.182,.182,.191,sill if k in (1,5) else CARBON,'lattice')
    b(-.073,1.413,3.986,.263,.273,.236,HARD,'lattice')
    b(-.073,1.413,4.11,.164,.169,.022,VOID,'lattice')
    b(.292,1.455,2.92,.097,.118,.842,CARBON,'lattice')
    b(.292,1.455,3.356,.123,.143,.089,STEEL,'lattice')
    b(.292,1.622,2.622,.216,.169,.267,keel,'lattice')
    b(.292,1.625,2.761,.156,.099,.038,ICE,'lattice')
    pivot('twins',0,1.375,-2.251)
    b(0,.875,-2.251,1.016,.291,.907,keel)
    b(0,1.161,-2.251,.546,.422,.627,sill)
    b(0,1.38,-2.251,1.087,.207,.434,P,'twins')
    for s in (-1,1):
        x=.243*s
        for j in range(7):
            b(x,1.206+.119*j,-2.518+.127*j,.337,.238,.282,sill if j%3 else CARBON,'twins')
        b(x,1.989,-1.71,.394,.144,.344,grey,'twins')
        b(x,2.067,-1.681,.262,.021,.237,VOID,'twins')
        b(.523*s,1.456,-2.221,.184,.276,.271,L,'twins')
        b(.608*s,1.467,-2.216,.031,.136,.149,S,'twins')
skiff()
