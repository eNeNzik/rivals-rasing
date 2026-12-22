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
 scaleLeaf=[23,20,24,39,28,32,23,29,25,25,15,31][tile]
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
   if depth==1 and rn()<.21:continue
   for j in (1,-1):
    if not spruce and i%2==(j==1) and rn()<.64:continue
    ll=length*(.23+.69*taper**.65)*(.59 if depth==2 else .63)*uniform(.77,1.15)
    branch(canvas,x,y,angle+(1 if j==1 else -1)*uniform(.55,1.34),ll,scale*.48,depth-1,tile,light*uniform(.81,1.086))
  else:
   for j in [1,-1] if spruce or pine or rn()>.54 else [1 if i%2==0 else -1]:
    if rn()<(.26 if spruce else .15):continue
    t=angle+uniform(.18,1.62 if not pine else .68)*j
    m=uniform(.73,1.21)*light*(.89+.19*(1-taper))
    size=scaleLeaf*uniform(.712,1.34)
    fat=uniform(.045,.094) if spruce or pine else uniform(.085,.145) if tile==9 else uniform(.185,.459)
    if tile==2 and rn()<.44:m*=uniform(.41,.58)
    leaf(canvas,x,y,t,size,fat,tint(col,m),not (spruce or pine))

def tuft(canvas,tile):
 # A bent sheaf of varied blade widths, mature panicles and meadow flowers.
 clump=tile==12
 height=uniform(377,421)
 for i in range(78 if clump else 68):
  x=uniform(66,448);y=AT-19+uniform(-6,5)
  h=height*(1-.31*abs(x-256)/235)*uniform(.35,1)
  s=uniform(-.227,.227)+(x-256)*.0011
  k=uniform(-.52,.38)
  w=uniform(1.6,4.5)
  color=tint((134,156,79) if tile!=12 else (90,117,49),uniform(.68,1.17))
  px=x;py=y
  for j in range(1,9):
   v=j/8;dx=x+h*(s*v+k*v*v*.56);dy=y-h*(v-abs(k)*.43*v**3)
   canvas.polygon([(px-w*(1.11-v),py),(px+w*(1.11-v),py),(dx+w*(1.01-v),dy),(dx-w*(1.01-v),dy)],tint(color,.49+v*.83))
   if clump and j>2:
    for b in [-1,1]:
     leaf(canvas,dx,dy,s+k*v+uniform(.33,1.25)*b,uniform(25,51),uniform(.11,.38),tint(color,uniform(.87,1.28)))
   px=dx;py=dy
  if h>height*.55 and i%8==1 and tile==14:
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


# Model axes are right, up, forward. Trees are one metre high, with
# a modelled root skirt. Branches and tufts share a single atlas and draw.
Y=np.array([0.,1.,0.]); X=np.array([1.,0.,0.])
def unit(p):
 return p/max(.00001,sqrt(p@p))
def polar(theta):
 return np.array([sin(theta),0.,cos(theta)])
def cross(p,q):
 return np.array([p[1]*q[2]-p[2]*q[1],p[2]*q[0]-p[0]*q[2],p[0]*q[1]-p[1]*q[0]])
