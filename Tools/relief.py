"""Bake the authored Valdoria relief and channels from Unity's actual road survey.

Run ValdoriaChecks -rrtest -rrsurvey -noaudio, then
python Tools/relief.py QA0100/Tests/Survey/Roads.tsv Assets/Resources/Land.bytes
Uses numpy, numba and scipy. All distances and heights are in metres.
The two driveable levels of the interchanges are fitted at run time.
"""
from pathlib import Path
import collections,math,struct,zlib,argparse
import numpy as np
import scipy.ndimage as ndi
from scipy.interpolate import CubicHermiteSpline
from scipy.spatial import cKDTree
from numba import njit
from math import sin,cos,exp,pi
S=5
X0,Z0=-1600,-10000
W,H=2561,4001
cols=X0+np.arange(W,dtype=np.float32)*S
rows=Z0+np.arange(H,dtype=np.float32)*S
X,Z=cols[None,:],rows[:,None]

towns=[(2920,4680),(3240,-5360),(6060,-370),(9820,4390),(9150,-5760),(3730,9040),(1800,-8670)]
grades=[(8250,2260,147,148),(5240,-6380,184,185)]
# Centre, two radii, water level and shore rotation in radians.
lakes={
 'Fontana':(4520,6900,356,273,217,.37),
 'Stella':(7300,7900,385,233,331,-.35),
 'Lago Azzurro':(7660,3650,391,483,128,.34),
 'Vino':(2000,-6760,267,379,85,.26),
 'Sereno':(4220,-5980,266,223,129,-.35),
 'Oasi':(8990,-3410,331,171,80,-.68),
 'Monteluce':(3600,4620,198,135,163,.8),
 'Pontile':(7060,-8580,214,258,141,.52),
 'Valle':(978,3595,114,121,82,.29)
}
# Name and ordered channel stations (east, north, water level, half width).
# Rapids get a short steep run followed by a deep plunge pool.
rivers={
 'Luma':[(4430,6890,217,21),(4210,6940,217,20),(4150,6960,214,19),(4120,6950,193,16),
 (3960,6880,180,17),(3730,6900,174,17),(3420,6960,166,21),(3090,6670,153,20),
 (2720,6650,142,20),(2340,6625,133,18),(1910,6460,114,22),(1450,6360,103,16),
 (920,6240,84,17),(600,6000,69,16),(-50,6120,44,22),(-520,6400,26,18),
 (-934,6540,9,17),(-1135,6540,1.12,23),(-1235,6490,-.53,27)],
 'Gelsa':[(3670,4560,163,13),(3530,4420,162,11),(3490,4335,159,10),(3482,4320,147,11),
 (3420,4170,139,16),(3190,4080,131,15),(2760,4100,127,17),(2450,4230,114,15),
 (2010,4200,107,16),(1680,4220,97,16),(1390,4350,88,16),(1040,4260,75,16),
 (610,4370,64,16),(100,4360,53,17),(-282,4530,34,18),(-620,4600,23,16),
 (-1010,4470,7,16),(-1135,4490,1,16),(-1232,4500,-.52,19)],
 'Tiglio':[(4100,-6030,129,16),(3800,-6280,128,16),(3430,-6480,117,15),(3210,-6510,110,14),
 (2850,-6660,106,13),(2720,-6630,105,12),(2660,-6620,104,10),(2625,-6620,89,10),
 (2220,-6680,85,16),(2000,-6760,85,16),(1800,-6790,85,12),(1630,-6760,83,14),
 (1190,-6530,66,13),(820,-6570,52,16),(340,-6710,42,16),(58,-6650,34,17),
 (-234,-6780,26,15),(-647,-6880,21,18),(-1060,-6830,5,22),(-1200,-6820,-.4,27)],
 'Val di Sella':[(7560,3960,128,16),(7370,4110,128,14),(7120,4290,138,12),(7070,4750,164,11),
 (7170,5100,183,9),(7070,5320,191,10),(7050,5340,209,9),(7190,5690,232,12),
 (7070,6040,253,12),(6985,6570,269,10),(6790,6880,279,12),
 (6950,7350,301,12),(7140,7560,329,12),(7250,7850,331,12)][::-1],
 'Verde':[(6980,-8470,141,10),(6760,-8320,141,12),(6690,-8260,134,11),(6750,-7830,119,11),
 (6930,-7470,114,9),(6900,-7040,108,12),(6640,-6740,101,12),(6350,-6580,98,10),
 (6210,-6000,91,11),(6070,-5700,87,12),(5840,-5650,85,9)],
 'Fiordaliso':[(8970,-2720,119,9),(8820,-2940,110,10),(8750,-3070,104,9),
 (8750,-3090,85,11),(8840,-3260,80,13),(8990,-3400,80,11)],
 'Olmo':[(1190,3320,112,10),(1118,3380,103,10),(1101,3398,88,10),(1040,3500,82,10),(986,3604,82,11)]
}

