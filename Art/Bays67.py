"""Walkable interior bays, in Stamp67 coordinates. Units are game metres.
The measured surrounding roofs and envelopes stay in the original sector grid.
Each row describes a through route (+/- local u) inside an existing footprint.
"""
import math
import numpy as np

# name, centre x,z, rotation in XZ, length to the two outside thresholds,
# usable width, finished floor, furnishing family. Larger halls have cross aisles.
WAKE = [
 ('北湾艇库',-83.34,121.65,90,4.55,7.1,-.75,'dock'),
 ('北湾维修间',-47.3,167,0,16.6,9.6,2.5,'work'),
 ('北岸值勤室',-33.8,217.9,-45.2,10.6,4.35,1.25,'bunk'),
 ('北侧哨房',-64.1,235.7,90,6.7,3.45,1,'signal'),
 ('跑道西端联络室',-17.3,138.9,87.4,7.5,3.4,-.5,'signal'),
 ('跑道东端机料库',94.74,153.05,109,4.55,7.45,.25,'work'),
 ('营房西一',119.2,192.6,-30,10.35,8.7,-.5,'bunk'),
 ('营房西二',123.9,201,-30,10.35,8.7,-.5,'locker'),
 ('营房西三',128.6,209.3,-30,10.35,8.7,-.5,'signal'),
 ('营房北一',144.2,211.6,60,10.35,8.7,-.5,'bunk'),
 ('营房北二',152.6,207,60,10.35,8.7,-.5,'locker'),
 ('营房东一',152.8,172.8,-30,10.35,8.7,-.5,'bunk'),
 ('营房东二',157.5,181.1,-30,10.35,8.7,-.5,'signal'),
 ('营房东三',162.2,189.5,-30,10.35,8.7,-.5,'locker'),
 ('机场北机房',188.8,57.3,17.2,7.2,5.2,3.75,'signal'),
 ('南航材间',217.75,-176.4,0,8.5,10.8,5.5,'work'),
 ('南库西一',135.6,-216.9,65,14.35,9.55,0,'supply'),
 ('南库西二',149.5,-223.4,65,14.35,9.55,0,'locker'),
 ('南库东一',177.8,-223.6,110,14.35,9.55,0,'supply'),
 ('南库东二',192.3,-218.3,110,14.35,9.55,0,'work'),
 ('南库北一',154.6,-185.9,65.5,14.35,9.55,2,'supply'),
 ('南库北二',173.9,-186.3,110.7,14.35,9.55,2,'work'),
 ('南滩岗亭',90.7,-218.8,22.5,7.25,5,-.25,'signal'),
 ('油区机料库',33.2,-129,83.9,16.5,7.35,-2,'pump'),
 ('西南岗亭',-104.1,-115.8,67.5,7.1,5,1.5,'signal'),
 ('西仓一号库',-177.6,-92.4,-23.8,16.5,13.8,0,'supply'),
 ('西仓装卸厅',-139.65,-103.35,66.2,16.5,14.1,0,'work'),
 ('西港长仓',-150,-71.5,67.5,8.55,20,0,'dock'),
 ('西港艇库',-247.0,-18.6,46.9,8.4,10.8,-.5,'dock'),
 ('西港指挥所',-245.7,-47.9,49.6,7.8,3.65,-.75,'signal'),
]
STRIP = [
 ('西街商廊',-287,-69,44.7,32,12,2.75,'boutique'),
 ('西街侧厅',-239,-20,44.7,31,12,2.75,'lounge'),
 ('西街门廊',-177,-141,45,22,10,.25,'lounge'),
 ('西南酒店门厅',-135,-193,45,38,13,.25,'lobby'),
 ('西南酒店酒廊',-106,-218,45,37,12,.25,'bar'),
 ('北塔前厅',-138.5,156,-45,43,16,.25,'lobby'),
 ('克拉落客厅',-102.1,127.3,-45,32,17,5,'lounge'),
 ('克拉门廊',-87,111,-45,13.5,10,5,'boutique'),
 ('西塔首层',-68.2,-49.2,33.8,74,14,.25,'lobby'),
 ('东塔首层',23.4,-63.1,123.8,71,14,.25,'lounge'),
 ('中央餐厅',1.2,.5,33.8,25.8,14,1.5,'bar'),
 ('南塔酒廊',-6.7,-145,33.8,66,10,.25,'bar'),
 ('庭院南厅',12,-166,33.8,62,12,.25,'lobby'),
 ('庭院东廊',52,-147,33.8,19,12,.25,'boutique'),
 ('南侧商业中心',54.2,-204.9,45,36,12,.25,'boutique'),
 ('南侧服务间',74.6,-163.7,34,38,8,.25,'work'),
 ('西北餐厅',50.1,185.6,45,24,14,1.75,'bar'),
 ('东侧餐厅',81.2,137.5,-45,24,14,1.75,'lounge'),
 ('西艺廊',107.09,179.48,43,33,18,6.5,'gallery'),
 ('东艺廊',142.97,143.46,43,33,18,6.5,'gallery'),
 ('礼堂中厅',108.4,-19.92,10,84,19,.25,'lobby'),
 ('礼堂长廊',108.4,-19.92,100,56,12,.25,'gallery'),
 ('礼堂西翼',77.9,-13.2,100,35,10,.25,'gallery'),
 ('礼堂东翼',134.4,-4.6,100,28,11,.25,'gallery'),
 ('礼堂南配楼',161.25,-63.8,100,53,12,.25,'lounge'),
 ('都会西厅',212.5,-44.8,100.8,71,10,.25,'boutique'),
 ('都会入口',254,-16.3,10.8,66,14,1.5,'lobby'),
 ('都会东厅',297.5,-25.1,100.8,70,10,.25,'bar'),
 ('东南西铺',232.4,-100.6,113.8,51,11,.25,'boutique'),
 ('东南中铺',246,-136.1,100.8,23,8,.25,'bar'),
 ('东南商街',276.5,-138,10.8,37,8,.25,'boutique'),
 ('东南角廊',277.6,-166.7,23.6,29,10,.25,'lounge'),
 ('东南边厅',297,-211,21.6,20,12,.5,'lobby'),
 ('南门商业街',145.3,-227.8,40.3,36,11,.25,'boutique'),
]
# Ground-floor service shops along the stepped hotel frontages.
for i,(x,z,*angle) in enumerate([
 (-9.3,-109.7),(-37.2,-128.3),(-28.5,-48.6),(15.8,-114.7),(-50.3,-159.1,45),(-61.1,-92.1),
 (-111.1,-130.6,135),(-116.5,-125.2,135),(-92.8,-91.7),(-86.4,-87.4),(-79.3,-161.6,135),(-73.9,-167,135),(-33,-73.3)
]):
 STRIP.append((f'街铺{i+1}',x,z,(angle[0] if angle else 33.8)+90,8.6,6.8,.25,('boutique','bar','lounge')[i%3]))

