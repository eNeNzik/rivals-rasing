"""Author the two depth layers of the town shop windows from geometric primitives.
Usage: python Tools/interiors.py Assets/Resources/Interiors.png
"""
from PIL import Image, ImageDraw
from random import Random
from math import sin, cos
import numpy as np
import sys

image = Image.new('RGBA',(2048,2048))
cols = 'b05034 ab682e ebcc7a 88816b ecd9b7 788065 4a7b85 9ca995 4d403d 457a96 773f48 355662 386050 b97148 8d9195 343639'.split()
for index in range(16):
    rnd=Random(482+index*123)
    colour=lambda:'#'+rnd.choice(cols)
    pick=rnd.randint
    wall=Image.new('RGBA',(512,256),colour())
    d=ImageDraw.Draw(wall)
    box=lambda x,y,w,h,c:d.rectangle((x,y,x+w,y+h),fill=c)
    ellipse=lambda x,y,w,h,c:d.ellipse((x-w,y-h,x+w,y+h),fill=c)
    shape=lambda pts,c:d.polygon(pts,fill=c)
    stroke=lambda *args,width=2:d.line(args[:-1],fill=args[-1],width=width)
    def framed(x,y,w,h):
        box(x-5,y-5,w+12,h+13,'#372e26')
        box(x-2,y-2,w+4,h+4,'#c0945b')
        box(x,y,w,h,'#f3e9d1')
        for j in range(7):
            r=pick(7,min(w//4,h//4))
            ellipse(x+pick(r+2,w-r-1),y+pick(r+2,h-r-1),r,r,colour())
    def flower(x,y,scale=1):
        top=y-42*scale
        for a in range(21):
            h=pick(19,95)*scale
            r=pick(-42,42)*scale
            leaf=rnd.choice(['#546b35','#1f4030','#35432a','#476b38','#829246'])
            stroke(x,top+3,x+.84*r,top-h*.73,leaf)
            w=pick(4,11)*scale
            shape([(x+r*.38,top-h*.53),(x+r*.88-w,top-h*.81),(x+r,top-h),(x+r*.88+w,top-h*.81)],leaf)
        shape([(x-19*scale,top),(x+19*scale,top),(x+13*scale,y),(x-13*scale,y)],'#b5623e')
        box(x-20*scale,top,40*scale,6*scale,'#cf9465')
    def rack(x,y,w,h,tiers):
        box(x-3,y-3,w+6,h+8,'#302322')
        box(x,y,w,h,'#504640')
        for r in range(tiers):
            z=y+h*(r+1)//tiers
            a=x+4
            while a<x+w-8:
                b=min(pick(5,19),x+w-a-2)
                k=pick(h//tiers//3,h//tiers-7)
                shade=colour()
                box(a,z-k,b,k,shade)
                if rnd.random()<.5:
                    box(a+1,z-k-3,b-3,4,shade)
                    box(a+1,z-k//2,b-2,6,'#e4d9bd')
                else:
                    box(a+1,z-k+3,b-2,1,'#fae9b8')
                box(a,z-k+3,1,k-4,'#ffffff')
                a+=b+pick(1,6)
            box(x,z-3,w,5,'#26252b')
            box(x,z-2,w,1,'#bba586')
            box(x+6,z-2,15,3,'#fbeaba')
    def stool(x,y,height):
        for side in (-1,1):stroke(x+side*15,y,x+side*10,y-height,'#342b25',width=4)
        box(x-17,y-height,34,5,'#7f492b')
    def sofa(x,y):
        for dx in (-58,58):box(x+dx,y-25,6,25,'#201c1b')
        box(x-64,y-70,128,48,colour())
        box(x-64,y-39,128,18,'#88432d')
        for dx in (-60,54):box(x+dx,y-52,8,39,'#693b2c')
        for dx in (-33,0,33):box(x+dx-12,y-56,24,19,colour())
    # Recesses, brass reveals, cabinet lighting, hangers, produce.
    box(0,0,512,22,'#dacbaf')
    box(0,211,512,45,'#5f4735')
    box(0,207,512,4,'#b18661')
    for x in range(0,512,64):
        box(x,24,2,184,'#624731')
    kind=index//4
    if kind==0:
        for j in range(3):rack(8+j*170,pick(28,46),153,172,4+index%2)
    elif kind==1:
        rack(14,46,140,158,4)
        rack(358,46,140,158,4)
        framed(180,44,147,86)
        box(204,162,73,30,'#c5c0bb')
        box(197,152,92,11,'#343635')
        box(155,188,206,39,'#6f5742')
    elif kind==2:
        framed(137,54,102,103)
        framed(268,54,102,103)
        flower(60,231,1.35)
        flower(437,231,1.26)
        sofa(253,233)
    else:
        for x in (8,268):
            box(x,50,238,145,'#633f30')
            box(x+7,55,225,134,'#ddbd97')
            box(x,72,239,3,'#504f49')
            for j in range(5):
                a=x+j*41+36
                stroke(a,73,a,81,'#e7e0da')
                shape([(a-19,88),(a-8,81),(a,87),(a+8,81),(a+19,88),(a+27,111),(a+15,113),(a+15,155),(a-15,155),(a-15,115),(a-24,111)],colour())
                stroke(a-11,91,a-11,151,'#604d47',width=1)
            box(x,180,238,8,'#644b40')
    # Lighting baked per room. Commodity labels, pendants and plants are
    # not sampled from any photographs, logos or third party artwork.
    y,x=np.mgrid[0:256,0:512]
    light=.49+.22*np.sin(y*.012)
    for a in range(51,512,102):
        box(a-28,10,56,5,'#fff5d9')
        light+=1.06*np.exp(-((x-a)/(18+y*.65))**2-(y/97)**2)
    light+=rnd.uniform(0,.17)
    pixels=np.array(wall).astype(float)
    pixels[:,:,:3]*=light[:,:,None]*np.array([[1,.96,.89]])
    pixels[:,:,:3]+=np.random.default_rng(index).normal(0,2,(256,512,1))
    dest=(index%4*512,index//4*256)
    image.paste(Image.fromarray(np.clip(pixels,0,255).astype('uint8')),dest)
    near=Image.new('RGBA',wall.size)
    d=ImageDraw.Draw(near)
    for a in range(64,512,128):
        t=pick(16,58)
        stroke(a,0,a,t,'#342a22')
        ellipse(a,t+8,13,9,'#fff1c8')
        shape([(a-20,t+9),(a-7,t-8),(a+7,t-8),(a+20,t+9)],'#4f4437')
        box(a-15,t+8,30,4,'#ffefd2')
    if kind==0:
        rack(56,138,264,112,3)
        flower(418,250,1.14)
    elif kind==1:
        for a in (119,387):
            for s in (-1,1):stool(a+s*59,254,51)
            box(a-6,190,12,65,'#504238')
            box(a-65,181,130,10,'#ab7343')
            flower(a,181,.27)
            box(a-35,169,14,11,'#fff5ed')
    elif kind==2:
        flower(112,255,1.44)
        if index%2:sofa(311,253)
        else:
            box(203,162,258,93,'#654230')
            box(191,155,284,9,'#e1d9b7')
            box(266,130,53,24,'#272923')
            flower(397,156,.36)
    else:
        for a in (130,360):
            box(a-47,225,94,30,'#c9c0ae')
            ellipse(a,77,12,18,'#e6dbc0')
            box(a-6,91,12,30,'#dfcba1')
            for s in (-1,1):stroke(a+8*s,152,a+13*s,224,'#302f34',width=11)
            shape([(a-20,100),(a-10,97),(a,111),(a+12,97),(a+21,100),(a+30,150),(a+16,153),(a+15,172),(a-15,172),(a-15,151),(a-29,151)],colour())
    image.paste(near,(dest[0],dest[1]+1024))
image.save(sys.argv[1],compress_level=7)
