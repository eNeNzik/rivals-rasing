"""Valdoria plant nursery.

Build the cut-out atlas and a variety of articulated branch meshes. No images
are imported. The silhouettes on the last LOD are rendered from the full trees.
Run with python Tools/nursery.py Assets/Resources
"""
from pathlib import Path
import math,random,struct,sys,zlib
from math import sin,cos,pi,sqrt
import numpy as np
from PIL import Image,ImageDraw
import numba
out=Path(sys.argv[1])
AT=512
rng=random.Random(3194082)
rn=rng.random
uniform=rng.uniform

def tint(base,m):
 return tuple(min(255,max(0,round(v*m))) for v in base)
def leaf(canvas,x,y,theta,size,fat,c,vein=True):
 a=sin(theta)*size;b=-cos(theta)*size
 u=-b*fat;v=a*fat
 bend=uniform(-.26,.26)
 tip=x+a+u*bend,y+b+v*bend
 root=x,y
 for j,m in [(-1,uniform(.77,.96)),(1,uniform(.94,1.19))]:
  canvas.polygon([root,(x+a*.26+u*j*.77,y+b*.26+v*j*.77),(x+a*.51+u*j,y+b*.51+v*j),(x+a*.78+u*(j*.62+bend*.54),y+b*.78+v*(j*.62+bend*.54)),tip],tint(c,m))
 if vein:
  canvas.line([root,tip],tint(c,1.24),max(1,int(size*.025)))
  if size>54:
   for j in [-1,1]:
    for i in (.21,.37,.55):
     canvas.line([(x+i*a,y+i*b),(x+a*(i+.135)+u*j*.65,y+b*(i+.135)+v*j*.65)],tint(c,1.05),1)
def branch(canvas,x,y,angle,length,scale,depth,tile,light):
 col=[(64,105,75),(75,109,77),(171,191,196),(88,120,75),(94,130,54),(84,119,54),(126,152,56),(99,137,47),(72,104,54),(121,134,88),(68,109,68),(145,129,48)][tile]
 spruce=tile in (0,1,2,10)
 pine=tile==3
 scaleLeaf=[28,26,30,43,40,39,33,37,27,33,20,39][tile]
 count=(13 if spruce else 9) if depth else (22 if spruce else 11)
 move=length/count
 if depth==0 and tile==6:angle+=uniform(-.51,.51)
 for i in range(count):
  taper=(1-i/count);tone=tint((87,62,39) if not spruce else (63,57,38),light)
  angle+=uniform(-.18,.185)*(1 if depth==0 else .62)
  tx=x+move*sin(angle);ty=y-move*cos(angle)
  canvas.line([(x,y),(tx,ty)],tone,max(1,round((.44+scale*taper)*1.8)))
  x,y=tx,ty
  if i==0:continue
  if depth>0:
   if depth==2 and i==1: continue
   for j in (1,-1):
    if not spruce and i%2==(j==1) and rn()<.64:continue
    ll=length*(.23+.69*taper**.65)*(.59 if depth==2 else .63)*uniform(.77,1.15)
    branch(canvas,x,y,angle+(1 if j==1 else -1)*uniform(.55,1.34),ll,scale*.48,depth-1,tile,light*uniform(.81,1.086))
  else:
   for j in [1,-1] if spruce or pine or rn()>.54 else [1 if i%2==0 else -1]:
    if spruce and rn()<.11:continue
    t=angle+uniform(.18,1.62 if not pine else .68)*j
    m=uniform(.8,1.23)*light*(.89+.19*(1-taper))
    size=scaleLeaf*uniform(.712,1.34)
    fat=uniform(.045,.094) if spruce or pine else uniform(.085,.145) if tile==9 else uniform(.185,.459)
    if tile==2 and rn()<.44:m*=uniform(.41,.58)
    leaf(canvas,x,y,t,size,fat,tint(col,m),not (spruce or pine))

def tuft(canvas,tile):
 # A bent sheaf of varied blade widths, mature panicles and meadow flowers.
 clump=tile==12
 height=uniform(377,421)
 for i in range(78 if clump else 104):
  x=uniform(66,448);y=AT-19+uniform(-6,5)
  h=height*(1-.31*abs(x-256)/235)*uniform(.35,1)
  s=uniform(-.227,.227)+(x-256)*.0011
  k=uniform(-.52,.38)
  w=uniform(2,6)
  color=tint((127,143,62) if tile!=12 else (90,117,49),uniform(.68,1.17))
  px=x;py=y
  for j in range(1,9):
   v=j/8;dx=x+h*(s*v+k*v*v*.56);dy=y-h*(v-abs(k)*.43*v**3)
   canvas.polygon([(px-w*(1.11-v),py),(px+w*(1.11-v),py),(dx+w*(1.01-v),dy),(dx-w*(1.01-v),dy)],tint(color,.49+v*.83))
   if clump and j>2:
    for b in [-1,1]:
     leaf(canvas,dx,dy,s+k*v+uniform(.33,1.25)*b,uniform(25,51),uniform(.11,.38),tint(color,uniform(.87,1.28)))
   px=dx;py=dy
  if h>height*.55 and i%5==1 and tile==14:
   for j in range(8):
    leaf(canvas,px+j*6*(s+k),py-5.2*j,s+k+(-1)**j*.65,21-1.2*j,.124,(208,179,103))
  if h>height*.64 and i%3==2 and tile in (13,15):
   for j in range(7):
    leaf(canvas,px,py,2*pi*j/7,uniform(8,23),.55,(222,55,17) if tile==13 else (242,231,192))
   canvas.ellipse((px-4,py-4,px+4,py+4),fill=(58,32,22) if tile==13 else (244,181,51))
def atlas():
 image=Image.new('RGBA',(AT*4,AT*4))
 for tile in range(16):
  sprite=Image.new('RGBA',(AT,AT))
  pen=ImageDraw.Draw(sprite)
  if tile<12:
   branch(pen,256,AT-9,0,328 if tile in (3,4,6,8) else 357,3.15,2,tile,1.08)
   if tile in (3,6,8,9):
    for j in [-1,1]:branch(pen,248,421,j*.66,229,2,1,tile,1.25)
  else:
   tuft(pen,tile)
  # Make a soft, mip-safe 12-pixel gutter.
  art=sprite.crop(sprite.getbbox())
  sprite=art.resize((AT-24,AT-24),Image.Resampling.LANCZOS)
  image.paste(sprite,(AT*(tile%4)+12,AT*(tile//4)+12))
 image.save(out/'Sprays.png')
 return np.asarray(image)
sprays=atlas()
if 'atlas' in sys.argv:sys.exit(0)
