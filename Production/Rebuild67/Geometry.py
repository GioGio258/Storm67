"""Original block forms for the two new maps; independent from their reference meshes."""
from __future__ import annotations
import math
from dataclasses import dataclass

def rgb(t):
    return int(t.lstrip('#'),16) if isinstance(t,str) else t
def shade(t,k):
    v=rgb(t); return sum(min(255,round((v>>q&255)*k))<<q for q in [16,8,0])
@dataclass(frozen=True)
class Block:
    x0:float; x1:float; y0:float; y1:float; z0:float; z1:float
    tint:int
    material:int
    tag:str
@dataclass(frozen=True)
class Blueprint:
    name:str; use:str; x:float; z:float; yaw:int; width:float; depth:float
    levels:int; color:int; accent:int; ground:float
class Draw:
    def __init__(self):
        self.box=[];self.doors=[];self.rooms=[]
    def boxat(self,x,y,z,w,h,d,t,m,tag):
        if min(w,h,d)<=0:return
        self.box.append(Block(x-w/2,x+w/2,y-h/2,y+h/2,z-d/2,z+d/2,rgb(t),m,tag))
    def form(self,plan):
        w,d,ground=plan.width,plan.depth,plan.ground
        def xyz(x,y,z):
            if plan.yaw%360==90:return plan.x+z,ground+y,plan.z-x
            if plan.yaw%360==180:return plan.x-x,ground+y,plan.z-z
            if plan.yaw%360==270:return plan.x-z,ground+y,plan.z+x
            return plan.x+x,ground+y,plan.z+z
        def B(x,y,z,w,h,d,t,m=6,tag='frame'):
            k=xyz(x,y,z); dims=(d,h,w) if plan.yaw%180 else (w,h,d)
            self.boxat(*k,*dims,t,m,tag)
        P=plan.color;A=plan.accent;D=shade(P,.64);L=shade(P,1.15)
        ishangar=plan.use in ('hangar','dock','cargo')
        openplaza=plan.use=='arcade'
        W=w/2;Q=d/2;rise=3.25; floors=plan.levels
        H=3.25*floors
        if ishangar and floors>1: H+=1.5
        B(0,-.375,0,w+.5,.75,d+.5,D,6,'foundation')
        B(0,.125,0,w,.25,d,'78827C' if ishangar else 'AEA486',6,'ground floor')
        for wdir in (-1,1):
            for off in (-.5,.5):
                B(wdir*(W-.375),H*.5,off*(d-1),.75,H,.75,A,6)
        for y in range(floors):
            F=y*rise
            for s in (-1,1):
                B(s*(W-.25),F+3.0,0,.5,.5,d,L,6)
                B(0,F+3.0,s*(Q-.25),w,.5,.5,L,6)
                # side windows: sill and transom are independent from panels
                B(s*(W-.25),F+.625,0,.5,1.25,d-.75,P,5,'facade')
                B(s*(W-.25),F+2.625,0,.5,.25,d-.75,P,5,'facade')
                for k in range(1,math.ceil((d-1)/2.25)):
                    t=(d-1)*(k/math.ceil((d-1)/2.25)-.5)
                    B(s*(W-.25),F+1.875,t,.625,1.25,.25,A,7,'mullion')
                if not ishangar:
                    B(s*(W-.25),F+1.875,0,.25,1.25,d-1,'72989C',2,'window')
                if y==0:
                    door=4 if ishangar else 2
                    if openplaza:door=3
                    X=(w-door)/2
                    for side in (-1,1):B(side*(door/2+X/2),F+1.375,s*(Q-.25),X,2.75,.5,P,5,'facade')
                    B(0,F+2.625,s*(Q-.25),door,.25,.5,A,6,'lintel')
                    B(0,.06,s*(Q+.52),door+.7,.12,1.1,L,6,'threshold')
                    if not ishangar and not openplaza:
                        x,y,z=xyz(0,.25,s*(Q-.25))
                        self.doors.append(dict(x=x,y=y,z=z,yaw=plan.yaw if s>0 else (plan.yaw+180)%360,width=1.88,height=2.25,side=s,tint=A))
                else:
                    B(0,F+.625,s*(Q-.25),w-.8,1.25,.5,P,5,'facade')
                    for k in (-1,0,1):
                        B(k*w/3,F+1.875,s*(Q-.25),.25,1.25,.55,A,7,'mullion')
                    B(0,F+1.875,s*(Q-.25),w-.65,1.25,.25,'72989C',2,'window')
            if y>0:
                # Intentionally clear a whole stair bay, including headroom.
                deckW=w-2.75
                B(-1.25,F-.125,0,deckW,.25,d-.75,L,6,'deck')
                B(W-1.375,F-.125,Q-1.3,2.25,.25,2.1,L,6,'stair landing')
                if ishangar:
                    B(-W+1.6,F+.57,0,.25,1.14,d*.55,A,7,'loft rail')
                for k in (-1,0,1):
                    B(-W+1.15,F+.7,k*2.55,1.75,1.35,.78,D,4,'tall lockers')
            if y==0 or y<floors-1:
                if floors>1 and y<floors-1:
                    step=.25; count=13; run=min(d-3.0,5.85); x=W-1.5
                    for j in range(count):
                        z=Q-2.42-(count-1-j)*(run/count)
                        B(x,F+.25+j*step,z,1.75,.25,run/count+.04,L,6,'tread')
                        if j%3==0:B(x-.88,F+.70+j*step,z,.25,1.11,.25,A,6,'stair post')
                if y==0:
                    for sign in (-1,1):
                        z=sign*(Q-2.1)
                        if plan.use in ('hotel','arcade','market'):
                            B(-W+1.28,.69,z,1.86,1.02,2.55,'5E3F55',4,'banquette')
                            B(-W+2.08,1.20,z,.45,.88,2.54,'986A84',4,'seat back')
                            B(-W+2.96,.92,z,1.48,.23,1.45,A,4,'table')
                        elif ishangar:
                            B(-W+1.40,.76,z,2.05,1.0,2.60,'67776B',4,'tool cabinet')
                            B(-W+1.40,1.32,z,2.09,.25,2.63,A,4,'work counter')
                            for k in range(-1,2):B(-W+1.30,1.55,z+k*.56,.35,.25,.40,'AE8051',4,'toolbox')
                        else:
                            B(-W+1.12,.695,z,1.22,.9,2.33,D,4,'table')
                            B(-W+1.12,1.18,z,1.34,.25,2.55,A,4,'bench')
                            B(-W+.66,1.67,z,.30,.75,1.49,'475B68',7,'equipment')
        # An open central route survives while each ground-floor use gets its
        # own recognisable furniture clusters, not a row of identical crates.
        for sign in (-1,1):
            z=sign*(d*.245)
            B(-w*.20,2.68,z,1.90,.19,.38,'E1DFB3',15,'ceiling light')
            if plan.use in ('hotel','market','arcade'):
                x=-w*.235
                B(x,.535,z,2.02,.63,1.22,'765365',4,'lounge seat')
                B(x-.84,.92,z,.34,1.18,1.26,'936578',4,'settee back')
                B(x+1.72,.56,z,.88,.59,1.09,'AD9570',4,'coffee table')
                for s in (-1,1):
                    B(x+1.71,.36,z+s*.38,.15,.72,.17,'654F46',4,'coffee table leg')
                B(-W+.86,.44,z-1.01,1.08,.89,1.0,'807354',5,'ornamental pot')
                B(-W+.86,1.05,z-1.01,.29,.68,.29,'6F7651',4,'ornamental stem')
                B(-W+.86,1.36,z-1.01,.78,.40,.78,'778761',1,'ornamental leaf')
            elif plan.use in ('barracks','terminal'):
                x=-w*.245
                B(x,.41,z,2.37,.40,1.14,'546A61',4,'bunk frame')
                B(x,.71,z,2.40,.36,1.18,'8F9580',3,'folded bedding')
                B(x-.78,.98,z,.75,.22,1.04,'BDAD86',3,'folded pillow')
                B(x+.78,.52,z+1.17,1.09,1.04,.87,'74887C',7,'locker')
            else:
                x=-w*.235
                B(x,.58,z,1.62,1.15,1.03,'7C7E65',4,'equipment bench')
                B(x,1.19,z,1.67,.23,1.07,'B09163',4,'wood worktop')
                B(x+.39,1.43,z,.47,.44,.58,'586A70',7,'workshop tools')
        B(0,H+.125,0,w+.65,.25,d+.65,D,6,'roof')
        for s in (-1,1):
            B(0,H+.42,s*(Q+.25),w+.88,.34,.5,A,6,'roof edge')
            if plan.use=='hotel':
                B(s*(W+1),H*.54,0,.70,H*.87,d*.51,A,6,'vertical arcade sign')
                for j in range(floors+2):
                    B(s*(W+1.2),.9+j*(H-.8)/(floors+2),0,.25,.20,.65,'77D6C7',7,'neon batten')
        if ishangar:
            for j in range(-2,3):B(j*w/5,H+.41,0,.38,.40,d+.6,A,6,'standing roof seam')
        self.rooms.append(plan)
    def tower(self,x,z,y,w,d,h,p,a):
        B=lambda x1,y1,z1,w1,h1,d1,c,m=6,t='skyline':self.boxat(x+x1,y+y1,z+z1,w1,h1,d1,c,m,t)
        B(0,-.625,0,w+.5,1.25,d+.5,p)
        B(0,h*.5,0,w-.75,h,d-.75,shade(p,.66))
        for q in (-1,1):
            B(q*w*.45,h*.51,0,.9,h*.99,d,a)
            B(0,h*.51,q*d*.45,w,h*.99,.9,a)
        for f in range(int(h/3.75)):
            top=f*3.75
            for j in (-1,1):
                B(0,top+2.1,j*d*.499,w-.85,.5,.25,p,5,'terrace band')
                B(0,top+1.2,j*d*.499,w-.85,.25,.25,'377075',2,'ocean glass')
                B(j*w*.499,top+2.1,0,.25,.5,d-.85,p,5,'terrace band')
        B(0,h-.14,0,w+.65,.70,d+.65,a)
        B(0,h+1.25,0,w*.68,2.55,d*.63,p)
    def prop(self,x,z,y,kind,size,index):
        B=lambda x1,y1,z1,w,h,d,c,m=4,tag='street prop':self.boxat(x+x1,y+y1,z+z1,w,h,d,c,m,tag)
        if kind=='bollard':
            B(0,.45,0,.35,.9,.35,'736B5F',7)
            B(0,.82,0,.38,.25,.38,'AC8B51',7)
        elif kind=='planter':
            B(0,.32,0,2.35,.64,1.14,'9D8D72',5)
            for j in range(-2,3):B(j*.41,.78,0,.43,.52,.63,'586C50',1)
        elif kind=='bench':
            for j in (-1,1):B(.67*j,.32,0,.23,.66,.60,'455158',7)
            B(0,.55,0,1.8,.15,.68,'9B6B44',4)
            B(0,.84,.28,1.8,.43,.14,'A37B4D',4)
        elif kind=='light':
            B(0,.24,0,.58,.48,.58,'4C5B61',7)
            B(0,2.2,0,.25,4.4,.25,'586568',7)
            B(0,4.25,.45,.32,.25,1.17,'657480',7)
            B(0,4.11,.89,.34,.19,.36,'ECE1AC',7)
        else:
            tint=['847260','4D7F70','8C675D','52677C'][index%4]
            B(0,.395,0,size,.79,size*.7,tint,4,'low obstacle')
            B(0,.77,0,size+.04,.14,size*.70,shade(tint,1.18),4,'low obstacle')
            for j in (-1,1):B(j*size*.40,.34,0,.08,.69,size*.74,shade(tint,.62),7,'crate band')