class Tree:
 def __init__(self,species,lod):
  self.v=[];self.f=[];self.k=species;self.lod=lod
 def twig(self,a,b,ra,rb,n=5,gain=1):
  blade=unit(b-a)
  side=unit(cross(blade,X if abs(blade[0])<.92 else Y));across=cross(blade,side)
  start=len(self.v)
  k=self.k
  color=(231,224,192) if k==4 else (102,82,64) if k in (3,6,8,11) else (89,72,55)
  for j in range(n+1):
   t=2*pi*j/n
   d=cos(t)*side+sin(t)*across
   gain0=(.79+.18*rn() if j not in (0,n) else .98)*gain
   w=tint(color,gain0)
   for p,r,m in ((a,ra,0),(b,rb,1)):
    tex=(j/n*max(.31,ra*52),m*np.linalg.norm(b-a)*3.76)
    self.v.append((*(p+r*d),*d,*tex,0.,*w,0))
   if j:
    h=start+j*2
    self.f.extend([(h-2,h-1,h),(h,h-1,h+1)])
 def frond(self,p,f,l,w,tile,normal,power=1,spin=None,kind=1):
  u=unit(f);sid=unit(cross(u,X if abs(u[0])<.91 else Y));perp=cross(u,sid)
  start=len(self.v)
  if spin is None:spin=uniform(0,2*pi)
  offset=(cos(spin)*sid+sin(spin)*perp)*(.5*w)
  strength=min(1.,l*4.1)
  for h,m in [(0,-1),(0,1),(1,-1),(1,1)]:
   x=m*.5+.5
   t=(tile%4+.017+x*.966)/4,1-(tile//4+.017+(1-h)*.966)/4
   d=unit(normal+offset*(1.37*m)+h*u*.41)
   col=tint([194,194,185],power*((.81 if kind==1 else .74) if not h else 1.05))
   self.v.append((*(p+offset*m+u*l*h),*d,*t,kind+h*strength*.84,*col,255))
  self.f.extend([(start,start+2,start+1),(start+1,start+2,start+3)])
 def crown(self,p,r,aim,tile,number=9,aspect=.89):
  # Distribute twig sprays over a branch hemisphere, with bent normals so
  # light is continuous across a spray and the low LOD near its edge.
  d=unit(aim)
  shade=uniform(.86,1.24)
  for i in range(number):
   ang=2.39996*i+uniform(-.62,.62)
   m=uniform(-.62,.97)
   lateral=polar(ang)*sqrt(1-m*m)+Y*m*aspect
   shift=unit(lateral+d*.34)
   length=r*uniform(.83,1.44)
   base=p+shift*r*uniform(-.26,.18)
   if i%5==2 and self.k==4:
    base+=Y*r*.71
    shift=unit(shift*.67-Y*.93)
   F=unit(shift+Y*.33)
   self.frond(base,F,length,r*uniform(.84,1.57),tile,unit(shift*.7+Y*.35+aim*.26),
     shade*(.81+.21*shift[1]+.26*base[1]))
 def conifer(self):
  k=self.k
  slender=k==9
  big=k==1 or k==2
  n=4 if self.lod else 12
  tile=10 if slender else k
  def stem(t):
   return Y*t+polar(k+t*.92)*t*t*.037
  for i in range(n):
   a=-.084 if i==0 else i/n
   self.twig(stem(a),stem((i+1)/n),.019*(1-a)**1.5,.019*(1-(i+1)/n)**1.5,5 if self.lod else 9)
  whorls=(12 if big else 15) if not self.lod else 9
  for i in range(whorls):
   side=5 if self.lod else (6 if i%3 else 8)
   for j in range(side):
    th=2*pi*j/side+i*1.17+uniform(-.28,.28)
    f=polar(th);z=cross(Y,f)
    u=(i+uniform(-.37,.43))/whorls
    h=(.07 if slender else .168 if big else .231)+u*(.845 if slender else .78 if big else .711)
    a=stem(h)
    extent=(.206 if big else .178)*(1-u*.86)**1.06*uniform(.74,1.13)
    if slender:extent=.072*(1-u**3)*uniform(.89,1.1)
    v=f*extent
    b=a+v*.66+Y*uniform(-.028,.015)
    c=a+v*.937+Y*(uniform(-.02,.032)+u*.029)
    if not self.lod:
     self.twig(a,b,.00431*(1-u*.73),.0021,4)
     self.twig(b,c,.0022,.0008,3)
    light=.68+.41*h
    if k==2:light=.82+.56*h
    if slender:
     self.frond(a*.28+c*.72,Y+f*.12,.136-.051*u,.069,tile,f+Y*.14,light)
    elif self.lod:
     for t in (0,1):
      self.frond(a,c-a+Y*.037,extent*1.34,.162*(1-u*.63),tile,f*.83+Y*(.82 if t==0 else .31),light,pi*.5*t)
    else:
     for g in range(6 if i+3<whorls else 3):
      j1=1 if g%2 else -1
      bend=unit(f*.93+z*j1*uniform(.22,.887)+Y*(.21+.39*u+uniform(-.54,.38)))
      along=(g//2)*.297+.056
      base=a+(c-a)*along-Y*(.028*sin(along*pi))
      length=extent*uniform(.338,.71)+.023
      self.frond(base,bend,length,length*.89,tile,unit(bend*.4+f*.55+Y*.33),light*uniform(.89,1.18))
  for j in range(4):self.frond(stem(.91),Y+polar(j*pi*.5)*.32,.122,.045,tile,Y,1.12)


 def hardwood(self):
  k=self.k
  tile={3:3,4:6,5:7,6:4,7:5,8:3,10:9,11:11,12:12,13:8}[k]
  shrub=k>=12
  n=18 if k in (3,4,6,7,8) else 22 if not shrub else 14
  if self.lod:n=14 if not shrub else 6
  width={3:.377,4:.182,5:.109,6:.341,7:.249,8:.229,10:.382,11:.318,12:.531,13:.64}[k]
  trunk={3:.56,4:.29,5:.135,6:.276,7:.35,8:.421,10:.21,11:.32,12:.038,13:.033}[k]
  bent=uniform(.042,.135)*(.57 if k in (4,5) else 1)
  a0=uniform(-pi,pi)
  r=.014 if k in (4,5) else .0295 if k in (6,10) else .021
  tree0=np.array([0.,-.085,0.])
  def position(u):
   return Y*u+polar(a0+u*.573)*bent*u+polar(a0+u*9.12)*(.0135*min(1,u*4))
  start=tree0
  sections=(6 if self.lod else 11)
  for j in range(sections):
   s=(j+1)/sections
   end=position(s*.88);br=r*(1-s)**1.18
   self.twig(start,end,r*(1-j/sections)**1.18,br,6 if self.lod else 9)
   start=end
  if not self.lod and not shrub:
   for i in range(5):
    angle=pi*.4*i+uniform(-.282,.282)
    self.twig(position(.096),polar(angle)*r*2.28-Y*.029,r*.613,r*.388,6)
  for i in range(n):
   u=(i+.5)/n;h=trunk+(.81-trunk)*u
   theta=2.399963*i+uniform(-.42,.42)
   a=position(h)
   shape=1-u*u*.93 if k in (3,8) else (.829+.24*sin(pi*u))*(1-u**2)**.641
   extension=width*shape*uniform(.72,1.14)
   f=polar(theta);side=cross(Y,f)
   rise=(1-h)*uniform(.3,.54)
   if k==3:rise=(1-h)*uniform(.51,.658)
   if k==4:rise*=uniform(.67,1)
   if shrub:rise*=.61
   b=a+f*extension*.367+Y*rise*.61+side*uniform(-.042,.042)
   c=a+f*extension*.752+Y*rise+side*uniform(-.035,.035)
   radius=width*.395+.021
   if self.lod:
    self.twig(a,c,r*.56*(1-h),.002,3)
    self.crown(c,radius*1.55,f+Y*.46,tile,6)
    continue
   self.twig(a,b,r*.66*(1-u*.87),r*.38*(1-u*.78),5)
   self.twig(b,c,r*.4*(1-u*.78),.0031,4)
   for j in range(4):
    base=c if j<2 else b*.55+c*.45
    orient=unit(f*uniform(.53,.94)+side*((1 if j%2 else -1)*uniform(.43,1.24))+Y*uniform(-.63,.95))
    point=base+orient*radius*uniform(.47,1.18)
    self.twig(base,point,r*.182,.00132,3)
    self.crown(point,radius*uniform(.51,.966),orient,tile,10 if k!=5 else 9)
  self.crown(position(.878),.111 if k!=3 else .156,Y,tile,11 if self.lod else 25)
 def flowers(self):
  count=16 if not self.lod else 5
  for j in range(count):
   a=2*pi*j/count
   d=uniform(.032,1.98)
   p=polar(a)*d+polar(a+.43)*uniform(.01,.48)
   q=p-Y*.199
   L=uniform(.396,1.26)*(1.16-d*.209)
   h=unit(Y+polar(a)*.19)
   tile=14 if self.k==15 or rn()<.66 else 13 if self.k==14 else 15
   self.frond(q,h,L,uniform(.41,1.02)*(1.38 if self.lod else 1),tile,h+polar(a)*.51,uniform(.92,1.36),a*1.73,2.)
 def arrays(self):
  if self.k in (0,1,2,9):self.conifer()
  elif self.k<=13:self.hardwood()
  else:self.flowers()
  vertices=np.asarray(self.v,dtype=np.float32); faces=np.asarray(self.f,dtype=np.uint16)
  if self.k<14:
   vertices[:,:3]/=np.max(vertices[:,1])
  return vertices,faces


@numba.njit(cache=True)
def bake(v,faces,atlas,n,yaw):
 pixels=np.zeros((n,n,4),np.uint8)
 zbuffer=np.zeros((n,n),np.float32)-100
 proj=v.copy()
 for j in range(len(v)):
  proj[j,0]=((v[j,0]*cos(yaw)+v[j,2]*sin(yaw))/1.56+.5)*n
  proj[j,1]=(1.059-v[j,1])/1.145*n
  proj[j,2]=-v[j,0]*sin(yaw)+v[j,2]*cos(yaw)
 for f in faces:
  a,b,c=proj[f[0]],proj[f[1]],proj[f[2]]
  u=b-a;w=c-a
  area=u[0]*w[1]-u[1]*w[0]
  if abs(area)<1e-5:continue
  for j in range(max(0,int(min(a[1],b[1],c[1]))),min(n,int(max(a[1],b[1],c[1]))+1)):
   for i in range(max(0,int(min(a[0],b[0],c[0]))),min(n,int(max(a[0],b[0],c[0]))+1)):
    x=i+.5-a[0];y=j+.5-a[1]
    s=(x*w[1]-y*w[0])/area;t=(y*u[0]-x*u[1])/area
    if s<0 or t<0 or s+t>1:continue
    depth=a[2]+u[2]*s+w[2]*t
    if depth<=zbuffer[j,i]:continue
    leaf=a[8]>.5
    if leaf:
     sx=max(0,min(2047,int((a[6]+u[6]*s+w[6]*t)*2048)))
     sy=max(0,min(2047,int((1-a[7]-u[7]*s-w[7]*t)*2048)))
     if atlas[sy,sx,3]<118:continue
    light=1+.17*(a[4]+u[4]*s+w[4]*t)
    for q in range(3):
     value=(a[q+9]+u[q+9]*s+w[q+9]*t)*(atlas[sy,sx,q]/196 if leaf else 1.06)
     pixels[j,i,q]=max(1,min(255,value*light))
    pixels[j,i,3]=255
    zbuffer[j,i]=depth
 return pixels
def imprint(j,s):
 u=(j%4)/4
 t=1-(j//4)/4
 start=len(s.v)
 for i in range(2):
  shift=polar(pi*.5*i)*.78
  for h,m in [(0,-1),(0,1),(1,-1),(1,1)]:
   pos=Y*(h*1.145-.086)+shift*m
   normal=unit(shift*m*.77+Y*(h-.05))
   a=u+(.5+m*.5)*.25;b=t+(h-1)*.25
   s.v.append((*pos,*normal,a,b,3.,255,255,255,255))
  s.f.extend([(start,start+2,start+1),(start+1,start+2,start+3)])
  start+=4
 return np.asarray(s.v,dtype=np.float32),np.asarray(s.f,dtype=np.uint16)
def encode(vertices,faces):
 dst=struct.pack('<ii',len(vertices),len(faces)*3)
 assert len(vertices)<64000
 data=np.empty(len(vertices),dtype=[('d','<f4',(9,)),('color','u1',(4,))])
 data['d']=vertices[:,:9];data['color']=vertices[:,9:].round()
 return dst+data.tobytes()+faces.astype('<u2').tobytes()
def nursery():
 crowns=Image.new('RGBA',(2048,2048));result=bytearray(b'VGR2')
 count=17
 result+=struct.pack('<i',count)
 for k in range(count):
  triangles=[]
  for lod in range(3 if k<14 else 2):
   rng.seed(k*2371+15663)
   model=Tree(k,lod)
   vertices,faces=model.arrays() if lod<2 else imprint(k,model)
   if k<14 and lod==0:
    pixels=bake(vertices,faces,sprays,1024,0.)
    block=Image.fromarray(pixels).resize((512,512),Image.Resampling.LANCZOS)
    crowns.paste(block,(k%4*512,k//4*512))
   result+=encode(vertices,faces)
   triangles.append(len(faces))
  print(k,triangles)
 crowns.save(out/'Crown.png')
 (out/'Nursery.bytes').write_bytes(zlib.compress(result,8)[2:-4])
nursery()
