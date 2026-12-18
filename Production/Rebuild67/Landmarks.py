"""Independent large landmarks, placed from the read-only Blender survey."""
from math import ceil,cos,radians,sin,sqrt
from Geometry import Blueprint,rgb

def landmarks(i,draw,h,claims):
    at=lambda x,z:float(h[544+round(z),544+round(x)])
    decks=[]
    B=draw.boxat
    def base(x,z,w,d,level,palette,cover=True):
        B(x,level-.375,z,w,.75,d,palette,6,'deck')
        decks.append(dict(x=x,z=z,width=w,depth=d,top=level))
        if cover:
            for sx,sz in [(-1,-1),(-1,1),(1,-1),(1,1)]:
                u=x+sx*(w*.5-min(1.2,w*.23));v=z+sz*(d*.5-min(1.2,d*.23))
                y=min(level-.85,at(u,v)-.20);gap=max(.9,level-y)
                B(u,y+gap*.5,v,.65,gap,.65,'627473',6,'piles')
    def boardwalk(x,z,w,d,top,col='756256'):
        base(x,z,w,d,top,col)
        axis=0 if w>d else 1
        for j in range(max(1,int(max(w,d)/2.1))):
            t=(j+.5)*2.1-max(w,d)*.5
            if axis==0:B(x+t,top-.11,z,.12,.25,d-.20,'AD9678',7,'deck plank')
            else:B(x,top-.11,z+t,w-.20,.25,.12,'AD9678',7,'deck plank')
        # Fixed deck, sacrificial handrails. Leave its connections unobstructed.
        for s in (-1,1):
            m=min(w,d)*.5-.16
            for j in range(1,max(2,int(max(w,d)/2.0))):
                t=j*2.-max(w,d)*.5+.10
                if axis==0:B(x+t,top+.48,z+s*m,.23,.96,.24,'475661',7,'bridge railing')
                else:B(x+s*m,top+.48,z+t,.24,.96,.23,'475661',7,'bridge railing')
            if axis==0:B(x,top+.81,z+s*m,w-2,.24,.24,'627582',7,'bridge railing')
            else:B(x+s*m,top+.81,z,.24,.24,d-2,'627582',7,'bridge railing')
    def merge(a,b,width,color='7E6B55'):
        # Wider runs overlap but never leave a vertical drop between cells.
        x,top,z=a;X,y,Z=b;gap=max(abs(X-x),abs(Z-z))
        n=max(1,ceil(gap/(width*.59)))
        for k in range(n+1):
            u=k/n
            xx=x+(X-x)*u;zz=z+(Z-z)*u
            yy=round((top+(y-top)*u)*4)*.25
            base(round(xx*4)*.25,round(zz*4)*.25,width,width,yy,color,k%2==0)
    def tank(cx,cz,by,r,height,colors):
        for k in range(-round(r),round(r)+1):
            wid=2*sqrt(max(.30,r*r-k*k))
            B(cx+k,by+height*.5,cz,1.01,height,wid,colors[k%len(colors)],5,'silo shell')
            B(cx+k,by+height+.19,cz,1.01,.38,wid+.42,'65766D',6,'silo roof')
        B(cx,by+height+.46,cz,3,.46,2.1,'B88E5B',7,'hatch')
    if not i:
        # Wet objectives get new support decks, rather than setting the sea flat.
        boardwalk(-229.75,-4.75,25,12,-1.75)
        merge((-239,-1.75,-4.75),(-252,round(at(-252,-28)*4)*.25,-28),4.5)
        merge((-221,-1.75,-7),(-211,round(at(-211,-31)*4)*.25,-31),4)
        boardwalk(127.5,136.5,22,12,-1.5)
        merge((123,-1.5,139),(111,round(at(111,154)*4)*.25,154),4.0)
        merge((137,-1.5,139),(148,round(at(148,153)*4)*.25,153),4.0)
        # Stepped hull, ripped cargo bays and separate bridge house. The source
        # silhouette and deck location were measured, its actual mesh isn't reused.
        for k in range(-7,8):
            x=20+k*3.25
            w=15 if abs(k)<4 else 12-max(0,abs(k)-4)*2.5
            base(x,6.5+k*.16,3.28,w,-1.75,'536F70')
            B(x,-3.40,6.5+k*.16,3.30,2.70,max(.75,w-1.1),'4D6267',6,'ship hull')
            if abs(k)>1:
                B(x,-1.17,6.5+k*.16+w*.50,3.25,1.16,.31,'647D7D',7,'deck rail')
        bridge=Blueprint('沉船驾驶台','terminal',5.5,6.5,90,7.5,9.5,2,rgb('697C76'),rgb('BD895C'),-1.75)
        draw.form(bridge)
        merge((40,-1.75,6.5),(51,round(at(51,7)*4)*.25,7),5.5)
        merge((20,-1.75,.5),(20,round(at(20,-12)*4)*.25,-12),5.0)
        for a,b,z in [(-19,58,156),(-178,-121,-50)]:
            L=round(at(a,z)*4)*.25;H=round(at(b,z)*4)*.25
            for q in range(5):boardwalk(a+(q+.5)*(b-a)/5,z,(b-a)/5+.20,6,round((L+(H-L)*q/4)*4)*.25)
        # Layered radar crown. The occupied ground remains open underneath it.
        x,z=-64,203;y=round(at(x,z)*4)*.25
        for sx,sz in [(-1,-1),(-1,1),(1,-1),(1,1)]:
            B(x+sx*4.8,y+3.8,z+sz*4.8,1.25,7.6,1.25,'738276',6,'radar footing')
        B(x,y+7.75,z,12,.68,12,'A8AB92',6,'radar deck')
        for k,rad in enumerate([5.3,6.7,7.2,6.7,6.1,5.3,4.1,2.6,1.25]):
            for j in range(-round(rad),round(rad)+1):
                wid=2*sqrt(max(.2,(rad+.3)**2-j*j))
                tone=['B1B8A5','CCD0B7','C2C9B5'][j%3]
                B(x+j,y+8.43+k*.88,z,1.0,.88,wid,tone,5,'radar dome')
        B(x,y+16.6,z,.25,2.3,.25,'B78B58',7,'radar fixture')
        # Wide hangar with a central aircraft aisle and an upper service
        # mezzanine along both walls. The land/flag positions stay registered.
        hx,hz=228,-46;hy=round(at(hx,hz)*4)*.25
        B(hx,hy-.375,hz,34,.75,34,'6E7C79',6,'hangar base')
        for side in (-1,1):
            x=hx+side*16.4
            B(x,hy+1.45,hz,.75,2.9,32.65,'839595',5,'hangar wall')
            B(x,hy+6.54,hz,.75,2.5,32.65,'5C767D',5,'hangar wall')
            B(x,hy+4.11,hz,.25,2.08,32.65,'83A9AD',2,'hangar ribbon window')
            for j in range(-3,4):
                B(x,hy+4.1,hz+j*4.8,.88,7.9,.4,'697D7D',6,'hangar pier')
                B(x+side*.02,hy+4.16,hz+j*4.8,.81,2.16,.25,'4E656E',7,'hangar mullion')
            for s in (-1,1):
                B(hx+side*13.7,hy+3.39,hz+s*16.35,6.5,6.78,.75,'739095',5,'hangar entrance wing')
                B(hx,hy+7.45,hz+s*16.35,34,1.25,.75,'586F75',6,'hangar lintel')
            B(hx+side*14.65,hy+3.12,hz,3.15,.26,29.5,'637A7C',6,'maintenance loft')
            B(hx+side*13.08,hy+3.67,hz,0.24,.91,20.5,'BB965C',7,'loft rail')
            loft=hy+3.25
            for j in range(13):
                B(hx+side*14.46,hy+.11+j*.25,hz-13.2+j*.435,1.76,.25,.48,'A7B0A5',6,'maintenance stair')
            for z in (hz-7,hz+7):
                B(hx+side*14.19,hy+.64,z,2.2,1.28,2.8,'778578',4,'repair bench')
                B(hx+side*14.19,hy+1.34,z,2.25,.27,2.85,'B09863',4,'worktop')
            for j in range(8):
                X=hx+side*(j*2.08+1)
                y=hy+9.03-j*.23
                B(X,y,hz,2.14,.46,34,'718891',6,'stepped roof seam')
                if j%2==0:B(X,y-.35,hz,1.4,.2,34,'57747C',6,'roof purlin')
        for s in (-1,1):
            for j in range(-6,7):
                B(hx+s*8.95,hy+.08,hz+j*2,.24,.16,1.1,'B59556',9,'taxi line')

        # Oil farm silhouette and industrial portals.
        for x,z,w,hg in [(8,-183,5,5.5),(22,-180,6.5,7.25),(33,-186,5.75,6.0),(36,-195,4.25,5.25)]:
            tank(x,z,round(at(x,z)*4)*.25,w,hg,['6F7B71','889487','6E796E','919780'])
        for x,z in [(134,145),(-221,-14)]:
            y=round(max(at(x,z),-1.75)*4)*.25
            for s in (-1,1):
                for d in (-1,1):B(x+4.5*s,y+4,z+2.9*d,.75,8,.75,'926A59',6,'gantry columns')
            for d in (-1,1):B(x,y+8,z+d*2.9,10.5,.87,1.0,'9A7160',6,'gantry beam')
            B(x,y+8,z,1.1,.75,7.3,'B98765',6,'gantry trolley')
    else:
        # Three source skywalk spans and two connecting towers. The 2B reserve
        # belongs only to the retained hall and never gets improvised geometry.
        for x,z,w,d,height in [(179,91,6.5,49,7.5),(0,57,7.25,28,7.5),(-224,-222,22,7.2,7.5)]:
            boardwalk(x,z,w,d,height,'9A8D80')
            for s in (-1,1):
                xx=x+(w*.4*s if w>d else 0);zz=z+(d*.4*s if d>w else 0)
                y=at(xx,zz)
                B(xx,(height+y)/2,zz,2.5,height-y,2.5,'A59586',6,'elevated street pier')
        for x,z,w,d,H in [(-71,-54,26,20,29),(25,-66,23,23,39),(146,151,20,25,32),(-40,111,19,21,27),(212,172,25,30,47),(-95,-223,29,26,65)]:
            if any(abs(p-x)<(w+b)*.5 and abs(q-z)<(d+e)*.5 for p,q,b,e in claims):continue
            draw.tower(x,z,round(at(x,z)*4)*.25,w,d,H,'77878F','CED0C0')
            claims.append((x,z,w,d))
        for x,z in [(-43,68),(-73,-126),(209,201),(254,246),(268,135)]:
            y=round(at(x,z)*4)*.25
            B(x,y-.2,z,9,.4,9,'766D60',6,'fountain foundation')
            for j in range(-4,5):
                u=2*sqrt(max(.15,4.45**2-j*j))
                B(x+j,y+.22,z,1,.44,u,'697F7B',6,'fountain masonry')
                B(x+j,y+.52,z,1,.16,max(.25,u-.85),'4A7E86',9,'fountain pool')
            B(x,y+1.15,z,.65,1.8,.65,'B19E87',6,'water sculpture')
            B(x,y+2.08,z,1.8,.28,1.8,'C9B395',6,'water sculpture')
    return decks
