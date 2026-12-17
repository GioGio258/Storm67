"""Geometry and surface sampler for the Blender placement cache. Coordinates stay in Blender metres."""
import sys,math,io,re,json,os,time
from pathlib import Path
from collections import Counter
import numpy as np
from numba import njit
from PIL import Image
root=Path(__file__).resolve().parents[1]
log=root/'Logs'
class Scene:
    def __init__(self,index):
        self.index=index
        src=log/f'input{index}'
        self.d=json.loads((src/'survey.json').read_text(encoding='utf-8'))
        self.blob=np.memmap(src/'survey.bin',mode='r',dtype='uint8')
        self.rows=self.d['objects']
        self.meshes={}
        self.elev=[97.4618,49.85][index]
        self.textures={}
    def pixels(self,k):
        if k not in self.textures:
            if k<0:return np.full((2,2,3),139,dtype='uint8')
            name,(off,_,length,magic)=self.d['images'][k]
            img=Image.open(io.BytesIO(self.blob[off:off+length]))
            self.textures[k]=np.asarray(img.convert("RGB"))
        return self.textures[k]
    def data(self,k):
        if k not in self.meshes:
            a=[]
            for off,dt,shape in self.d['meshes'][k]:
                a.append(np.ndarray(shape,dtype=dt,buffer=self.blob,offset=off))
            self.meshes[k]=a
        return self.meshes[k]
    def local_mesh(self,r):
        name,key,layer,bounds,m,slots=r
        p,t,uv,s=self.data(key)
        mat=np.array(m,np.float32)
        world=p@mat[:3,:3].T+mat[:3,3]
        return world,t,uv,s
    def in_region(self,x0,y0,x1,y1):
        for i,r in enumerate(self.rows):
            a,b,c,d,e,f=r[3]
            if a>x1 or b>y1 or d<x0 or e<y0:continue
            yield i,r
    def ground(self,x0,y0,width,height,res):
        z=np.full((height,width),-1000,np.float32)
        c=np.zeros((height,width,3),np.uint8)
        for i,r in self.in_region(x0,y0,x0+width*res,y0+height*res):
            if not r[2].startswith('地形'):continue
            p,t,uv,s=self.local_mesh(r)
            pix=self.pixels(self.d['materials'][r[5][0]][1])
            topfill(p,t,uv,pix,x0,y0,res,z,c,True,0)
        return z,c
@njit(cache=True)
def topfill(p,t,uv,pix,x0,y0,h,z,c,ground,code):
    for i in range(len(t)):
        ia,ib,ic=t[i]
        x=(p[ia,0]-x0)/h-.5;y=(p[ia,1]-y0)/h-.5
        a=(p[ib,0]-p[ia,0])/h;b=(p[ib,1]-p[ia,1])/h
        d=(p[ic,0]-p[ia,0])/h;e=(p[ic,1]-p[ia,1])/h
        det=a*e-b*d
        if abs(det)<.00001:continue
        xa=max(0,math.ceil(x+min(0.,a,d)));xb=min(z.shape[1],math.floor(x+max(0.,a,d))+1)
        ya=max(0,math.ceil(y+min(0.,b,e)));yb=min(z.shape[0],math.floor(y+max(0.,b,e))+1)
        for j in range(ya,yb):
            for k in range(xa,xb):
                s=((k-x)*e-(j-y)*d)/det;v=((j-y)*a-(k-x)*b)/det
                w=1-s-v
                if min(s,v,w)<-1e-5:continue
                level=p[ia,2]*w+p[ib,2]*s+p[ic,2]*v
                if level<z[j,k]:continue
                z[j,k]=level
                if ground:
                    u=uv[i,0,0]*w+uv[i,1,0]*s+uv[i,2,0]*v
                    q=uv[i,0,1]*w+uv[i,1,1]*s+uv[i,2,1]*v
                    c[j,k,:]=pix[min(pix.shape[0]-1,max(0,int((1-q)*pix.shape[0]))),min(pix.shape[1]-1,max(0,int(u*pix.shape[1]))),:]
                else:
                    c[j,k,0]=code