class Bay:
 def __init__(self,g,record):
  self.record=record
  name,x,z,yaw,length,width,y,style=record
  self.style=style
  self.x,self.z,self.y=x,z,y
  angle=math.radians(yaw)
  self.c,self.s=math.cos(angle),math.sin(angle)
  self.a,self.b=length/2,width/2
  self.g=g
  self.city=style in ('bar','lobby','lounge','boutique','gallery')
  radius=math.ceil((self.a+self.b+6)*4)
  self.ix=max(0,round(4*x)+1280-radius)
  self.iz=max(0,round(4*z)+1024-radius)
  self.g0=g[self.ix:round(4*x)+1280+radius,:,self.iz:round(4*z)+1024+radius]
  X=(np.arange(self.g0.shape[0])[:,None]+self.ix+.5)*.25-320-x
  Z=(np.arange(self.g0.shape[2])[None,:]+self.iz+.5)*.25-256-z
  self.u=X*self.c+Z*self.s
  self.v=Z*self.c-X*self.s
  self.y0=round(4*y+32)
 def at(self,u,v):
  return self.x+u*self.c-v*self.s,self.z+u*self.s+v*self.c
 def slab(self,mask,lo,hi,color):
  g=self.g0.transpose(0,2,1)
  g[mask,max(0,self.y0+lo):self.y0+hi]=color
 def box(self,u,v,w,d,lo,hi,color):
  self.slab((abs(self.u-u)<=w/2)&(abs(self.v-v)<=d/2),lo,hi,color)
 def dress(self):
  # Material swatches follow the stock damage palette. 4 wood, 7 steel, 2 glass,
  # 12 emissive, 3 soft panels, 9 stone tile, 6 reinforced supports.
  a,b=self.a,self.b
  style=self.style
  trim,light,wood,dark=(0x7DB6,0xCFD8,0x4854,0x7334) if self.city else (0x7875,0xCBEF,0x4975,0x7344)
  w=min(b-.57,3.8)
  # Keep native partitions on both sides of the new aisle.
  core=(abs(self.u)<a-.7)&(abs(self.v)<w)
  self.slab(core,0,10,0)
  self.slab(core,-2,0,0x9CCA if self.city else 0x9788)
  for sign in [-1,1]:
   for t in np.arange(-a+2.1,a-1.15,5 if self.city else 4.3):
    if abs(t)<1.75 and b>=4.6:continue
    v=(w-.56)*sign
    if abs(v)<1.17:continue
    def box(du,dv,duw,dvw,lo,hi,col):
     self.box(t+du,v+sign*dv,duw,dvw,lo,hi,col)
    # Turn some long rows into short seating groups separated by indoor
    # planters, service trolleys and illuminated cabinets. No dressing on
    # the through route, at a side entrance or next to the opposing door.
    if self.city and a>7 and abs(t)<a-2.5:
     kind=(int(round((t+a-2.1)/5))+(2 if sign<0 else 0)+round(abs(self.x)/4))%5
     if kind==1:
      box(0,0,1.31,.96,0,1,0x7334)
      box(0,0,1.12,.83,1,3,0x9DCC)
      box(0,0,1.29,.93,3,4,trim)
      box(0,0,1.02,.74,4,5,0x4343)
      box(-.07,0,.25,.24,5,8,wood)
      for k,top in [(-1,8),(0,10),(1,7)]:
       box(k*.33,k*.12,.55,.58,top-2,top,0x3474 if k else 0x3565)
       box(k*.37,.18*k,.34,.45,top,top+1,0x3795)
      continue
     if kind==3 and style in ('bar','lobby','lounge'):
      box(0,0,1.98,.92,0,1,dark)
      for k in [-1,1]:
       box(k*.88,0,.25,.84,1,7,trim)
       box(k*.45,.27,.67,.22,1,7,wood)
      for y in (1,4,7):
       box(0,0,1.97,1,y,y+1,0x9DBA)
      for k in range(5):
       stack=2 if k%2 else 5
       box((k-2)*.32,-.16,.28,.43,stack,stack+1,0xCDA7 if k==1 else 0x2789 if k%2 else 0x7B65)
      continue
    if not self.city and a>4 and style in ('work','dock','supply') and t<0 and sign<0:
     # Hand truck, shelf rails, small cases and a wall tool board.
     box(0,.3,2.6,.23,0,8,0x7654)
     for x in [-1.1,0,1.1]:box(x,-.03,.21,.76,0,9,dark)
     for y in (0,3,6):
      box(0,-.05,2.5,.9,y,y+1,trim)
      for k in [-1,1]:
       box(k*.55,-.13,.77,.6,y+1,y+3,0xE765 if y>=3 else 0xE557)
       box(k*.55,-.44,.42,.22,y+1,y+2,0x9DBA if k>0 else 0x7B94)
     continue
    if style in ('signal','pump'):
     box(0,.06,1.92,.85,0,3,dark)
     box(0,0,2.12,1,3,4,trim)
     for dx in (-.5,.5):
      box(dx,.24,.88,.36,4,7,dark)
      box(dx,.02,.62,.25,5,7,0x2689 if style=='pump' else 0xC6BA)
      box(dx,-.32,.52,.25,4,5,0x7AAB)
     box(-.78,-.41,.25,.32,4,5,0xCE94)
    elif style in ('bunk','locker'):
     if sign<0 and style=='bunk':
      for h in (1,6):
       box(0,0,2.18,1.04,h,h+1,dark)
       box(0,0,1.98,.92,h+1,h+2,0x3565)
       box(.72,0,.44,.78,h+2,h+3,0x3CCB)
      for k in [-1,1]:box(k,.34,.26,.31,0,9,trim)
     else:
      for k in [-1,0,1]:
       box(k*.69,0,.65,.74,0,8,0xE566)
       box(k*.69,-.34,.48,.23,1,7,0xE687)
       box(k*.69,-.47,.25,.26,5,6,0x7CCA)
    elif style in ('work','supply','dock'):
     if style=='work' and sign>0:
      box(0,0,2.4,1,0,3,dark)
      box(0,0,2.5,1.12,3,4,wood)
      box(0,.4,2.25,.31,4,8,0xE456)
      for k in (-1,0,1):box(k*.52,.13,.27,.27,5,7,0x7CB7)
      box(-.76,-.21,.57,.41,4,5,0xEB54)
     else:
      box(0,0,2.32,1.04,0,1,wood)
      for k in [-1,1]:
       h=3 if k<0 else 5
       box(k*.52,0,.96,.91,1,h,0xE686 if style=='dock' else 0x4A85)
       box(k*.52,0,1.01,.96,h,h+1,0x4BA7)
       box(k*.52,-.47,.44,.25,2,3,0x3EDB)
    elif style in ('lobby','bar') and sign>0:
     box(0,0,3.2,.84,0,4,wood)
     box(0,-.41,3,.25,1,2,trim)
     box(0,-.11,3.42,1.11,4,5,0x9EDC)
     box(.87,.1,.79,.37,5,7,dark)
     box(.87,-.13,.54,.23,5,6,0x2789)
     box(-1,.11,.4,.38,5,6,trim)
     box(-1,.11,.67,.58,6,7,light)
    elif style in ('gallery','boutique'):
     box(0,0,1.68,1.08,0,1,dark)
     box(0,0,1.43,.85,1,4,0x9CCA)
     box(0,0,1.66,1,4,5,trim)
     if style=='gallery':
      box(-.22,0,.42,.5,5,8,0x7B74)
      box(.15,0,.45,.5,6,9,0x2987)
      box(.4,0,.39,.4,7,8,light)
     else:
      box(0,0,1.36,.68,5,7,0x278A)
      box(0,0,1.43,.79,7,8,dark)
    else:
     box(0,0,2.45,.95,0,1,wood)
     box(0,0,2.34,.96,1,2,0x3855 if sign>0 else 0x3356)
     box(0,.35,2.49,.3,2,4,0x3956 if sign>0 else 0x3466)
     for k in (-1,1):box(k*1.1,-.14,.3,.78,2,3,trim)
     if w>3:
      box(0,-1.29,1.29,.65,0,1,dark)
      box(0,-1.29,1.39,.75,1,2,0x9DB9)
  # Suspended lights only below a real measured ceiling.
  for t in np.arange(-a+2,a-1,4.5):
   p=(abs(self.u-t)<.78)&(abs(self.v)<.4)
   roof=np.flatnonzero(np.mean(self.g0.transpose(0,2,1)[p,self.y0+10:self.y0+27]>0,axis=0)>.48)
   if not len(roof):continue
   h=int(roof[0])+10
   self.box(t,0,1.97,.81,h-1,h,dark)
   self.box(t,0,1.46,.44,h-2,h-1,light)
 def aisle(self):
  a,b=self.a,self.b
  u,v=abs(self.u),abs(self.v)
  # Extra depth cuts through the backs of double-layer facades. A wider
  # apron outside the door also allows a controller to turn along the wall.
  extra=2.55 if self.city else 2.15
  centre=(u<=a+extra)&(v<(.98 if b<3.95 else 1.35))
  centre|=(u>a+.35)&(u<a+1.91)&(v<1.67)
  middle=(v<=b+1.86)&(u<1.09) if b>=4.6 else False
  self.slab(centre|middle,0,9,0)
  self.slab((centre&(u<a))|(middle&(v<b)),-2,0,0x9DCB if self.city else 0x9888)
  # Contrasting inlay does not add a physical lip.
  runner=(u<a-.32)&(v<(1.05 if b>3.95 else .73))
  if self.city:
   self.slab(runner,-1,0,0x9B85)
   self.slab(runner&(v<(.76 if b>3.95 else .52)),-1,0,0x9845)
  elif b>=3:
   self.slab((v>=.91)&(v<1.14)&(u<a-.48)&(self.u%2.5<1.55),-1,0,0x9CA5)