def read_survey(file):
 paths=[];widths=[];titles=[]
 for line in file.read_text('utf-8-sig').splitlines():
  if line.startswith('@'):
   _,i,w,title,choices=line.split('\t')
   assert int(i)==len(paths)
   paths.append([]);widths.append(float(w));titles.append(title)
  else:paths[-1].append(tuple(map(float,line.split('\t'))))
 return [np.array(p,np.float32)[:,:2] for p in paths],np.array(widths,np.float32),titles

def ramp(a,b,v):
 f=np.clip((v-a)/(b-a),0,1)
 return f*f*(3-2*f)

def mix(a,b,t):return a+(b-a)*t
def idx(x,z):
 return np.clip(np.rint((x-X0)/S),0,W-1).astype(int),np.clip(np.rint((z-Z0)/S),0,H-1).astype(int)
def read(h,points):
 x,z=points[:,0],points[:,1]
 return ndi.map_coordinates(h,[(z-Z0)/S,(x-X0)/S],order=1,mode='nearest')

def stamp_ways(paths,widths):
 # In a local band around each road keep exact segment width and signed distance.
 gaps=np.full((H,W),20000,np.float32)
 owner=np.full((H,W),-1,np.int16)
 for i,p in enumerate(paths):stamp(p,widths[i],gaps,owner,i)
 # Far from roads, distances need not be sub-metre.
 far=ndi.distance_transform_edt(gaps>20).astype(np.float32)*S+20
 gaps[:]=np.where(gaps>20,far,gaps)
 return gaps,owner

@njit(cache=True)
def stamp(p,w,gap,owner,id):
 for j in range(1,len(p)):
  x,z=p[j-1];bx,bz=p[j]
  dx=bx-x;dz=bz-z
  inv=1/max(.0001,dx*dx+dz*dz)
  r=round((x-X0)/S);t=round((z-Z0)/S)
  for k in range(max(0,t-10),min(H,t+11)):
   oz=Z0+S*k-z
   for a in range(max(0,r-10),min(W,r+11)):
    ox=X0+S*a-x
    s=max(0,min(1,(ox*dx+oz*dz)*inv))
    d=math.sqrt((ox-dx*s)**2+(oz-dz*s)**2)-w
    if d<gap[k,a]:gap[k,a]=d;owner[k,a]=id

@njit(cache=True)
def envelopes(f,bounds,clip=False):
 # Two clipped cones bound complementary cut and fill at every terrace.
 # Their average conserves broad valley levels and removes implausible road steps.
 if f.shape!=(H,W) or bounds.shape!=(H,W):raise ValueError('Unexpected relief dimensions')
 lo=f.copy();hi=f.copy()
 for rep in range(2):
  for d in (1,-1):
   for k in range(H):
    r=k if d==1 else H-1-k
    for j in range(W):
     c=j if d==1 else W-1-j
     for n in range(4):
      rr=r-(0 if n==0 else d)
      cc=c+(n-2 if n!=0 else -d)
      if 0<=cc<W and 0<=rr<H:
       h=min(bounds[r,c],bounds[rr,cc])*(1 if rr==r or cc==c else 1.4142)
       lo[r,c]=min(lo[r,c],lo[rr,cc]+h)
       hi[r,c]=max(hi[r,c],hi[rr,cc]-h)
 if clip:return lo,hi
 return lo,hi

