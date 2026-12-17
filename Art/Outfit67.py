"""Original unit silhouettes for the prototype. Blocks describe visual skins,
arm poses and animated energy indicators. No real-world hardware is referenced."""
# b, pivot and model are provided by the Blender scene builder.
def outfit(role):
    model(['Drift','Pulse','Crag','Vista','Dash'][role])
    ink='151A1A';carbon='242A2A';black='101418';edge='444A48';steel='727773'
    color=['8E805C','626F64','967455','4C5444','555D5E'][role]
    shadow=['625843','46544D','644F3A','323C31','394248'][role]
    cap=['B29F74','96A194','B58B5A','767959','7A8587'][role]
    salt='CAC9AE';brass='AB8750';wax='DFD4AC'
    light=['8EEAF1','83E2AB','FFB650','F9A35C','8CCFE2'][role]
    length=[.584,.432,.486,.756,.224][role]
    girth=[.092,.086,.173,.084,.076][role]
    small=role==4
    h=-.012
    rear=[-.208,-.139,-.161,-.238,-.04][role]
    # Dark resilient collar, inset cast shells, upper seam and contrasting wear strips.
    front=.139 if not small else .12
    b(0,h,(front+rear)/2,girth,.092,front-rear,shadow)
    b(0,.026,(front+rear)/2,girth-.012,.028,front-rear+.013,color)
    b(0,-.055,(front+rear)/2,girth-.009,.021,front-rear-.017,ink)
    b(0,.042,(front+rear)/2,girth*.66,.011,front-rear-.015,carbon)
    if not small:
        for i in range(5):
            z=rear-.044*i-.017
            b(0,-.015-i*.008,z,.086+.002*i,.083+.013*i,.046,carbon if i<2 else shadow)
            b(0,.011,z,.071,.047,.046,color)
        b(0,-.052,rear-.235,.081,.19,.031,ink)
    # The five field effects have different envelopes and different silhouettes.
    if role==0:
        b(0,.004,.293,.077,.081,.339,carbon)
        b(0,.033,.301,.061,.025,.317,cap)
        for k in range(5):
            z=.166+.064*k
            b(0,-.018,z,.097,.074,.051,color)
            b(0,.023,z,.086,.017,.041,shadow)
            for s in [-1,1]:
                b(.049*s,-.013,z,.008,.024,.038,ink)
                b(.053*s,-.011,z,.005,.006,.02,steel)
        for i in range(6):
            b(0,-.001,.465+i*.021,.053+(i//4)*.009,.055+(i//4)*.011,.023,ink if i%2 else edge)
    elif role==1:
        b(0,.0,.259,.091,.09,.247,'364E49')
        b(0,-.038,.248,.118,.049,.204,carbon)
        for s in [-1,1]:
            for j in range(6):
                b(.05*s,.007,.155+.036*j,.021,.06-.005*j,.027,cap if j%2 else shadow)
            b(.049*s,.035,.329,.024,.016,.083,salt)
            b(.049*s,.036,.331,.026,.018,.02,'91352D')
        b(0,-.004,.378,.096,.073,.098,edge)
        b(0,.0,.429,.083,.061,.02,ink)
    elif role==2:
        # Broad octagonal silhouette for the terrain-displacement pulse.
        for j in range(9):
            y=(j-4)*.02
            d=math.sqrt(max(.08,1.-(y/.098)**2))
            b(0,y-.017,.268,.214*d,.021,.381,carbon if j%2 else edge)
            for k in range(4):
                b(0,y-.017,.142+.088*k,.224*d,.021,.062,color if k%2 else shadow)
            b(0,y-.017,.461,.226*d,.022,.042,ink)
        for s in [-1,1]:
            for k in range(5):
                b(.111*s,.002,.138+.061*k,.015,.069,.027,carbon)
            b(.124*s,.004,.261,.012,.02,.287,brass)
        b(0,.066,.288,.053,.017,.295,ink)
    elif role==3:
        b(0,.002,.323,.064,.071,.41,carbon)
        b(0,-.003,.282,.088,.083,.326,shadow)
        for j in range(10):
            b(0,.029,.153+j*.031,.076,.027,.02,color)
        for s in [-1,1]:
            b(s*.047,-.008,.268,.01,.042,.28,color)
            for j in range(8):b(s*.053,-.006,.17+j*.03,.004,.014,.017,ink)
        b(0,.001,.637,.043,.046,.263,edge)
        for j in range(5):b(0,.001,.53+.051*j,.061,.062,.025,ink)
        b(0,0,.751,.079,.077,.092,carbon)
    else:
        b(0,.012,.156,.073,.057,.147,edge)
        b(0,-.027,.158,.061,.063,.133,shadow)
        b(0,.009,.228,.076,.069,.016,carbon)
        for s in [-1,1]:
            for i in range(5):b(.039*s,.012,.121+.019*i,.008,.04,.008,ink)
        b(0,.044,.204,.023,.02,.024,ink)
        b(0,.049,.187,.014,.009,.009,light)
    for s in [-1,1]:
        x=s*(girth*.5+.002)
        b(x,-.006,.031,.009,.052,.143,color)
        b(x*1.03,-.008,.021,.011,.036,.078,carbon)
        b(x*1.08,-.013,.018,.008,.006,.051,steel)
        b(x*1.08,-.007,.035,.007,.016,.007,brass)
        if not small:
            b(x,-.017,-.094,.013,.047,.101,shadow)
            b(x*1.05,-.005,-.098,.013,.011,.098,cap)
            for j in range(5):
                b(x*1.1,-.027,-.121+.014*j,.007,.016,.007,ink)
            for z in [-.127,-.046,.101,.132]:
                b(x*1.095,.015,z,.008,.012,.012,ink)
                b(x*1.126,.015,z,.008,.006,.006,steel)
        b(x*1.13,.01,.081,.007,.025,.038,ink)
        for j in range(5):
            b(x*1.18,.016-(j%2)*.007,.067+.007*j,.004,.014,.002,wax)
    # Faint court markings and a small charge bar with a moving glow.
    for j in range(12 if not small else 6):
        b(0,.048,.045+j*.018,.046,.01,.01,edge)
    b(0,.046,-.036,.058,.013,.13,ink)
    if not small:
        for j in range(3):b(.018*(j-1),.053,-.102,.011,.004,.019,light if j==0 else edge)
    # The monitor is hollow. The aim point is always the player's screen centre.
    if role==3:
        for j in range(13):
            y=(j-6)*.009
            w=math.sqrt(max(.07,1-(y/.059)**2))
            b(0,.112+y,.026,w*.127,.01,.264,ink)
            b(0,.112+y,-.096,w*.136,.01,.039,carbon)
            b(0,.112+y,-.116,w*.102,.01,.008,'20353B')
            b(0,.112+y,.158,w*.152,.01,.052,edge)
        for j in range(6):
            z=-.04+j*.019
            b(0,.16,z,.081,.033,.008,steel if j==2 else edge)
        b(.063,.112,0,.043,.058,.061,carbon)
        b(0,.111,-.121,.063,.047,.003,'254853')
        b(-.017,.132,-.124,.022,.011,.003,'B2B988')
    else:
        width=.047 if not small else .035
        mid=.106 if not small else .083
        rise=.044 if not small else .03
        lengthZ=.059 if role==0 else .024 if small else .076 if role==2 else .045
        b(0,.054,0,width*2.35,.028,.093,carbon)
        b(0,.063,-.004,width*1.83,.011,.087,edge)
        for s in [-1,1]:
            b(width*s,mid,0,.012,2*rise,lengthZ,ink)
            b((width+.006)*s,mid,.005,.008,rise*1.65,lengthZ,edge)
            b((width-.004)*s,mid+rise,0,.018,.012,lengthZ,carbon)
            b(width*s,mid-.023,-lengthZ*.55,.008,.018,.011,steel)
            b(width*s,mid-.023,-lengthZ*.64,.005,.005,.006,ink)
            b((width+.006)*s,mid+.015,0,.007,.006,lengthZ*.62,cap if role!=1 else salt)
            b(width*s,mid-.006,-lengthZ*.51,.012,.009,.005,shadow)
        b(0,mid+rise+.005,0,width*1.81,.012,lengthZ,ink)
        b(0,mid+rise+.011,0,width*1.62,.005,lengthZ-.002,edge)
        b(0,.069,-.051,.023,.012,.011,ink)
        b(0,.069,-.059,.008,.004,.005,light)
        if role==1:
            # Compact stepped, open-sided mint display for the rescue role.
            for s in [-1,1]:
                b(s*.058,.105,0,.015,.099,.063,'809284')
                b(s*.049,.15,0,.021,.027,.063,'809284')
                b(s*.061,.107,-.034,.009,.041,.009,'E6DDC4')
                b(s*.061,.107,-.04,.009,.016,.005,'AD4335')
            b(0,.156,0,.072,.013,.063,'96A194')
            b(0,.156,-.023,.014,.013,.004,'A3312A')
        elif role==2:
            for s in [-1,1]:
                b(.062*s,.122,.01,.021,.064,.089,color)
                b(.059*s,.151,.01,.029,.015,.101,cap)
                b(.052*s,.147,-.046,.014,.017,.007,'473E30')
            b(.077,.092,.01,.029,.049,.044,shadow)
            for j in range(4):b(.093,.074+.012*j,.01,.006,.005,.024,brass)
    # Power block, status inset and animated illuminated strip. These joints are inert in third person.
    z0=.084 if not small else .065
    if role==1:
        for i in range(3):
            b(-.054,.003,.258+i*.052,.017,.063,.043,'DAC9A8')
            b(-.065,.016,.258+i*.052,.009,.015,.027,'49704E')
        b(.041,.02,-.122,.017,.086,.052,'7C9287')
    pivot('power',0,-.077,z0)
    for j in range(5):
        b(0,-.077-j*.021,z0+(0 if small else j*.004),.063 if not small else .042,.023,.093 if not small else .057,carbon if j%2 else edge,'power')
    b(0,-.183,z0+.012,.071,.018,.112,shadow,'power')
    b(0,-.168,z0+.012,.069,.007,.108,cap,'power')
    pivot('glint',0,.026,-.058)
    b(0,.036,-.064,.034,.014,.06,light,'glint')
    for s in [-1,1]:
        b(s*(girth*.5+.009),-.021,.082,.011,.005,.029,light,'glint')
    pivot('spark',0,0,length)
    b(0,0,length,.034,.035,.012,light,'spark')

def sleeve(lo):
    model('LeadHand' if lo else 'HoldHand')
    # Knitted fingers, rolled ballistic cloth and a nylon strap. Hand centred on palm.
    side=-1 if lo else 1
    leather='362F26';dark='202625';fabric='54543F';pad='857A5F'
    b(0,0,0,.088,.089,.115,dark)
    b(.034*side,-.004,.001,.039,.079,.112,leather)
    for j in range(4):
        z=-.045+j*.029
        b(.045*side,.018,z,.039,.062,.025,pad if j%3==0 else fabric)
        b(.027*side,.048,z,.043,.032,.024,leather)
        b(.003*side,.056,z,.028,.023,.025,dark)
        b(.051*side,.024,z,.023,.021,.02,'A19373')
    b(-.03*side,.028,.02,.034,.047,.065,'403B2C')
    b(-.028*side,.049,.065,.037,.039,.045,dark)
    for j in range(14):
        t=j/13
        x=side*(.015+.21*t);y=-.022-.18*t
        z=-.05-t*(.43 if lo else .25)
        b(x,y,z,.112+t*.074,.102+t*.079,.065,('3A4238','505844','5B614C','495340')[j%4] if j>3 else dark)
        if j==3:
            b(x,y,z,.145,.135,.034,'171F20')
            b(x-.004,y+.061,z,.082,.031,.066,'302E2A')
            b(x-.004,y+.079,z,.064,.011,.059,'142728')
            b(x-.018,y+.086,z,.026,.003,.006,'9EC5B1')
        if j in [5,6,9,10]:b(x+.052*side,y+.04,z,.064,.074,.051,'6D7054')
    b(.083*side,-.061,-.12,.032,.061,.073,'302C24')
outfit(2)
sleeve(True);sleeve(False)