def sculpt():
 rng=np.random.default_rng(247122)
 def bump(x,z,a,b):
  return np.exp(-((X-x)/a)**2-((Z-z)/b)**2)
 def noise(m):
  h=int(1+(H-1)*S/m)
  w=int(1+(W-1)*S/m)
  return ndi.zoom(rng.standard_normal(size=(h,w),dtype=np.float32),(H/h,W/w),order=3,mode='mirror')
 # Keep the original coastline and signature ridges around the old circuit.
 hill=164*bump(3040,950,710,760)+124*bump(1990,846,789,786)+85*bump(1140,-1190,733,545)
 hill+=44*bump(-200,696,540,479)+30*bump(-510,-374,436,488)
 waves=5.7*np.sin(.007*X+.002*Z)+4*np.cos(.009*Z)+2.6*np.sin((X-Z)*.011)+2*np.sin(.016*X+.011*Z)
 inner=35+hill+waves
 # Original regional art direction. The same ridge and pasture masks are
 # sampled by the vegetation generator and the regional terrain shader.
 away=ramp(1690,3480,np.maximum(abs(Z),X-1550))
 inland=ramp(-1135,-240,X)
 alps=bump(7220,7260,2730,2610)+.54*bump(3800,8380,2350,2870)
 u=1.0-abs(noise(628))*.385
 ridges=noise(222)
 east=bump(8550,-2830,2080,2480)
 arid=east*18+4.3
 plateaus=np.tanh(noise(490)*3.5)*arid
 plains=(1-ramp(-231,320,X))*.6+.4
 region=126+alps*165+36*np.sin(X*.0012-Z*.0008)+noise(1123)*33+21*u+plateaus
 region+=36*bump(2920,-7250,2280,1740)+87*bump(5990,-7860,1300,1280)
 result=2.2+inland*mix(inner,region,away)
 rough=(5+inland*(8+9*away+44*alps+east*12))
 result+=inland*(ridges*.61+noise(80)*.19+noise(26)*.083+noise(12)*.023)*rough
 for x,z,w,d,h in [(6100,7730,348,568,219),(7780,7920,401,351,175),(8040,6670,420,436,205),
  (8310,6170,430,324,144),(7590,6380,462,606,112),(5990,6920,380,280,172),
  (5230,7650,310,450,128),(2380,1280,394,341,122),(2862,906,310,400,100),
  (4370,8230,362,600,136),(6180,5280,550,360,111),(5900,-7900,410,376,104),
  (10550,-4950,390,670,191),(7770,-2680,226,364,127),(9310,-1870,431,299,88),
  (2820,2540,460,420,113),(4900,-1780,620,550,91)]:
  result+=bump(x,z,w,d)*h
 # Step cuts at the stone quarry. A road runs along the working rim.
 radial=np.hypot((X-7550)*.92,Z+3060)
 quarry=88+np.floor(np.maximum(radial-67,0)/34)*10.5
 result=mix(result,quarry,1-ramp(271,396,radial))
 return np.maximum(result,4.2).astype(np.float32)

def station_points(markers):
 p=np.array(markers,float)
 d=np.linalg.norm(np.diff(p[:,:2],axis=0),axis=1)
 t=np.r_[0,np.cumsum(d)]
 a=np.diff(p,axis=0)/d[:,None]
 deriv=np.vstack((a[0],(a[1:]+a[:-1])*.5,a[-1]))
 arc=CubicHermiteSpline(t,p,deriv)
 out=np.linspace(0,t[-1],math.ceil(t[-1]/2.4)+1)
 curve=arc(out)
 # Water does not flow uphill. Only interpolate widths and positions cubically.
 curve[:,2]=np.interp(out,t,p[:,2])
 return curve.astype(np.float32)

def water_map(paths,check=False):
 # Deliberate drainage cuts, not random blue patches. Positive margin is dry.
 surface=np.full((H,W),-900,np.float32)
 banks=np.full((H,W),1e5,np.float32)
 fall=np.zeros((H,W),np.float32)
 flow=np.zeros((H,W),np.uint8)
 allp=np.concatenate(paths); ids=np.repeat(np.arange(len(paths)),[len(p) for p in paths])
 if check:street=cKDTree(allp)
 def mark(p,tag,margin):
  x,z=p[:,0],p[:,1]
  left,bottom=idx(x.min()-margin,z.min()-margin);right,top=idx(x.max()+margin,z.max()+margin)
  sl=np.s_[bottom:top+1,left:right+1]
  point=np.stack(np.meshgrid(cols[left:right+1],rows[bottom:top+1]),axis=-1)
  if tag in lakes:
   u,v,a,b,h,yaw=lakes[tag]
   dx,dz=point[:,:,0]-u,point[:,:,1]-v
   m=(dx*cos(yaw)+dz*sin(yaw))/a
   n=(dz*cos(yaw)-dx*sin(yaw))/b
   rad=np.arctan2(m,n)
   w=1+.079*np.sin(rad*4-1)+.06*np.cos(rad*6)+.029*np.sin(rad*11+3)+.015*np.sin(rad*17)
   gap=(np.hypot(m,n)-w)*min(a,b)
   level=h
   steep=0
   angle=0
   if check:
    mask=gap<0
    dist=street.query(point[mask])[0]
    print(tag,'road clearance',round(dist.min(),1))
  else:
   pts=point.reshape(-1,2)
   near=cKDTree(p[:,:2])
   dist,j=near.query(pts)
   shape=point.shape[:2]
   gap=(dist-p[j,3]).reshape(shape)
   # Sandbars and outside bends change only the wet edge, leaving the bed level intact.
   gap+=1.32*np.sin(point[:,:,0]*.142+point[:,:,1]*.091)+.96*np.sin(point[:,:,1]*.39-point[:,:,0]*.081)
   level=p[j,2].reshape(shape)
   spans=np.diff(p[:,2])
   tilt=ndi.gaussian_filter1d(np.abs(np.r_[spans,0])/2.4,1.53)
   steep=tilt[j].reshape(shape)
   tangent=np.gradient(p[:,:2],axis=0)
   angle=1+np.rint((np.arctan2(tangent[j,1],tangent[j,0])+pi)*254/(2*pi)).reshape(shape)
   if check:
    dist,node=street.query(p[:,:2])
    sections=np.flatnonzero((dist<9)&(dist<=ndi.minimum_filter1d(dist,50)))
    print(tag,'crossings',[(int(ids[node[j]]),*map(int,p[j,:2])) for j in sections])
  # Merge channels into a continuous lake shore without drawing two water skins.
  prev=banks[sl];update=gap<prev
  surface[sl]=np.where(update,level,surface[sl])
  fall[sl]=np.where(update,steep,fall[sl])
  flow[sl]=np.where(update,angle,flow[sl])
  banks[sl]=np.minimum(gap,prev)
 for name,(x,z,a,b,h,yaw) in lakes.items():
  mark(np.float32([[x,z]]),name,230+max(a,b)*1.25)
 for name,markers in rivers.items():
  p=station_points(markers)
  # Use overlapping windows. A long winding valley otherwise touches millions
  # of cells nowhere near the water, making development bakes unnecessarily slow.
  if check:mark(p,name,50)
  else:
   for k in range(0,len(p),197):mark(p[k:k+211],name,242)
 return surface,banks,fall,flow

def square_patch(x,z,length,depth,blend,field,target):
 low,bottom=idx(x-length-blend,z-depth-blend)
 right,top=idx(x+length+blend,z+depth+blend)
 sel=np.s_[bottom:top+1,low:right+1]
 offset=np.maximum(abs(cols[low:right+1]-x)-length,abs(rows[bottom:top+1,None]-z)-depth)
 field[sel]=mix(field[sel],target,1-ramp(0,blend,offset))

def shape_grid(paths,widths,tags):
 print('Preparing survey',flush=True)
 gap,owner=stamp_ways(paths,widths)
 print('Regional relief',flush=True)
 land=sculpt()
 print('Watersheds',flush=True)
 level,margin,steep,flow=water_map(paths)
 # Bring valleys down to their drainage level before the grade solver.
 # Leave room for a bridge deck and beams. Limit the actual grades below.
 reach=1-ramp(30,204,margin)
 valley=level+7.3+np.maximum(0,margin-43)*.035
 land=mix(land,valley,reach*.968)
 land=np.maximum(land,(level+6.94)*reach)
 inland=ramp(-1135,-923,X)
 land=mix(land,2.2,1-inland)
 # Broad building plots. Keep the historic old town, garage and station
 # locations, with quieter gradients on side streets and the runway.
 square_patch(797,0,650,535,407,land,43.5)
 targets=[149,167,164,173,134,197,111]
 for (x,z),h in zip(towns,targets):square_patch(x,z,349,374,428,land,h)
 for k in range(220,252,2):
  x,z=(paths[k+1][0]+paths[k+1][-1])*.5
  floor=np.median(read(land,paths[k]))
  square_patch(x,z,195,180,143,land,floor)
 for x,z,road,lower in grades:
  floor=round(float(land[round((z-Z0)/S),round((x-X0)/S)]))
  square_patch(x,z,301,313,343,land,float(floor))
 square_patch(4700,1025,617,144,248,land,159)
 # Cutting the road bed and grading the shoulders. The constraints relax away
 # from the road to preserve cliffs and mountain ridges. Two conjugate envelopes
 # remove grade spikes even where the high and low parts of a hairpin meet.
 print('Grade control',flush=True)
 def mean(f,sig):
  return ndi.gaussian_filter(f,sig,mode='nearest',truncate=3)
 major=(widths[np.maximum(owner,0)]>=6.8)
 r=1-ramp(2,64,gap)
 g=mean(land,6.5)
 land=mix(land,g,r*.85)
 bounds=mix(np.where(major,.087,.106).astype(np.float32),1.42,ramp(14,95,gap))*S
 bounds=np.where(X<-1120,.088*S,bounds).astype(np.float32)
 lo,hi=envelopes(land,bounds);base=(lo+hi)*.5
 # Reduce crossfall by extrapolating a smooth plane from the nearest
 # surveyed centreline. At crossings blend the two carriageways as one.
 centers=np.zeros_like(base)
 weights=np.zeros_like(base)
 for i,path in enumerate(paths):
  xi,zi=idx(*path.T)
  np.add.at(centers,(zi,xi),ndi.gaussian_filter1d(read(base,path),4.1))
  np.add.at(weights,(zi,xi),1)
 c=mean(centers,3.63)
 den=mean(weights,3.63)
 profile=mix(base,c/np.maximum(den,.000001),.684*(1-ramp(-1,18,gap))*ramp(.001,.035,den))
 bounds=mix(np.where(major,.099,.118).astype(np.float32),1.42,ramp(8,81,gap))*S
 lo,hi=envelopes(profile,bounds);top=(lo+hi)*.5
 near=mean(top,2.66)
 top=mix(top,near,1-ramp(4,48,gap))
 # At the landward edge of the dune both value and first derivative meet
 # the analytic beach. Away from roads retain soil and rock micro-relief.
 top=mix(np.float32(2.2),top,ramp(-1135,-1088,X))
 top=np.maximum(top,np.float32(1.14))
 for x,z,r,l in grades:
  center=top[round((z-Z0)/S),round((x-X0)/S)]
  square_patch(x,z,207,111,80,top,float(center))
 # Water crossings have explicit minimum and maximum elevation constraints.
 guard=(margin<16)&(X>-1060)
 lower=np.where(guard,level+9.1,-1800).astype(np.float32)
 upper=np.where(guard,level+19.25,1800).astype(np.float32)
 lo,_=envelopes(upper,bounds,True);_,hi=envelopes(lower,bounds,True)
 top=np.maximum(np.minimum(top,lo),hi)
 lo,hi=envelopes(top,bounds);top=(lo+hi)*.5
 # Tighten along bends after the long cones have travelled around ridges.
 bounds=mix(np.where(major,.093,.109).astype(np.float32),1.31,ramp(13,86,gap))*S
 for iteration in range(3):
  lo,hi=envelopes(top,bounds);top=(lo+hi)*.5
 _,base=envelopes(lower,bounds)
 top=mean(np.maximum(top,base),1.24)
 # The beach has a prescribed profile, including a flat landing. Applying a
 # final height lerp at the landing reintroduced slopes at a diagonal crossing.
 # Instead propagate a maximum permissible fill from the landing, respecting
 # tighter driving grades and the actual distance to the nearest shoulder.
 coast=np.full((H,W),1800,np.float32)
 coast[:,cols<=-1120]=2.2
 # A long winding route can revisit a slope in more than four sweep
 # directions. Converge the envelope before using it as a strict ceiling.
 ceiling=coast
 for k in range(17):
  updated,_=envelopes(ceiling,bounds)
  residual=float(np.max(ceiling-updated))
  ceiling=updated
  if residual<=.001:break
 print("Coastal sweeps",k+1,"residual",residual,flush=True)
 shore=np.minimum(top,ceiling)
 shore=np.where(X<=-1098,np.maximum(shore,np.float32(2.2)),shore)
 top=mix(mean(shore,.86),shore,ramp(-1080,-970,X))
 top=np.where(X<=-1135,2.2,top).astype(np.float32)
 # Incise channels into the graded floor. The road skin is kept as a second
 # layer at crossings. No painted water or invisible bridge extends past road edges.
 waterDepth=np.minimum(4.7,np.maximum(0,-margin)*.315)
 bankWidth=np.maximum(0,margin)
 shelves=np.sin(X*.043+Z*.076)*np.sin(Z*.118-X*.087)*2.1
 bank=level+bankWidth*(.25+np.sin(X*.011-Z*.024)*.087)-waterDepth
 bank+=ramp(1,13,margin)*(shelves+.26*np.sin(X*.62+Z*.46))
 influence=1-ramp(9,72+13*np.sin(X*.024+Z*.038),margin)
 floor=mix(top,bank,influence)
 # An irregular apron of rock interrupts the upper valley wall.
 floor+=ramp(6,34,margin)*(1-ramp(47,94,margin))*ramp(7,31,gap)*shelves*.91
 floor=np.minimum(floor,top)
 floor=mix(top,floor,ramp(-1255,-1210,X))
 cut=mix(floor,top,1-ramp(7,21,gap))
 floor=mix(floor,cut,ramp(18,39,margin))
 # At a crossing the deck returns to the approach via a short embankment.
 # Restrict spans to locations actually crossing open water.
 spans=[]
 for i,path in enumerate(paths):
  m=read(margin,path)
  if m.min()>widths[i]+5:continue
  wet=np.flatnonzero(m<widths[i]+5)
  lengths=np.r_[0,np.cumsum(np.linalg.norm(np.diff(path,axis=0),axis=1))]
  for sect in np.split(wet,np.flatnonzero(np.diff(wet)>2)+1):
   mid=sect[np.argmin(m[sect])]
   j0=max(1,np.searchsorted(lengths,lengths[sect[0]]-38)-1)
   j1=min(len(path)-2,np.searchsorted(lengths,lengths[sect[-1]]+38))
   spans.append((i,int(j0),int(j1),int(mid)))
   levels=read(level,path[j0:j1+1]);g=read(top,path[j0:j1+1])-levels
   print('Bridge',i,tags[i],path[mid].round().astype(int).tolist(),'m',round(float(lengths[j1]-lengths[j0])),'clearance',round(float(min(g)),2))
 # Force the deck and approach to agree outside each river cut.
 depth=np.maximum(cut-floor,0)
 top=cut
 # Quantise to centimetres and dry out isolated outlying level cells.
 wet=(margin<18)&(X>-1260)
 levels=np.where(wet,level,-200)
 slope=np.where(wet,np.maximum(0,steep),0)
 assert top.max()<615 and top.min()>-32
 return top,depth,levels,slope,flow,gap,spans

def write_land(file,paths,top,depth,levels,slope,flow,gap,spans):
 def code(v):
  return np.clip(np.rint((v+32)*100),0,65535).astype('<u2')
 packed=code(top)
 heights=packed.astype(np.float32)*.01-32
 # Row deltas improve compression. All integers are little endian.
 chunks=[struct.pack('<4s5i',b'VRG5',W,H,S,len(paths),sum(map(len,paths)))]
 chunks.append(np.diff(packed,axis=1,prepend=np.zeros((H,1),'<u2')).astype('<u2').tobytes())
 # Sparse 100-metre patches share a one-sample overlap for bilinear reads.
 cells=[]
 for j in range(0,H-1,20):
  for i in range(0,W-1,20):
   k=np.s_[j:j+21,i:i+21]
   if np.max(levels[k])<-100 and np.max(depth[k])<.003:continue
   cells.append(struct.pack('<2H',i//20,j//20)+
     np.clip(np.rint(depth[k]*100),0,65535).astype('<u2').tobytes()+
     code(levels[k]).tobytes()+np.clip(np.rint(slope[k]*512),0,255).astype(np.uint8).tobytes()+flow[k].tobytes()+
     np.clip(np.rint((gap[k]+14)*8),0,255).astype(np.uint8).tobytes())
 chunks.append(struct.pack('<i',len(cells)));chunks.extend(cells)
 chunks.append(struct.pack('<i',len(spans)))
 for s in spans:chunks.append(struct.pack('<4i',*s))
 data=b''.join(chunks)
 maxgrade=[]
 for id,p in enumerate(paths):
  h=read(heights,p)
  g=np.abs(np.diff(h))/np.maximum(.001,np.linalg.norm(np.diff(p,axis=0),axis=1))
  maxgrade.append((round(float(g.max())*100,1),id,p[g.argmax()].astype(int).tolist()))
 print('Top grades',sorted(maxgrade,reverse=True)[:12])
 # Refuse to replace the last good asset with a bank or a stair at a join.
 if max(maxgrade)[0]>=18 or not np.isfinite(heights).all():
  raise ValueError('Unsafe road grade or missing terrain sample')
 compressed=zlib.compress(data,5)[2:-4]
 temp=file.with_suffix('.part')
 temp.write_bytes(compressed)
 temp.replace(file)
 print('Packed',len(compressed),'raw',len(data),'overlays',len(cells),'bridges',len(spans),'min max',heights.min(),heights.max())

def main():
 p=argparse.ArgumentParser(description=__doc__)
 p.add_argument('survey',type=Path)
 p.add_argument('bake',type=Path)
 p.add_argument('--check',action='store_true')
 args=p.parse_args()
 paths,widths,titles=read_survey(args.survey)
 if args.check:water_map(paths,True)
 else:write_land(args.bake,paths,*shape_grid(paths,widths,titles))
if __name__=='__main__':main()
