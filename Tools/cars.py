"""Rivals Racing • body shop
Run with Blender 5.2 in background mode. Options after -- are asset names,
--traffic-only, --sports-only, --lod-check and --audit. Profiles in metres.
+x right, -y ahead, +z up. All structural stations are relative to the axles.
The artist file preserves named materials. FBX streams an integer surface id
and local occlusion in UV0 to batch opaque surfaces on each articulated part.
"""
import sys, pathlib, math, json, array
from math import pi, tau, cos, sin, exp, sqrt, atan2, acos, radians
import bpy as b
from mathutils import Vector as V, Quaternion as Q

root=pathlib.Path(__file__).resolve().parents[1]
out=root/'Assets'/'Resources'
out.mkdir(exist_ok=True,parents=True)
args=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
# id, display, trim, base price, speed, acceleration, handling, paint,
# half length, axle, cowl, height, half width, spokes
specs=[
    ["Charger","Dodge Charger","SRT Hellcat",0,48,6.55,1,"F54616",2.54,1.52,0.99,1.45,1,5],
    ["Mazda","Mazda MX-5","RF",0,45,6.05,1.09,"CF1936",1.96,1.16,0.852,1.21,0.89,8],
    ["Golf","Volkswagen Golf","GTI",3800,50,6.8,1.08,"E2E9EB",2.12,1.31,0.994,1.47,0.924,5],
    ["Civic","Honda Civic","Type R",5600,52,7.15,1.09,"197EF5",2.29,1.36,0.966,1.412,0.938,10],
    ["GR86","Toyota GR86","GT",7000,53,7.45,1.13,"FC6024",2.13,1.3,0.897,1.274,0.921,7],
    ["WRX","Subaru WRX","STI",9200,55,7.82,1.1,"1C46CB",2.28,1.342,0.99,1.45,0.947,9],
    ["Z370","Nissan 370Z","Nismo",11800,57,8.16,1.11,"E4B429",2.18,1.275,0.918,1.29,0.955,6],
    ["Mustang","Ford Mustang","GT",14200,60,8.7,1.04,"26463C",2.39,1.36,0.965,1.338,0.985,5],
    ["M4","BMW M4","Competition",17400,62,9.1,1.1,"32A578",2.38,1.43,0.95,1.35,0.981,8],
    ["R8","Audi R8","V10",21500,66,9.8,1.12,"AAADB9",2.17,1.33,0.827,1.19,1.01,5],
    ["Carrera","Porsche 911","Carrera S",25500,68,10.15,1.16,"2E92E4",2.235,1.23,0.87,1.25,0.967,10],
    ["Huracan","Lamborghini Huracán","EVO",32000,72,10.8,1.13,"B5E322",2.225,1.31,.765,1.165,.957,5]
]
# A-pillar foot and roof joint, C-pillar roof joint and deck joint.
stations=[
    (-1.19,-.23,.69,1.727),(-.836,.057,.60,1.24),
    (-1.25,-.46,1.37,1.94),(-1.32,-.41,.72,1.958),
    (-1.06,-.16,.526,1.647),(-1.22,-.42,.788,1.635),
    (-1.02,-.047,.41,1.755),(-1.025,-.066,.556,1.954),
    (-1.15,-.171,.679,1.875),(-1.47,-.32,.402,1.448),
    (-1.047,-.14,.362,1.877),(-1.206,-.168,.42,1.53)]
# Half length, width, axle, cowl, height, four stations.
civil_specs = {
    'Metro':    (1.87, .826, 1.17, .921, 1.45, -1.17, -.45, .93, 1.63),
    'Estate':   (2.29, .910, 1.375,.960, 1.52, -1.25, -.44, 1.72, 2.12),
    'Delivery': (2.49, .990, 1.48, 1.09, 2.18, -1.83,-1.06, 2.27, 2.39),
    'Saloon':   (2.29, .918, 1.36, .918, 1.43, -1.20, -.39, .63, 1.54),
    'Trail':    (2.38, .977, 1.43, 1.04, 1.74, -1.30, -.53, 1.39, 1.95),
    'Pickup':   (2.54, .998, 1.52, 1.03, 1.79, -1.28, -.64, .48, .58),
    'Compact':  (2.12, .906, 1.31, .931, 1.51, -1.22, -.48, 1.14, 1.84),
    'Shuttle':  (2.54, .997, 1.52, 1.06, 1.99, -1.87,-1.11, 2.13, 2.34),
    'Coupe':    (2.13, .911, 1.30, .870, 1.28, -1.03, -.16, .46, 1.65),
    'Taxi':     (2.39, .955, 1.36, .972, 1.51, -1.31, -.47, .92, 1.63),
    'Sportback':(2.396,.969,1.44,.986,1.39,-1.21,-.321,.811,2.056),
    'Roadster': (1.999,.885,1.229,.87,1.246,-.83,.01,.496,1.025),
    'Wagon':    (2.198,.922,1.353,.959,1.47,-1.257,-.421,1.442,1.980),
    'Tourer':   (2.406,.99,1.464,1.011,1.788,-1.619,-.714,1.791,2.254),
    'Retro':    (2.399,.938,1.393,.911,1.372,-.936,-.341,.682,1.442),
    'Electric': (2.061,.945,1.386,.943,1.573,-1.411,-.653,.843,1.743),
    'Courier':  (2.157,.93,1.309,.993,1.915,-1.467,-.768,1.948,2.063),
    'Utility':  (2.56,1.006,1.554,1.063,1.815,-1.383,-.746,-.018,.116),
    'Ranger':   (2.066,.974,1.257,1.135,1.815,-.953,-.614,1.645,1.909),
    'Limo':     (2.596,.986,1.594,.976,1.462,-1.292,-.361,1.002,1.748)
}
# Nose and tail heights, deck taper, front/rear corner curvature,
# rubber radius, tyre width, rim radius, roof width, grille, lamp, tail.
details=[
 (.821,1.022,.105,.162,.145,.361,.274,.269,.772, 'bar','eye','race'),
 (.574,.837,.153,.284,.177,.311,.211,.232,.71, 'smile','gem','circle'),
 (.827,1.011,.085,.183,.091,.322,.225,.254,.808, 'gti','gti','box'),
 (.728,1.005,.113,.206,.18,.341,.249,.263,.78, 'type','saber','hook'),
 (.656,.922,.15,.239,.16,.319,.229,.248,.71, 'hex','crescent','lance'),
 (.806,1.032,.089,.156,.147,.338,.246,.25,.77, 'rally','hook','arch'),
 (.60,.896,.141,.24,.24,.342,.259,.263,.707, 'shark','boomerang','z'),
 (.794,1.015,.129,.178,.14,.354,.277,.26,.742, 'pony','slit','bars'),
 (.749,1.003,.121,.147,.156,.349,.279,.266,.76, 'kidney','claw','razor'),
 (.656,.899,.124,.233,.173,.341,.277,.26,.735, 'shield','wedge','pixel'),
 (.55,.832,.166,.258,.263,.345,.274,.264,.714, 'twin','oval','targa'),
 (.391,.838,.089,.228,.163,.33,.305,.254,.72, 'blade','y','chevron'),
]
# Compact van, city taxi, crossovers, electric car, saloons and light trucks
# use different wheel, centre of mass, roof, greenhouse and fascia sections.
civil_lines=[
 ('gti','gem','box',.305,.758,.951),('hex','saber','arch',.336,.803,1.009),
 ('van','van','pillar',.369,.887,1.092),('lux','eye','lance',.327,.776,.978),
 ('rally','hook','arch',.392,.945,1.081),('truck','truck','pickup',.406,.959,1.057),
 ('type','crescent','hook',.315,.756,.982),('gti','gti','pillar',.355,.926,1.103),
 ('pony','slit','bars',.33,.704,.913),('bar','eye','race',.344,.825,1.021),
 ('shield','wedge','pixel',.352,.757,1.011),('smile','gem','circle',.316,.583,.863),
 ('rally','hook','box',.336,.764,.989),('van','saber','pillar',.363,.824,1.017),
 ('retro','round','circle',.343,.819,.952),('smooth','wedge','targa',.337,.716,.946),
 ('type','van','pillar',.328,.849,.953),('truck','truck','pickup',.41,.996,1.08),
 ('jeep','round','pickup',.404,1.034,1.113),('lux','claw','razor',.363,.851,1.046)]
civil_paints=['8EA7A7','345A66','E4E0D3','75544C','44443E','7D3733','3F88BB','B5B3AE','8A3B56','E2BF42','345365','C74A2C','A4A589','3B4261','EEDABC','C9F1EC','E6EAEE','718383','747C57','151A27']

palette=[
 ('Paint','B02924'),('Aero','222936'),('Bright','CED4DA'),('Alloy','9098A4'),
 ('Sidewall','202228'),('Glass','283440'),('Cabin','1B1D22'),('Road lamp','F5F9FF'),
 ('Tail','FF152A'),('Lens','7E101B'),('Grille','11151B'),('Chrome','B0B8C0'),
 ('Edge','373C42'),('Tread','191B1F'),('Carbon','232629'),('Ceramic','7C7977'),
 ('Caliper','F13B0F'),('Hide','3A3B40'),('Seam','090C10'),('Steel','636D72'),
 ('Satin','727886'),('Mirror','95B1CD'),('Amber','FE8C1A'),('Dial','D7FCFF'),
 ('Linen','E1DDC7'),('Defroster','794A34'),('Signal','FCD043'),('Reverse','DEEAF0'),
 ('Glass edge','12171F'),('Aux lamp','F7EEE7'),('Stop','FB0924'),('Coolant','2B91A0'),
 ('Insert','873029'),('Alcantara','2C2F32'),('Ceramic vents','171A21'),('Crystal','405E77'),
 ('Back glass','162837'),('Route','0A2030'),('Cluster','111622'),('Hands','925338'),('Cotton','364660'),
 ('Strap','A61317'),('Visor','153946'),('Jacket','1A2835'),
 ('Shell ceramic','E4E1DC'),('Weave','1B1A1E'),('Stitch','B5BEC9'),('Chevron','E03022'),
 ('Espresso','382319'),('Copper','815234'),('Ochre','B97C58'),('Sandstone','DEAA86'),('Tawny','714238')]
BODY,AERO,BRIGHT,RIM,TYRE,GLASS,CAB,LAMP,TAIL,LENS,GRILL,CHROME,EDGE,TREAD,CARBON,DISC,CAL,LEATHER,LINE,STEEL,SATIN,MIRROR,AMBER,DIAL,PLATE,HEAT,SIGN,WHITE,TINT,FOG,STOP,AQUA,SEAT,SUEDE,VENTS,CRYSTAL=range(36)
REARVIEW,TABLET,CLUSTER,SKIN,DENIM,BELT,VISOR,SUIT=range(36,44)
IVORY,GRAPHITE,SADDLE,PULSE,HAIR,MALT,OCHRE,SANDSTONE,TAWNY=range(44,53)
O,X,Y,Z=map(V,[(0,0,0),(1,0,0),(0,1,0),(0,0,1)])
sides=(-1,1)
def lerp(x,y,t):return x+(y-x)*t
def lin(a,z,n):return [lerp(a,z,i/n) for i in range(n+1)]
def unit(n):return [i/n for i in range(n+1)]
def sat(x):return min(1,max(x,0))
def smooth(t):
    t=sat(t)
    return t*t*(3-2*t)
def srgb(s):
    def tf(x):
        c=int(x,16)/255
        return c/12.92 if c<.04045 else ((c+.055)/1.055)**2.4
    return tuple(tf(s[j:j+2]) for j in (0,2,4))+(1.,)
def profile(t,coordinates):
    for k in range(1,len(coordinates)):
        x,z=coordinates[k-1]
        a,b=coordinates[k]
        if t<=a:return lerp(z,b,sat((t-x)/max(.00001,a-x)))
    return coordinates[-1][1]
def bevel(poly,amount=.17,n=3):
    result=[]
    for i,p in enumerate(poly):
        c=V(p)
        a=lerp(c,V(poly[i-1]),amount)
        e=lerp(c,V(poly[(i+1)%len(poly)]),amount)
        for t in unit(n):result.append(lerp(lerp(a,c,t),lerp(c,e,t),t))
    return result
def direction(points):
    v=V((0,0,0))
    for i,p in enumerate(points):v+=points[i-1].cross(p)
    return v.normalized()

class Part:
    """Mesh builder. Each patch keeps its edge loops, creases split the normals."""
    def __init__(self,name,origin=O):
        self.name=name
        self.origin=V(origin)
        self.v=[];self.f=[];self.ids=[];self.hard=[];self.ao=[]
        self.codes={}
    def vertex(self,p,occlusion=1):
        self.v.append(V(p)-self.origin);self.ao.append(occlusion)
        return len(self.v)-1
    def face(self,key,ix,flat=False):
        self.f.append(ix)
        self.ids.append(key);self.hard.append(not flat)
    def grid(self,key,rows,normal=None,loop=False,looprows=False,flat=False,shade=None,flip=False):
        height,width=len(rows),len(rows[0])
        if height<2 or width<2:return
        ids=[[self.vertex(p,shade(i,j) if shade else 1) for j,p in enumerate(row)] for i,row in enumerate(rows)]
        if normal is not None:
            i=(height-1)//2;j=(width-1)//2
            d=(V(rows[i][j+1])-V(rows[i][j])).cross(V(rows[i+1][j])-V(rows[i][j]))
            flip=d.dot(V(normal))<0
        for i in range(height if looprows else height-1):
            r,w=ids[i-1 if looprows else i],ids[i if looprows else i+1]
            for j in range(width if loop else width-1):
                a,c=(j-1,j) if loop else (j,j+1)
                self.face(key,(r[a],w[a],w[c],r[c]) if flip else (r[a],r[c],w[c],w[a]),flat)
    def cap(self,key,points,normal=None):
        if normal is not None and direction(points).dot(normal)<0:points=points[::-1]
        pos=sum(points,O.copy())/len(points)
        mid=self.vertex(pos)
        ids=[self.vertex(p) for p in points]
        for i,x in enumerate(ids):self.face(key,(ids[i-1],x,mid))
    def sweep(self,key,path,rad,slices=6,closed=False,cap=False,axis=None):
        path=[V(p) for p in path]
        t=(path[1]-path[0]).normalized()
        guide=V(axis) if axis is not None else (Z if abs(t.z)<.8 else Y)
        rings=[]
        for i,p in enumerate(path):
            prev=path[i-1] if i or closed else path[0]
            nxt=path[(i+1)%len(path)] if i+1<len(path) or closed else p
            tangent=(nxt-prev).normalized()
            x=tangent.cross(guide)
            if x.length_squared<1e-6:x=tangent.orthogonal()
            x.normalize()
            guide=x.cross(tangent).normalized()
            w=rad[i] if isinstance(rad,list) else rad
            r,s=w if isinstance(w,tuple) else (w,w)
            rings.append([p+guide*(s*cos(tau*j/slices))+x*(r*sin(tau*j/slices)) for j in range(slices)])
        self.grid(key,rings,loop=True,looprows=closed)
        if cap and not closed:
            self.cap(key,rings[0][::-1]);self.cap(key,rings[-1])
    def box(self,key,c,s,rounding=0,q=None):
        c=V(c);u,v,w=V(s)*.5
        get=lambda x,y,z:c+(q@V((x,y,z)) if q else V((x,y,z)))
        if not rounding:
            rows=[[get(a*u,h*v,k*w) for a,h in ((-1,-1),(1,-1),(1,1),(-1,1))] for k in sides]
            self.grid(key,rows,loop=True,flat=True)
            self.cap(key,rows[0][::-1]);self.cap(key,rows[1]);return
        r=min(rounding,u*.9,v*.9,w*.9)
        order=[(-1,-1),(1,-1),(1,1),(-1,1)]
        def points(x,y,z):
            return [get(a*x,h*y,z) for a,h in order]
        lower=points(u-r,v-r,-w);upper=points(u-r,v-r,w)
        self.cap(key,lower[::-1]);self.cap(key,upper)
        rings=[]
        for ax,ay,z in [(u-r,v-r,-w),(u,v,-w+r),(u,v,w-r),(u-r,v-r,w)]:
            ring=[]
            for j,(a,h) in enumerate(order):
                p=get(a*(u-r),h*ay,z);d=get(a*ax,h*(v-r),z)
                ring.extend([d,p] if j%2==0 else [p,d])
            rings.append(ring)
        # Weld equal pairs on the rim caps. Four triangular bevels at each end.
        rows=[[self.vertex(k) for k in row] for row in rings]
        for n in (0,3):
            for j in range(0,8,2):rows[n][j+1]=rows[n][j]
        for row,val in zip(rows,rows[1:]):
            for j in range(8):
                indices=tuple(dict.fromkeys((row[j-1],row[j],val[j],val[j-1])))
                self.face(key,indices,True)
    def spindle(self,key,center,axis,section,n=24,start=0,end=tau,close=False,flat=False):
        c=V(center);a=V(axis).normalized();axisx=a.orthogonal().normalized()
        axisy=a.cross(axisx)
        full=abs(end-start-tau)<.001
        radials=[axisx*cos(t)+axisy*sin(t) for t in lin(start,end,n)[:n if full else None]]
        rings=[[c+a*x+r*v for v in radials] for x,r in section]
        self.grid(key,rings,loop=full,flat=flat)
        if close:
            self.cap(key,rings[0][::-1])
            self.cap(key,rings[-1])
    def ellipse(self,key,c,size,res=12,rows=6,q=None):
        c=V(c);d=V(size)*.5
        rings=[]
        for a in lin(-1.548,1.548,rows):
            ring=[]
            for t in lin(0,tau,res)[:-1]:
                p=V((d.x*cos(t)*cos(a),d.y*sin(t)*cos(a),d.z*sin(a)))
                ring.append(c+(q@p if q else p))
            rings.append(ring)
        self.grid(key,rings,loop=True)
        self.cap(key,rings[0][::-1]);self.cap(key,rings[-1])
    def screen(self,key,centre,w,h,tilt=None):
        # Film plane on an LCD or a mirror. Its atlas band is independent of
        # Unity import order or any deformation of the underlying fascia.
        ids=[]
        for x,z in ((1,-1),(-1,-1),(-1,1),(1,1)):
            p=V((x*w*.5,0,z*h*.5))
            v=self.vertex(centre+(tilt@p if tilt else p))
            self.codes[v]=((1-x)*.5,(z+1)*.5)
            ids.append(v)
        self.face(key,tuple(ids),True)
    def object(self,mats):
        mesh=b.data.meshes.new(self.name)
        mesh.from_pydata(self.v,[],self.f,shade_flat=False)
        mesh.update()
        if mesh.validate(verbose=True):raise ValueError('Invalid mesh '+self.name)
        mesh.polygons.foreach_set('use_smooth',self.hard)
        order=sorted(set(self.ids))
        for k in order:mesh.materials.append(mats[k])
        loc={m:i for i,m in enumerate(order)}
        mesh.polygons.foreach_set('material_index',array.array('i',(loc[i] for i in self.ids)))
        uv=mesh.uv_layers.new(name='Finish')
        # Use slot centres instead of integer boundaries to survive mesh compression.
        stream=array.array('f')
        for ix,m in zip(self.f,self.ids):
            for v in ix:
                st=self.codes.get(v)
                stream.append(m+(.0625+.875*st[0] if st else .25))
                stream.append(st[1] if st else self.ao[v])
        uv.data.foreach_set('uv',stream)
        obj=b.data.objects.new(self.name,mesh)
        obj.location=self.origin
        b.context.collection.objects.link(obj)
        return obj

class Coach:
    def __init__(self,name):
        self.name=name
        self.civil=name in civil_specs
        if self.civil:
            j=list(civil_specs).index(name)
            self.id=12+j
            self.a,self.w,self.ax,self.h,self.roof,self.start,self.peak,self.rear,self.end=civil_specs[name]
            self.grille,self.light,self.tail,self.r,self.nose,self.boot=civil_lines[j]
            self.color=civil_paints[j]
            self.spokes=[7,5,6,8,6,5,7,9,5,9,5,6,10,6,5,6,7,5,6,11][j]
            self.tall=name in ('Delivery','Shuttle','Courier','Ranger','Pickup','Tourer','Utility')
            self.taper=.068 if self.tall else .085 if name in ('Limo','Retro') else .13
            self.fc=.093 if self.tall or name=='Retro' else .195
            self.bc=.08 if self.tall else .148
            self.rw=.872 if self.tall else .76 if name in ('Sportback','Coupe','Roadster') else .806
            self.tw=self.r*.672
            self.rm=self.r*(.59 if self.tall else .682)
        else:
            i=next(i for i,s in enumerate(specs) if name==s[0]);self.id=i
            self.color,self.a,self.ax,self.h,self.roof,self.w,self.spokes=specs[i][7:]
            self.start,self.peak,self.rear,self.end=stations[i]
            self.nose,self.boot,self.taper,self.fc,self.bc,self.r,self.tw,self.rm,self.rw,self.grille,self.light,self.tail=details[i]
            self.tall=False
        self.mid=(self.peak+self.rear)*.5
        self.truck=self.tail=='pickup' and name!='Ranger'
        self.van=name in ('Delivery','Shuttle','Courier','Tourer')
        self.box=name in ('Delivery','Courier')
        self.super=name in ('R8','Huracan')
        self.hatch=name in ('Golf','Estate','Compact','Electric','Metro','Trail','Wagon','Ranger') or self.van
        self.roadster=name=='Roadster'
        self.twoDoor=self.truck and name=='Utility' or name in ('Ranger','Roadster','Retro','Coupe','Metro') or not self.civil and self.id not in (0,2,3,5)
        self.base=.259 if self.tall and not self.van else (.182 if self.civil else .14)
        self.R=self.r+(.061 if self.tall else .041)
        self.track=self.w-self.tw*.5-.019
        self.upper=self.h-self.base
        self.xwindow=.903 if not self.tall else .943
        self.parts=[]
        self.plateZ=.033
        self.plateRear=(self.boot-.338 if not self.super else .446)
        if self.name in ('Carrera','Mustang','Charger','M4','GR86'):self.plateRear=self.boot-.365
        self.plateFront=max(self.base+.105,min(.414,self.nose-.238))
        if name in ('Golf','Mazda','Charger','M4','Z370','Civic'):self.plateFront-=.02
    def count(self,high,mid,far,town=None):
        if self.lod==2:return far
        if self.lod==1:return mid
        if self.civil:return town if town else (high+mid+1)//2
        return high
    def part(self,name,origin=O):
        if self.lod:return self.shell
        m=Part(name,origin);self.parts.append(m);return m
    def model(self,lod):
        self.lod=lod
        self.hi=lod==0
        self.fine=self.hi and not self.civil
        self.far=lod==2
        self.shell=m=Part(('Shell','Street','Horizon')[lod]);self.parts.append(m)
        self.shape()
        self.topline()
        self.sideDetails()
        self.facework()
        self.shoulderPanels()
        self.glasshouse()
        self.rolling()
        if self.hi:self.inside()
    def bulge(self,y):
        return exp(-((abs(y)-self.ax)/(.524 if y>0 else .486))**2)
    def width(self,y):
        edge=max(.275,self.a-self.ax-self.R+.006)
        k=smooth((abs(y)-self.a+edge)/(edge*1.273))
        tuck=.018 if self.tall else .053 if self.super or self.name=='Carrera' else .035
        return self.w*(1-self.taper*k*(.89 if y>0 else 1)-tuck*(1-self.bulge(y))*(1-k))
    def crest(self,y):
        # A convex sweep over the engine with a longer swell over the rear axle.
        if y<self.start:
            t=sat((y+self.a)/(self.a+self.start))
            return lerp(self.nose,self.h,t*(1.64-.64*t))+.008*sin(pi*t)
        if y>self.end:
            t=sat((self.a-y)/(self.a-self.end))
            return lerp(self.boot,self.h+.022,t*(1.52-.52*t))+.02*sin(pi*t)
        t=sat((y-self.start)/(self.end-self.start))
        return self.h+.022*t+.025*t*t-.025*t+.016*sin(2*pi*t)*(-1)
    def shoulder(self,y):
        swell=self.bulge(y)
        r=self.crest(y)+(.076 if self.super or self.name in ('Carrera','Mazda','Z370') else .036)*swell
        minZ=self.r*2+(self.R-self.r)+.104
        return max(r-.026,minZ-.70*(abs(y)-self.ax)**2)
    def crown(self,y):
        return self.shoulder(y)-(.056 if self.tall else .074)
    def xSide(self,y,z):
        f=sat((z-self.base)/(self.crown(y)-self.base))
        # Rolled sill, negative lower door and a taut belt highlight.
        relief=.011 if self.tall else .034 if self.name in ('R8','Huracan','Mazda','Z370','M4','GR86') else .021
        rising=.13*sat(y/(2*self.ax)+.5)
        scoop=exp(-((f-.25-rising)/.176)**2)
        belt=exp(-((f-.72-rising)/.057)**2)
        rib=exp(-((f-.677-rising)/.058)**2)
        v=1-.047*(1-f)**4-relief*scoop+.006*belt-.009*rib
        return self.width(y)*(1-(1-v)*(1-.63*self.bulge(y)))
    def inset(self,x,y,z):
        # A round return on the bumper corners and a second curve vertically.
        # A small lower kick protects the approach and departure angles.
        side=1 if y>=0 else -1
        e=abs(y)-self.a
        limit=max(.275,self.a-self.ax-self.R-.009)
        fade=smooth((e+limit)/limit)
        depth=self.bc if y>0 else self.fc
        w=self.width(y)
        u=min(1.04,abs(x/w))
        h=sat((z-self.base)/(self.crown(y)-self.base+.002))
        low=sat((.32-h)/.32)
        top=sat((h-.65)/.35)
        recede=depth*(.34*u*u+.66*u**6)
        recede+=.023*top+.017*top**3+.033*low**2
        # Recess the centre of the licence tray and follow the lamp pockets.
        if side>0:
            recede+=.012*(1-smooth((abs(x)-.237)/.154))*exp(-((h-.531)/.134)**2)
            recede+=.008*exp(-((h-.62)/.074)**2)
        y2=y-side*fade*recede
        turn=.073 if self.tall else .087
        x2=x*(1-min(.101,turn*u**9)*fade)
        inset=sat((abs(x)/w-.66)/.26)
        # A rising rear corner and a shorter front overhang.
        z2=z+fade*low**2*inset*(.074 if side>0 else .034)
        return V((x2,y2,z2))
    def S(self,k,y,z,d=0):
        return self.inset(k*(self.xSide(y,z)+d),y,z)
    def D(self,y,u):
        # Bonnet, glass and roof intersect along the same two continuous rails.
        h,c=self.crest(y),self.shoulder(y)
        w=self.width(y)*self.xwindow
        P=abs(u)
        base=lerp(h,c,smooth((P-.53)/.48))+.011*(1-P*P)
        if y<self.start:
            base+=(.018 if self.super else .012)*exp(-((P-.67)/.057)**2)*smooth((y+self.a)/.43)*smooth((self.start-y)/.23)
        ybias,t=0,0
        if y<self.peak:
            f=sat((y-self.start)/(self.peak-self.start))
            t=f*(1.295-.295*f)
            ybias=-.116*smooth((y+self.a)/min(.55,self.start+self.a))*(1-.34*f)
        elif y>self.rear:
            f=sat((self.end-y)/(self.end-self.rear))
            t=f*(1.32-.32*f)
            ybias=min(.15,(self.a-self.end)*.35)*smooth((self.a-y)/.383)*(.54+.46*f)
        else:
            f=sat((y-self.peak)/(self.rear-self.peak))
            t=1
            ybias=lerp(-.116*.66,min(.15,(self.a-self.end)*.35)*smooth((self.a-self.rear)/.383)*1.,f)
        # A shallow central crown and shoulder roll across each glass panel.
        if self.truck and y>self.end:t=0
        roof=self.roof-(.045 if self.tall else .057)*P*P-.042*P**12
        roof-=.084*(y-self.mid)**2/(.72+(.61*(self.rear-self.peak))**2)
        # Ease the longitudinal slopes into the roof and tailgate.
        if y<self.peak or y>self.rear:t+=.064*smooth((t-.44)/.545)*(1-smooth((t-.839)/.161))
        z=lerp(base,roof,t)
        x=lerp(w,self.w*(self.rw-.017*((y-self.mid)/1.5)**2),t)
        return self.inset(u*x,y+ybias*(1-P**2),z)
    def pane(self,k,y,f,d=0):
        p=self.D(y,k)
        q=self.D(y,k) if f==1 else self.inset(k*self.width(y)*self.xwindow,y,self.shoulder(y))
        return lerp(q,p,f)+X*k*(d+.018*f*(1-f)*4*sat((p.z-q.z)/.21))
    def wing(self,k,y,f):
        c=self.crown(y);x=self.width(y)*self.xwindow
        high=self.shoulder(y)
        angle=pi*.5*f
        z=c+(high-c)*sin(angle)
        side=self.xSide(y,c)
        return self.inset(k*(x+(side-x)*cos(angle)),y,z)
    def surf(self,k,x,f,d=0):
        # Fascia coordinates follow the curved front/rear stampings.
        y=k*self.a
        z=lerp(self.base,self.crown(y),f)
        p=self.inset(x*self.xSide(y,z),y,z)
        bend=(1 if x>0 else -1)*smooth((abs(x)-.55)/.52)
        return p+d*V((bend,k,0)).normalized()
    def under(self,y):
        d=abs(abs(y)-self.ax)
        return self.r+sqrt(max(0,self.R**2-d*d)) if d<=self.R+.0001 else self.base
    def shape(self):
        m=self.shell;n=self.count
        ys=[]
        for side in sides:
            if side<0:ys+=lin(-self.a,-self.ax-self.R-.006,n(11,4,2))
            else:ys+=lin(-self.ax+self.R+.006,self.ax-self.R-.006,n(32,9,3))
            ys+=[side*self.ax+self.R*sin(a) for a in lin(-pi/2,pi/2,n(34,14,7))]
        ys+=lin(self.ax+self.R+.006,self.a,n(11,4,2))
        ys=sorted(set(ys+[self.start,self.peak,self.rear,self.end]))
        for k in sides:
            fs=unit(n(15,5,2,10))
            m.grid(BODY,[[self.S(k,y,lerp(self.under(y),self.crown(y),f)) for f in fs] for y in ys],X*k,shade=lambda i,j:.752+.248*min(fs[j]*3,1))
            m.grid(BODY,[[self.wing(k,y,f) for f in unit(n(7,3,1))] for y in ys],k*X+Z)
            if self.far:continue
            for s in sides:
                arch=[y for y in ys if abs(y-s*self.ax)<=self.R+.009]
                path=[self.S(k,y,self.under(y)) for y in arch]
                # Dark return on the inside of the lip and a continuous wheelhouse.
                m.grid(GRILL,[[p,p-X*k*(self.tw+.119)] for p in path],-Z)
                m.cap(LINE,[p-X*k*(self.tw+.119) for p in path],k*X)
                lip=[]
                for y,q in zip(arch,path):
                    u=V((0,y-s*self.ax,max(0,q.z-self.r))).normalized()
                    fac=.049 if self.name in ('WRX','Ranger','Trail','Pickup','Utility') else .019
                    d=q+X*k*.009
                    lip.append([q-X*k*.01,d,d+fac*u,self.S(k,y+u.y*(fac+.009),q.z+u.z*(fac+.009),.002)])
                m.grid(BODY if fac<.023 else EDGE,lip,k*X)
                if self.fine:m.sweep(LINE,[p-.008*k*X for p in path],.003,4)
            start=-self.ax+self.R+.01;end=-start
            m.grid(AERO,[[self.S(k,y,self.base+z,dx) for dx,z in ((-.069,.06),(.002,.092),(.025,.042),(.03,.016),(-.055,-.008))] for y in lin(start,end,n(23,5,2))],k*X,flat=True)
        m.box(GRILL,(0,0,self.base+.094),(2*(self.track-self.tw*.57),2*self.a-.59,.15))
        # Body end caps stop at the fender shoulder. The ledge above closes
        # to the same edge loops as the swept bonnet or tailgate.
        self.cross=lin(-1,1,n(38,14,6,24))
        for k in sides:
            if k<0 and self.name=='Huracan':self.frontBay()
            else:m.grid(BODY,[[self.surf(k,u,f) for u in self.cross] for f in unit(n(13,5,2))],k*Y)
            y=k*self.a
            ledge=[self.wing(-1,y,f) for f in unit(n(7,3,1))[:-1]]+[self.D(y,u) for u in self.cross]+[self.wing(1,y,f) for f in unit(n(7,3,1))[::-1][1:]]
            base=[]
            for pt in ledge:
                lo,hi=-1.,1.
                for _ in range(13):
                    t=(lo+hi)*.5
                    if self.surf(k,t,1).x<pt.x:lo=t
                    else:hi=t
                btm=self.surf(k,(lo+hi)*.5,1)
                base.append([btm,lerp(btm,pt,.45)+k*Y*.004,pt])
            m.grid(BODY,base,k*Y)
    def topline(self):
        m=self.shell;n=self.count
        for j,(a,d) in enumerate((( -self.a,self.start),(self.start,self.peak),(self.peak,self.rear),(self.rear,self.end),(self.end,self.a))):
            if j==4 and self.truck:continue
            if self.roadster and j in (2,3):continue
            front=j==1
            glass=front or j==3 and not self.box
            ys=lin(a,d,n(16,5,2,9) if glass else n(21,6,3,12))
            if not glass:
                material=CARBON if j==2 and self.name in ('M4','Mazda','R8') else BODY
                m.grid(material,[[self.D(y,x) for x in self.cross] for y in ys],Z)
                continue
            if self.far:
                m.grid(TINT,[[self.D(y,x) for x in self.cross] for y in ys],Z)
                continue
            # Body-coloured pillars around a rounded windscreen with a ceramic frit.
            tail=.817 if not front and self.name in ('Mazda','R8','Huracan','Z370') else .911
            a2=.063 if front else .088
            d2=.921 if front else .893
            for k in sides:
                cols=lin(tail,1,n(5,2,1))
                m.grid(BODY,[[self.D(y,u*k) for u in cols] for y in ys],Z)
            for l,h in ((0,a2),(d2,1)):
                m.grid(BODY,[[self.D(lerp(a,d,t),u*tail) for u in self.cross] for t in lin(l,h,n(3,1,1))],Z)
            def corner(x,f,w=1):
                return self.D(lerp(a,d,f),x*tail*w)
            u2=tail-(.042 if self.van else .038)
            for k in sides:
                m.grid(TINT,[[self.D(lerp(a,d,t),u*k) for u in (u2,tail)] for t in lin(a2,d2,n(12,4,2))],Z)
            for l,h in ((a2,a2+.038),(d2-.031,d2)):
                m.grid(TINT,[[self.D(lerp(a,d,t),x*u2) for x in self.cross] for t in [l,h]],Z)
            m.grid(GLASS if self.hi else CRYSTAL,[[self.D(lerp(a,d,t),x*u2) for x in self.cross] for t in lin(a2+.038,d2-.031,n(13,4,2))],Z)
            if self.fine and j==3:
                for tt in lin(.21,.795,13):
                    m.sweep(HEAT,[corner(x,tt)+Z*.0014 for x in lin(-.93,.93,17)],.00082,3)
                p=corner(0,.123)+Z*.006
                m.sweep(STOP,[p-X*.179,p+X*.179],.012)
            if front and self.hi:self.washers()
        if self.truck:self.bed()
    def bed(self):
        m=self.shell
        c=(self.end+self.a)*.5
        span=self.a-self.end
        m.box(EDGE,(0,c,self.base+.299),(1.702,span,.139))
        for k in sides:
            m.box(CAB,(.839*k,c,.709),(.062,span,.64))
            m.box(EDGE,(.904*k,c,self.h+.009),(.165,span,.038),.011)
            if self.hi:m.sweep(STEEL,[V((.795*k,self.end+.021,.94)),V((.77*k,self.end+.017,1.484)),V((0,self.end+.017,1.484))],.032)
        m.box(EDGE,(0,self.a-.136,.75),(1.686,.084,.566))
        m.box(BODY,(0,self.end+.035,.705),(1.69,.082,.64))
        if self.hi:
            for x in lin(-.758,.758,15):m.box(CAB,(x,c,.512),(.045,span-.141,.032))

    def glasshouse(self):
        m=self.shell;n=self.count
        front,back=self.start,self.end
        split=front+min(1.56,(back-front)*(.732 if self.twoDoor else .475))
        if self.van:split=front+1.34
        if self.truck and not self.twoDoor:split=front+1.028
        self.B=split
        for k in sides:
            def at(y,f,d=0):return self.pane(k,y,f,d)
            if self.roadster:
                m.sweep(BODY,[at(y,1) for y in lin(front,self.peak,18)],.026)
                m.sweep(CAB,[at(y,0) for y in lin(front,back,24)],.026)
                continue
            if self.far:
                f2=back-.14
                for a,z in ((front,self.peak),(self.peak,self.rear),(self.rear,back)):
                    m.grid(TINT if not self.box or a<self.rear else BODY,[[at(y,f) for y in lin(a,z,3)] for f in (0,1)],k*X)
                continue
            # Pillars taper into the quarter panel. The arc of the trailing
            # edge varies independently from the length of the C pillar.
            cut=back-.105 if self.truck else back-(.256 if self.hatch else .351)
            if self.name in ('R8','Mazda','Huracan','Z370','Roadster','Carrera'):
                cut=back-(.541 if self.name!='Mazda' else .339)
            f0=front+.121
            mid=min(split,cut-.17)
            spans=[(front,f0,BODY)]
            if self.twoDoor:
                split=min(cut-.19,max(mid,self.peak+.453))
                if self.truck or cut-f0<1.388:spans.append((f0,cut,GLASS))
                elif self.super:spans.extend([(f0,split-.04,GLASS),(split-.04,split+.045,TINT),(split+.045,cut,GLASS)])
                else:spans.extend([(f0,split-.036,GLASS),(split-.036,split+.042,TINT),(split+.042,cut,GLASS)])
            else:
                spans.extend([(f0,mid-.044,GLASS),(mid-.044,mid+.061,TINT)])
                if self.box:spans.append((mid+.061,cut,BODY))
                elif self.hatch and cut-mid>1.26:
                    third=mid+.984
                    spans.extend([(mid+.061,third-.051,GLASS),(third-.051,third+.047,BODY if self.van else TINT),(third+.047,cut,GLASS)])
                else:spans.append((mid+.061,cut,GLASS))
            spans.append((cut,back,BODY))
            def lean(y,f):
                hinge=sat((y-front)/.54)*sat((back-y)/.55)
                return y-((.091 if self.name!='Ranger' else .029)*f*f+.033*(1-f)**3)*hinge
            for a,z,key in spans:
                if z<=a:raise ValueError('window order '+self.name+' '+str((a,z)))
                xs=lin(a,z,max(1,round((z-a)*n(12,4,3,8))))
                def band(material,start,stop,segments,columns):
                    m.grid(material,[[at(lean(y,f),f) for y in columns] for f in lin(start,stop,segments)],k*X)
                if key==GLASS:
                    shade=GLASS if self.hi else CRYSTAL
                    band(TINT,0,.088,1,xs)
                    band(BODY if self.name not in ('R8','Huracan') else AERO,.899,1,2,xs)
                    band(TINT,.837,.899,1,xs)
                    cols=[a+.022]+[x for x in xs if a+.027<x<z-.027]+[z-.022]
                    band(shade,.088,.837,n(6,2,1),cols)
                    for side in ([a,a+.022],[z-.022,z]):
                        band(TINT,.088,.837,n(6,2,1),side)
                    if self.hi:
                        for f in (.051,.869):
                            m.sweep(TINT,[at(lean(x,f),f,.0026) for x in xs],.0075,5)
                else:band(key,0,1,n(7,3,1),xs)
            trim=CHROME if self.name in ('Limo','Retro','Saloon','Taxi','Sportback','Ranger','M4','Mustang','Estate','Wagon') else CAB
            m.sweep(trim,[at(lean(y,.012),.012,.006) for y in lin(f0-.063,cut+.038,n(32,11,2))],.008,n(7,4,3))
            if self.hi and trim==CHROME:
                m.sweep(trim,[at(lean(y,.89),.89,.006) for y in lin(f0-.009,cut+.033,32)],.008,6)
        if self.hi and self.name not in ('Roadster','Ranger','Delivery','Retro'):
            y=self.rear-.083
            pos=self.D(y,0)
            if self.hatch and not self.van:
                m.sweep(LINE,[pos,pos+V((0,.128,.224))],[.009,.003],6,cap=True)
            elif not self.super:m.ellipse(BODY,pos+Z*.022,(.064,.165,.069),12,5,Q(X,.15))
        for k in sides:
            if not self.far and self.name in ('Tourer','Estate','Wagon','Trail','Ranger','Shuttle','Utility'):
                ys=lin(self.peak+.044,self.rear-.045,16)
                m.sweep(STEEL,[self.D(y,k*.842)+Z*(.08*sin(pi*i/15)+.01) for i,y in enumerate(ys)],.02,6)
        if self.name=='Taxi':
            center=self.D(self.mid,0)
            m.box(SIGN,center+Z*.089,(.54,.199,.157),.023)
            if self.far:return
            for k in sides:
                for j in range(7):
                    m.box(LINE,center+Z*.087+X*((j-3)*.061)+Y*(k*.1),(.036,.004,.056))
                for i,y in enumerate(lin(-.861,.861,20)):
                    for j in range(2):
                        pt=self.S(k,y,.589+j*.047,.012)
                        m.box(LINE if (i+j)%2 else SIGN,pt,(.007,.087,.047))
    def washers(self):
        y=lerp(self.start,self.peak,.085)
        for k in sides:
            start=-.824 if k<0 else -.025
            base=self.D(y,start)+Z*.014
            arm=self.part('WiperL' if k<0 else 'WiperR',base)
            # The pivot and the blade both sit on the glass, not the cowl.
            def top(t,h):return self.D(y+.016+h*t,start+.698*t)+Z*(.012+.004*(1-t))
            arm.spindle(STEEL,base,Z,[(-.017,.016),(.013,.016)],10,close=True)
            arm.sweep(CAB,[base,top(.06,.077),top(.41,.098),top(.677,.099)],[.008,.009,.007,.005],6)
            arm.sweep(LINE,[top(t,.099) for t in lin(.269,1.03,14)],(.009,.006),6,cap=True)
            if self.fine:arm.sweep(EDGE,[top(t,.099)+Z*.005 for t in lin(.334,1,11)],.003,5)
    def sideDetails(self):
        m=self.shell;n=self.count
        for k in sides:
            # The primary door joint clears the swept front tyre. Rear doors
            # follow the wheel opening rather than crossing the wheel well.
            foot=max(self.start+.03,-self.ax+self.R+.062)
            end=min(self.ax-.17,self.start+(1.56 if self.twoDoor else 1.19))
            if self.truck:end=min(self.end-.109,foot+1.047)
            if self.hi:
                for j,y in enumerate([foot,end]+([] if self.twoDoor else [min(self.end-.179,self.ax-.06)])):
                    bottom=self.base+.093
                    y0=min(self.ax-self.R-.047,y+(.11 if j==0 else -.042))
                    if j==2 and y0<end+.22:y0=end+.22
                    path=[self.S(k,y0, bottom,.002)]
                    for t in lin(0,1,17):
                        hinge=smooth((t-.53)/.47) if j==2 else smooth(t)
                        yp=lerp(y0,y,hinge)
                        z=lerp(bottom+.028,self.crown(yp),t)
                        path.append(self.S(k,yp,z,.003))
                    path.extend([self.wing(k,y,t)+X*k*.0026 for t in lin(0,1,5)])
                    m.sweep(LINE,path,.0032,4)
                    if not j:continue
                    pos=y-.138
                    z=self.crown(pos)-.041
                    x=self.xSide(pos,z)
                    if self.name not in ('Huracan','R8','Electric','Z370'):
                        m.ellipse(LINE,(k*(x+.003),pos,z),(.017,.188,.051),12,5)
                        m.sweep(CHROME if self.civil and self.name!='Coupe' else BODY,[V((k*(x+d),pos+t,z)) for t,d in [(-.091,.001),(-.062,.027),(.055,.028),(.083,.024),(.096,.004)]],(.011,.014),8,cap=True,axis=Z)
                        m.box(STEEL,(k*(x+.039),pos+.064,z),(.003,.009,.013))
                    else:m.sweep(TINT,[self.S(k,pos+t,z+.16*t,.006) for t in [-.078,.076]],.009,5,cap=True)
                y2=end-.037 if self.twoDoor else self.ax-self.R-.093
                m.sweep(LINE,[self.S(k,y,self.base+.095,.003) for y in lin(foot+.132,y2,23)],.0031,4)
                for sy in (() if self.name=='Huracan' else sides):
                    y=(self.ax+.11)*sy
                    m.sweep(LINE,[self.wing(k,y,t)+Z*.0027 for t in unit(7)]+[self.D(y+t*sy*.08,k*(1-.12*t))+Z*.0027 for t in unit(4)[1:]],.0027,4)
                if k==1:
                    pos=self.ax+.18 if not self.tall else self.ax-.538
                    z=self.crown(pos)-.077
                    if z>self.under(pos)+.098:
                        m.sweep(LINE,[self.S(k,pos+.084*cos(t),z+.08*sin(t),.005) for t in lin(0,tau,26)[:-1]],.0028,4,True)
                if self.civil and self.tall:
                    m.sweep(CAB,[self.S(k,y,self.base+.116,.006) for y in lin(foot,self.ax-self.R,23)],.025,6)
                if self.van:
                    m.sweep(EDGE,[self.S(k,y,.805,.006) for y in lin(.312,self.a-.34,16)],.018,5)
                # Joint line along the rolled edge of the bonnet.
                if self.name!='Huracan' and self.start>-.16-self.a+.18:
                    pts=[self.D(y,k*(.806+.032*t))+.003*Z for t,y in zip(unit(18),lin(-self.a+.039,self.start,18))]
                    m.sweep(LINE,pts,.003,4)
                if self.name in ('GR86','M4','Mustang','Charger','WRX','Civic','Z370','Mazda'):
                    y=-self.ax+self.R+.094;z=self.crown(y)-.087
                    m.sweep(VENTS,[self.S(k,y+t,z+.217*t,.007) for t in (-.085,0,.104)],[(.012,.013),(.013,.023),(.004,.004)],6,axis=Z,cap=True)
                    m.sweep(CHROME,[self.S(k,y+t,z+.217*t+.013,.021) for t in [-.09,.067]],.003,5)
            if not self.far:
                anchor=self.pane(k,self.start+.293,.159)
                pos=anchor+V((.198*k,.045,.042 if self.tall else .056))
                if self.name=='Huracan':pos=V((1.003*k,anchor.y+.177,anchor.z+.051))
                mirror=self.part('MirrorL' if k>0 else 'MirrorR',anchor)
                size=V((.238,.155,.128)) if not self.tall else V((.253,.163,.218))
                if self.name=='Huracan':size=V((.23,.153,.099))
                tilt=Q(Z,-.219*k)
                mirror.sweep(CAB,[anchor-X*k*.048,anchor+X*k*.065,pos-X*k*.079],[.026,.02,.026],n(10,5,4),cap=True)
                mirror.ellipse(CAB,pos,size,n(18,7,4),n(8,4,3),tilt)
                mirror.ellipse(BODY if self.name not in ('R8','M4','Ranger','Delivery') else AERO,pos+V((0,-.013,.012)),(size.x*1.024,size.y*.891,size.z*.902),n(16,8,4),n(8,4,3),tilt)
                if self.hi:
                    mirror.ellipse(MIRROR,pos+tilt@(Y*.059),(size.x*.859,.04,size.z*.809),20,6,tilt)
                    mirror.screen(REARVIEW,pos+tilt@(Y*.079),size.x*.69,size.z*.569,tilt)
                    mirror.sweep(WHITE,[pos+tilt@V((k*cos(a)*size.x*.511,sin(a)*size.y*.538,.004)) for a in lin(-1.46,-.18,11)],.0048,5)
            if self.name=='R8':
                y0=.32 if self.name=='R8' else .094
                pts=[(y0,.236),(.94,.224),(.976,.65),(.528,.783),(.278,.473)] if self.name=='R8' else [(-.574,.193),(.833,.209),(.921,.568),(.748,.539),(.512,.335)]
                path=[self.S(k,y,z,.018) for y,z in pts]
                m.cap(VENTS,path,X*k)
                m.sweep(CARBON,path,.018,5,True)
                if self.name=='R8':
                    p=[self.pane(k,y,f,.014) for y,f in [(.372,.95),(.917,.089),(1.19,.013),(.681,.821)]]
                    m.cap(CARBON,p,X*k)
                if self.hi:
                    for j in range(7):
                        t=j/7
                        m.sweep(EDGE,[self.S(k,y,.253+t*.202,.036) for y in [.555+.182*t,.894]],.007,4)
        if self.name in ('Civic','WRX','Z370','GR86','Charger','Huracan','Mazda','Mustang','M4') or self.hatch and not self.van:
            wing=self.name in ('Civic','WRX')
            sy=self.rear-.007 if self.hatch else self.a-.169
            center=self.D(sy,0)
            high=.218 if wing else .044
            if self.hatch:high=.012
            elif not wing:high=.011
            y=center.y+(.117 if self.hatch else 0)
            z=center.z+high
            p=self.part('Airfoil',(0,y,z))
            for k in sides:
                if wing:
                    p.box(CARBON,(k*.596,y-.024,z-.114),(.026,.105,.253),.007,Q(X,-.29))
                    p.box(AERO,(k*.77,y,z),(.023,.285,.115),.01)
            span=self.w*(.751 if self.hatch else .788)
            if not wing and not self.hatch:
                for k in sides:
                    p.box(CARBON,(k*.446,y-.019,z-.021),(.057,.086,.059),.008)
            p.grid(CARBON if self.name in ('M4','Civic','Huracan') else BODY,[[V((x*span,y+t+.042*(1-x*x),z-abs(x)**2*.043+h)) for t,h in [(-.116,-.031),(-.109,-.012),(.043,.006),(.104,.023),(.109,.003),(-.041,-.018)]] for x in lin(-1,1,n(22,9,4))],loop=True,flip=True)
        if self.name in ('WRX','Charger','Mustang','Civic') and not self.far:
            for k in (sides if self.name in ('Mustang','Huracan') else [0]):
                sy=lerp(-self.a,self.start,.463)
                w=.112 if k else .352
                size=.055 if not k else .023
                x=k*.435
                m.grid(BODY if self.name!='Huracan' else AERO,[[self.D(sy+dy,x+u*w)+Z*(.004+size*(1-max(0,(dy-.036)/.31))*(1-u**4)) for u in lin(-1,1,12)] for dy in lin(0,.343,8)],Z)
                m.grid(VENTS,[[self.D(sy,x+u*w)+Z*(.005+size*f*(1-u**4)) for u in lin(-1,1,12)] for f in (0,1)],-Y)
        if self.super:
            for y in lin(self.rear+.164,self.end-.12,8):
                m.grid(CARBON,[[self.D(y+t,u)+Z*(.009+.36*t) for u in lin(-.714,.714,n(13,6,3))] for t in [0,.072]],Z)

    def facework(self):
        m=self.shell;n=self.count
        for k in sides:
            def F(x,h,d=.011):
                return self.surf(k,x,h,d)
            def line(mat,pts,r=.008,d=.021,rounds=5):
                m.sweep(mat,[F(x,h,d) for x,h in pts],r,n(rounds,4,3),cap=False)
            def panel(mat,data,d=.011,roundness=.16,edge=None,rad=.008):
                corners=bevel(data,roundness,n(4,2,1)) if roundness else [V(pt) for pt in data]
                boundary=[F(x,h,d) for x,h in corners]
                centre=sum(corners,V((0,0)))/len(corners)
                # Keep large openings flush against a continuously curving bumper.
                subdiv=max(2,round((max(t.x for t in corners)-min(t.x for t in corners))*n(16,7,3,10)))
                pts=[]
                for a,p in zip(corners[-1:]+corners[:-1],corners):
                    steps=max(1,int((p-a).length*n(11,5,1)))
                    pts.extend([lerp(a,p,t) for t in unit(steps)[:-1]])
                rings=[[F(*lerp(centre,p,t),d) for p in pts] for t in lin(1.0/subdiv,1,subdiv)]
                m.cap(mat,rings[0],Y*k)
                if subdiv>1:
                    m.grid(mat,rings,loop=True,flip=direction([V((p.x,0,p.y)) for p in pts]).y*k>0)
                if edge is not None and not self.far:
                    m.sweep(edge,[F(x,h,d+.002) for x,h in pts],rad,n(6,4,3),True)
            def mirrored(coords,s):return [(x*s,z) for x,z in coords]
            def opening(corners,edge=EDGE,d=.012,bars=6,bright=False,rounded=.164,vertical=False,thick=.008):
                panel(GRILL,corners,d,rounded,edge,thick)
                if not self.hi:return
                inside=bevel(corners,rounded,3) if rounded else corners
                def xy(t):return V((t[1],t[0])) if vertical else V(t)
                ps=list(map(xy,inside))
                lo=min(p.y for p in ps);hi=max(p.y for p in ps)
                for h in lin(lo,hi,bars+1)[1:-1]:
                    hits=[]
                    for i,p in enumerate(ps):
                        a=ps[i-1]
                        if max(a.y,p.y)<=h or min(a.y,p.y)>h:continue
                        hits.append(lerp(a.x,p.x,(h-a.y)/(p.y-a.y)))
                    if len(hits)>1:
                        hits.sort()
                        for j in range(0,len(hits)-1,2):
                            left,right=hits[j:j+2]
                            line(SATIN if bright else EDGE,[xy((x,h)) for x in lin(left,right,int((right-left)*18)+2)],.0054 if bright else .0044,d+.005,4)
            if k<0 and self.name=='Huracan':
                self.prow()
                continue
            if k<0:
                # Upper radiator surround and lower air dam. Ratios are measured
                # between the return lip and the shoulder of this particular body.
                g=self.grille
                if g in ('bar','gti','type','retro','truck','van','lux','jeep'):
                    if g=='jeep':
                        for j in range(-3,4):
                            x=j*.128
                            opening([(x-.042,.395),(x+.042,.395),(x+.042,.94),(x-.042,.94)],SATIN,bars=3,rounded=.388)
                    elif g=='truck':
                        opening([(-.57,.436),(.57,.436),(.527,.952),(-.527,.952)],CHROME,bars=5,bright=True,thick=.019)
                    elif g=='retro':
                        opening([(-.908,.517),(.908,.517),(.94,.93),(-.94,.93)],CHROME,bars=7,bright=True)
                    elif g=='lux':
                        opening([(-.414,.476),(.414,.476),(.556,.953),(-.556,.953)],CHROME,bars=6,bright=True)
                    elif g=='van':
                        opening([(-.47,.445),(.47,.445),(.585,.933),(-.585,.933)],STEEL,bars=5,bright=True)
                    else:
                        opening([(-.55,.598),(.55,.598),(.72,.975),(-.72,.975)],TINT if g!='gti' else LENS,bars=5)
                        if g=='type':
                            panel(CARBON,[(-.891,1),(.891,1),(.71,.869),(.27,.846),(0,.712),(-.27,.846),(-.71,.869)],.024)
                    if g=='retro':
                        line(CHROME,[(x,.386) for x in self.cross],.031,.031)
                    opening([(-.582,.086),(.582,.086),(.454,.431),(-.454,.431)],AERO,bars=7,rounded=.09)
                elif g=='kidney':
                    for s in sides:
                        opening(mirrored([(.044,.062),(.314,.106),(.406,.568),(.362,1.033),(.039,1.052)],s),TINT,bars=9,bright=True,rounded=.19,thick=.017)
                elif g=='shield':
                    opening([(-.576,.214),(-.553,.691),(-.423,.943),(.423,.943),(.553,.691),(.576,.214),(.41,.083),(-.41,.083)],STEEL,bars=11,thick=.016,rounded=.062)
                elif g=='rally':
                    opening([(-.488,.814),(-.383,.949),(.383,.949),(.488,.814),(.369,.526),(-.369,.526)],TINT,bars=6,thick=.011)
                    opening([(-.57,.079),(.57,.079),(.462,.374),(-.462,.374)],CARBON,bars=6)
                elif g=='pony':
                    opening([(-.582,.865),(-.466,.998),(.466,.998),(.582,.865),(.362,.464),(-.362,.464)],TINT,bars=8,thick=.014)
                    opening([(-.487,.047),(.487,.047),(.358,.344),(-.358,.344)],AERO,bars=4)
                elif g=='smile':
                    opening([(-.642,.469),(-.404,.696),(.404,.696),(.642,.469),(.511,.067),(-.511,.067)],AERO,bars=7,rounded=.257)
                elif g=='blade':
                    opening([(-.566,.08),(.566,.08),(.242,.499),(-.242,.499)],CARBON,bars=6,rounded=.028)
                elif g in ('smooth','twin'):
                    opening([(-.628,.107),(.628,.107),(.413,.396),(-.413,.396)],CARBON,bars=5)
                    if g=='smooth':panel(TINT,[(-.851,.794),(.851,.794),(.788,.885),(-.788,.885)],.012)
                else:
                    opening([(-.607,.148),(-.407,.719),(.407,.719),(.607,.148),(.542,.067),(-.542,.067)],AERO,bars=9,rounded=.122)
                for s in sides:
                    if g=='blade':
                        coords=[(.333,.632),(.931,.605),(.988,.092),(.713,.069)]
                    elif g=='kidney':
                        coords=[(.395,.116),(.595,.439),(.942,.531),(.904,.084)]
                    elif g=='retro':coords=[(.672,.133),(.923,.133),(.904,.266),(.632,.266)]
                    elif g in ('shield','twin','type','shark'):
                        coords=[(.603,.108),(.642,.576),(.962,.62),(.899,.053)]
                    else:coords=[(.611,.098),(.692,.456),(.942,.497),(.931,.105)]
                    opening(mirrored(coords,s),AERO,d=.014,rounded=.063 if self.super else .209,bars=4,thick=.012)
                    if g in ('rally','jeep','truck','bar','smile','van','lux') and not self.far:
                        p=F(.812*s,.283,.026)
                        m.spindle(TINT,p,-Y,[(-.012,.047),(.009,.047)],n(18,8,4),close=True)
                        m.spindle(FOG,p,-Y,[(.006,.031),(.011,.031)],n(18,8,4),close=True)
                    if self.name in ('WRX','Civic','Huracan','M4','R8'):
                        line(AERO,mirrored([(.584,.091),(.807,.079),(.952,.048),(.969,.221)],s),.016,.036)
                if self.hi and g not in ('kidney','shield','blade','smooth'):
                    p=F(0,.832,.024)
                    # Enamel shield, inset bars, no baked plate or brand texture.
                    m.spindle(SATIN,p,-Y,[(-.006,.041),(.006,.043)],24,close=True)
                    m.spindle(TINT,p,-Y,[(.006,.035),(.008,.035)],20,close=True)
                    line(CHROME,[(-.023,.845),(0,.809),(.023,.858)],.0046,.035)
                self.headlights(F,line,panel,mirrored)
            else:
                if self.tail in ('race','bars','targa','chevron','pixel','razor','lance','z'):
                    panel(TINT,[(-.979,.944),(.979,.944),(.925,.679),(.776,.634),(-.776,.634),(-.925,.679)],.009,.158)
                if self.name in ('R8','Huracan','Carrera'):
                    opening([(-.949,.572),(.949,.572),(.878,.187),(-.878,.187)],CARBON,d=.011,bars=8,rounded=.097,vertical=self.name=='Carrera')
                panel(CARBON if self.super else AERO,[(-.881,.291),(-.492,.322),(0,.289),(.492,.322),(.881,.291),(.902,.073),(.419,-.016),(-.419,-.016),(-.892,.073)],.016,.153)
                for s in sides:
                    if not self.far:
                        line(LENS,mirrored([(.661,.359),(.883,.385)],s),.012,.022)
                        if self.fine:
                            for x in [.18,.323,.461]:
                                m.box(AERO,F(s*x,.066,.019)-Y*(.0717 if self.name=='Huracan' else 0),(.019,.221,.118),.004,Q(X,.132))
                            for x in [.541,.802]:
                                m.spindle(EDGE,F(s*x,.434,.005),Y,[(0,.012),(.004,.012)],12,close=True)
                    if self.name!='Electric' and (s<0 or not self.civil):
                        self.exhaust(s)
                self.taillamps(F,line,panel,mirrored)
                if self.hi:
                    p=F(0,.884,.026)
                    m.spindle(SATIN,p,Y,[(-.007,.033),(.001,.038)],16,close=True)
                    m.spindle(LINE,p,Y,[(.001,.029),(.003,.031)],16,close=True)
                    line(CHROME,[(-.019,.895),(0,.869),(.018,.897)],.004,.034)
                    if self.truck:
                        m.box(GRILL,(0,self.a+.001,self.boot-.135),(.273,.032,.075),.015)
                    else:
                        line(LINE,[(x,.329+.266*abs(x)**7) for x in lin(-.69,.69,29)],.003,.008)
            # Rolled undertray. The front splitters use a separate finish option.
            m.grid(AERO,[[F(x,sy,d)+Z*z for sy,d,z in [(.146,.002,0),(.059,.043,0),(.026,.054,0),(.009,.052,-.011),(.006,-.074,-.018)]] for x in self.cross],Z,flat=True)
            if self.far:continue
            if self.civil:
                h=.417 if k>0 else .363
                m.box(TINT,(0,k*(self.a+.021),h),(.462,.038,.128))
                m.box(PLATE,(0,k*(self.a+.038),h),(.431,.009,.099))
                if self.hi:
                    for x in lin(-.147,.163,7):m.box(EDGE,(x,k*(self.a+.044),h),(.027,.003,.051))
            elif self.hi:
                h=self.plateRear if k>0 else self.plateFront
                # Flat 484 by 139 mm rubber mounting patch. Four inset points are
                # looked up by PlateSeat in Unity when the bumper is deformed.
                p=V((0,k*(self.a+self.plateZ-.006),h))
                m.box(TINT,p-Y*k*.036,(.484,.072,.139),.008)
                for s in sides:
                    m.box(STEEL,p+X*.236*s-Y*k*.003,(.011,.009,.037))

    def headlights(self,F,line,panel,mirrored):
        m=self.shell;n=self.count;kind=self.light
        # Projector barrels, smoked backing, lit conductors and separate indicators.
        for s in sides:
            def led(points,r=.008,key=LAMP,d=.038):
                line(key,mirrored(points,s),r,d)
            swept=kind in ('y','oval','gem','crescent','boomerang')
            if swept:
                if kind=='oval':
                    path=[(.815+.137*cos(t),.39+.279*sin(t)) for t in lin(0,tau,n(36,14,7))[:-1]]
                elif kind=='y':
                    path=[(.372,.055),(.721,.362),(.963,.661),(.961,.243),(.822,.059)]
                elif kind=='boomerang':
                    path=[(.438,.031),(.538,.177),(.824,.276),(.912,.779),(.976,.578),(.931,.063)]
                elif kind=='gem':
                    path=[(.378,.012),(.448,.132),(.637,.274),(.967,.459),(.878,.092),(.676,-.011)]
                else:
                    path=[(.461,.041),(.596,.282),(.841,.446),(.954,.442),(.908,.079),(.739,-.018)]
                def cap(x,t,z=.016):
                    y=-self.a+t
                    p=self.D(y,min(1,x)*s)
                    return p+Z*z
                edges=path if kind=='oval' else bevel(path,.123,n(4,2,1))
                centre=sum(map(V,edges),V((0,0)))/len(edges)
                points=[cap(x,t) for x,t in edges]
                # Integrate the reflector surfaces into the fender curvature.
                bands=[[cap(*lerp(centre,V(pt),u)) for pt in edges] for u in lin(.075,1,n(7,3,1))]
                m.grid(CRYSTAL if kind=='oval' else TINT,bands,loop=True,flip=direction(points).z>0)
                m.cap(GRILL,bands[0],Z)
                if not self.far:m.sweep(CHROME if kind=='oval' else EDGE,points,.008,5,True)
                if kind=='oval':
                    m.sweep(LAMP,[cap(*lerp(centre,V(pt),.854),.034) for pt in path],.009,6,True)
                    for u in sides:
                        for k in sides:
                            m.ellipse(LAMP,cap(.814+u*.049,.39+k*.119,.025),(.038,.053,.023),8,4)
                    if self.hi:
                        m.ellipse(TINT,cap(.815,.39,.029),(.118,.163,.038),20)
                        m.ellipse(FOG,cap(.815,.39,.043),(.08,.134,.022),15)
                    continue
                if kind=='y':
                    for path in [[(.56,.112),(.77,.167),(.924,.492)],[(.73,.152),(.91,.157)],[(.68,.276),(.764,.272),(.922,.568)]]:
                        m.sweep(LAMP,[cap(x,t,.034) for x,t in path],.009,n(6,4,3))
                else:
                    sidepath=[(.513,.064),(.739,.033),(.871,.122),(.937,.38)] if kind!='boomerang' else [(.557,.074),(.879,.104),(.912,.535)]
                    m.sweep(LAMP,[cap(x,t,.031) for x,t in sidepath],.009,n(6,4,3))
                    if self.hi:
                        axis=V((s*.132,-.709,.69))
                        p=cap(.701,.164,.023)
                        m.spindle(GRILL,p,axis,[(-.045,.056),(.015,.06)],22,close=True)
                        m.spindle(CHROME,p,axis,[(.013,.051),(.022,.054),(.024,.045)],22)
                        m.ellipse(LAMP,p+axis*.019,(.076,.077,.064),15,6)
                if self.hi:m.sweep(AMBER,[cap(.878,t,.011) for t in [.267,.293]],.0037,4)
                continue
            paths={
                'eye':[(.461,.953),(.963,1.031),(.93,.654),(.803,.603),(.512,.596)],
                'gti':[(.422,.946),(.961,1.055),(.911,.674),(.586,.584),(.452,.652)],
                'saber':[(.369,.787),(.959,1.081),(.924,.721),(.579,.633)],
                'hook':[(.396,.904),(.953,1.024),(.911,.673),(.552,.559),(.618,.716)],
                'slit':[(.52,.957),(.969,.984),(.911,.668),(.634,.61)],
                'claw':[(.363,.934),(.69,1.009),(.958,1.029),(.901,.745),(.512,.647),(.413,.681)],
                'wedge':[(.53,.971),(.921,1.082),(.944,.707),(.665,.632)],
                'van':[(.472,.927),(.92,1.044),(.921,.613),(.561,.574)],
                'truck':[(.572,.961),(.938,.958),(.941,.444),(.597,.471)],
                'round':[(.524,.962),(.912,.963),(.929,.481),(.543,.482)]
            }
            mask=paths[kind]
            panel(TINT,mirrored(mask,s),.025,.182 if kind in ('eye','gti','truck') else .076,STEEL,.0065)
            sizes=[(.788,.78,.047)]
            if kind in ('eye','gti'):sizes=[(.642,.773,.05),(.817,.795,.053)]
            if kind=='round':sizes=[(.72,.728,.124)]
            if kind=='truck':sizes=[(.699,.805,.066),(.817,.571,.049)]
            if kind=='slit':sizes=[(.817,.811,.057)]
            if kind=='saber':sizes=[(.714,.797,.029)]
            if kind=='hook':sizes=[(.812,.822,.051)]
            if kind=='claw':sizes=[(.538,.815,.044),(.763,.86,.047)]
            if kind=='wedge':sizes=[(.794,.891,.038)]
            for x,t,rad in sizes:
                # Wrap the outer lens around the shoulder. The optical axis
                # points forward, the metal mounting ring follows the panel.
                axis=V((s*(.26+(x-.63)*1.92),-1,.046)).normalized()
                p=F(x*s,t,.039)
                if not self.far:
                    m.spindle(CHROME,p,axis,[(-.021,rad),(.001,rad),(.009,rad*.896),(.005,rad*.786)],n(26,10,6))
                    m.spindle(GRILL,p,axis,[(-.014,rad*.854),(.003,rad*.854)],n(23,9,6),close=True)
                    if self.fine:m.spindle(CRYSTAL,p,axis,[(.004,rad*.67),(.009,rad*.62)],20,close=True)
                m.ellipse(LAMP,p+axis*.008,(rad*.991,rad*.557,rad*1.045),n(15,8,5),n(6,4,3))
                if self.hi and (kind in ('round','eye','claw') or x>.72):
                    m.spindle(FOG,p,axis,[(.008,rad*.83),(.013,rad*.808),(.013,rad*.756),(.008,rad*.738)],n(28,9,6))
            if kind=='eye':led([(.852,.671),(.565,.654),(.511,.711),(.507,.862),(.554,.906),(.929,.964)],.009)
            elif kind=='gti':
                led([(.569,.689),(.633,.642),(.72,.679),(.73,.775),(.776,.693),(.886,.73),(.914,.901)])
                led([(.015,.915),(.563,.927),(.911,.989)],.007,LENS)
            elif kind=='saber':
                led([(.472,.796),(.723,.937),(.935,1.041)],.009)
                if not self.far:
                    for j in range(5):led([(.577+.061*j,.712+j*.011),(.627+.061*j,.823+j*.028)],.005)
            elif kind=='hook':led([(.58,.876),(.921,.957),(.887,.704),(.631,.653)],.01)
            elif kind=='slit':
                for x in [.577,.643,.707]:led([(x,.918),(x+.057,.698)],.011)
            elif kind=='claw':
                for x in [.449,.671]:led([(x,.807),(x+.043,.693),(x+.149,.73),(x+.186,.858)],.008)
            elif kind=='wedge':led([(.591,.897),(.662,.714),(.805,.769),(.914,.981)],.011)
            elif kind in ('van','truck'):led([(.597,.889),(.895,.912),(.893,.585),(.648,.584)],.011)
            if self.hi:led([(.92,.767),(.933,.905)],.006,AMBER)
    def taillamps(self,F,line,panel,mirrored):
        m=self.shell;n=self.count;t=self.tail
        if t=='race':
            pts=bevel([(-.932,.934),(.932,.934),(.876,.681),(.404,.688),(.271,.753),(-.271,.753),(-.404,.688),(-.876,.681)],.197,3)
            m.sweep(TAIL,[F(x,z,.026) for x,z in pts],.013,6,True)
        if t in ('targa','lance','pixel'):
            line(TAIL,[(u,.824+.032*u*u) for u in self.cross],.01,.026)
        for s in sides:
            def strip(pts,d=.029,r=.012,key=TAIL):
                line(key,mirrored(pts,s),r,d)
            if t in ('box','hook','arch','pickup','pillar','circle'):
                mask=[(.364,.964),(.945,1.033),(.933,.631),(.472,.696)] if t!='circle' else [(.453,.811),(.638,.974),(.958,.932),(.758,.673),(.603,.649)]
                if t in ('pickup','pillar'):mask=[(.747,.981),(.962,.961),(.942,.45),(.742,.412)]
                panel(LENS,mirrored(mask,s),.016,.184,EDGE,.006)
            if t=='bars':
                for j in range(3):
                    x=.451+j*.164
                    strip([(x+.056,.929),(x,.801),(x+.019,.665)],.024,.052,LENS)
                    strip([(x+.058,.925),(x,.801),(x+.019,.678)],.069,.028)
            elif t=='chevron':
                for j in range(3):
                    x=.473+j*.139
                    strip([(x,.905),(x+.104,.786),(x,.708)],.026,.017)
                    strip([(x-.06,.781),(x+.104,.786)],.025,.009,STOP)
            elif t=='pixel':
                strip([(.431,.892),(.875,.951),(.919,.932),(.791,.742),(.552,.735)],r=.014)
                for x in lin(.552,.829,n(9,4,2)):strip([(x,.877),(x-.057,.788)],r=.008,key=STOP)
            elif t=='circle':
                p=F(s*.678,.815,.012)
                axis=V((s*.334,1,.02)).normalized()
                m.spindle(GRILL,p,axis,[(0,.111),(.024,.106)],n(28,12,6),close=True)
                m.spindle(TAIL,p,axis,[(.019,.099),(.033,.089),(.034,.075),(.024,.069)],n(33,12,7))
                if not self.far:m.spindle(STOP,p,axis,[(.026,.047),(.034,.047)],n(22,9,5),close=True)
                strip([(.799,.831),(.913,.888)],.036,.009)
            elif t in ('razor','targa','lance','z'):
                strip([(.327,.84),(.528,.897),(.906,.939),(.857,.802),(.628,.733),(.512,.728)],r=.014)
                if t=='z':strip([(.616,.754),(.808,.653),(.93,.701)],r=.018)
                if t=='lance':strip([(.416,.806),(.597,.771),(.811,.83)],r=.009,key=STOP)
                if t=='targa':
                    for x in lin(.52,.866,7):strip([(x,.768),(x+.016,.836)],r=.007,key=STOP)
            elif t=='race':
                if not self.far:
                    for x in lin(.529,.822,n(9,5,2)):strip([(x,.728),(x+.008,.876)],r=.006,key=STOP)
            elif t=='hook':
                strip([(.438,.906),(.881,.955),(.924,.787),(.678,.652),(.623,.715)],r=.019)
            elif t in ('pickup','pillar'):
                strip([(.781,.465),(.786,.911),(.913,.915),(.918,.508)],r=.021)
                strip([(.82,.606),(.882,.606)],r=.017,key=WHITE)
                if t=='pillar' and not self.far:
                    top=self.D(self.end-.098,.981*s)
                    path=[top,self.D(self.rear+.042,.978*s)]
                    m.sweep(LENS,path,.037,6)
                    m.sweep(TAIL,[p+.033*Y for p in path],.014,6)
            else:
                strip([(.419,.891),(.865,.947),(.929,.794),(.792,.706),(.528,.727)],r=.016)
                if t=='box':strip([(.622,.853),(.717,.776),(.747,.865),(.868,.812)],r=.013,key=STOP)
            if self.hi and t not in ('pickup','pillar'):
                strip([(.472,.689),(.563,.689)],.024,.006,WHITE)
                strip([(.837,.934),(.917,.949)],.036,.007,AMBER)
    def shoulderPanels(self):
        if self.far:return
        m=self.shell;n=self.count
        # Wrap the optics around the sides of the rear fenders and build up the
        # returns, shadow lines and the stamped edge between lid and bumper.
        for k in sides:
            rear=self.a
            for s in sides:
                def side(d,h,push=.004):
                    y=s*(self.a-d)
                    return self.S(k,y,lerp(self.base,self.crown(y),h),push)
                lower=.42 if self.tall else .45 if s<0 else .368
                length=min(.494,self.a-self.ax-.098)
                dmax=min(length,.338 if s<0 else .375)
                if self.hi:
                    sideLine=[]
                    for t in lin(0,length,23):
                        h=lower+.061*smooth(t/length)
                        y=s*(self.a-t)
                        if self.under(y)>=lerp(self.base,self.crown(y),h):break
                        sideLine.append(side(t,h))
                    if len(sideLine)>1:m.sweep(LINE,sideLine,.0024,4)
                if s<0 and self.light not in ('eye','truck','gti','van','round','hook','claw'):
                    if self.hi:m.sweep(AMBER,[side(t,.649+.23*t,.009) for t in lin(.154,.274,11)],.007,5)
                    continue
                low=.711 if s<0 else .669
                hi=.899 if s<0 else .925
                # Blend into the wrapped face. Keep the leading tip below the rolled edge.
                rows=[]
                dmax*=1.17 if s>0 and self.name not in ('Pickup','Limo','Ranger') else .91
                for t in lin(0,1,n(17,6,3)):
                    f=1-t**1.84
                    l=lerp(.909,low,f)
                    u=lerp(.923,hi,f)
                    rows.append([side(t*dmax,lerp(l,u,z),.006)+k*X*.003 for z in unit(4)])
                lineKey=LENS if s>0 else TINT
                m.grid(lineKey,rows,k*X)
                m.grid(lineKey,[[self.surf(s,k*v,lerp(low,hi,z),.018) for z in unit(4)] for v in lin(.894,1,6)]+[rows[0]],k*X+s*Y)
                lamp=TAIL if s>0 else AMBER
                m.sweep(lamp,[row[2]+X*(k*.003) for row in rows[:-1]],.008 if s>0 else .006,n(5,4,3))
                if self.hi:m.sweep(EDGE,[row[0] for row in rows],.004,4)
            if self.tall:
                m.sweep(EDGE,[self.S(k,y,self.base+.061,.012) for y in lin(-self.ax+self.R+.008,self.ax-self.R-.008,21)],.041,6)
            if self.hi:
                a=-self.ax+self.R+.052;z=self.ax-self.R-.067
                for h in (.19,.682):
                    m.sweep(BODY,[self.S(k,y,lerp(self.base,self.crown(y),h+.126*t),.004) for y,t in zip(lin(a,z,24),unit(24))],.004 if h>.4 else .006,5)
                m.sweep(BODY,[self.S(k,y,lerp(self.base,self.crown(y),.159),.008) for y in lin(a,z,12)],.009,5)
        if self.hi:
            for s in sides:
                level=.48 if s<0 else .354
                for k in sides:
                    m.sweep(LINE,[self.surf(s,k*x,level+.058*(1-x),.003) for x in lin(.477,.995,16)],.003,4)
                path=[self.D((self.a-.044)*s,x)+Z*.002 for x in lin(-.788,.788,26)]
                m.sweep(LINE,path,.0031,4)
            if self.name in ('R8','Huracan','M4','Mazda','Charger','GR86','Civic'):
                # Deep black honeycomb behind the air dam.
                for j in range(4):
                    for i in range(23):
                        x=(i-11)*.034+.017*(j%2)
                        z=.144+j*.053
                        pts=[self.surf(-1,x+.019*cos(t),z+.032*sin(t),.022) for t in lin(0,tau,6)[:-1]]
                        m.sweep(EDGE,pts,.0019,3,True)
    def pipes(self):
        # x,z positions shared with Unity's moving outlets.
        if self.name=='Civic':return [(.114,.232,.045),(.036,.237,.029)]
        if self.name=='Huracan':return [(.406,.47,.073)]
        if self.name in ('Charger','M4','Mustang','WRX','R8'):
            return [(.609,.239,.059),(.742,.24,.061)]
        if self.name=='Carrera':return [(.479,.231,.057),(.608,.231,.057)]
        a=.278 if self.tall else .238
        return [(.627,a,.051 if self.civil else .069)]
    def mouth(self,x,h,rad):
        depth=self.bc*(.41*x*x+.59*x**5)
        return (x,max(h,self.base+.043),-(self.a+.002-depth*.64+.017),rad*.88)
    def exhaust(self,s):
        m=self.shell;n=self.count
        for x,h,rad in self.pipes():
            _,height,z,_=self.mouth(x,h,rad)
            p=V((s*x,-z-.017,height))
            m.spindle(TREAD,p,Y,[(-.176,rad),(-.007,rad*1.04),(.009,rad*.938)],n(21,10,6),close=True)
            if self.far:continue
            m.spindle(CHROME,p,Y,[(-.081,rad*1.092),(.014,rad*1.06),(.022,rad),(.019,rad*.873),(.005,rad*.859)],n(29,12,6))
            if self.hi:m.spindle(LINE,p,Y,[(.01,rad*.86),(.016,rad*.86)],24,close=True)

    def rolling(self):
        n=self.count
        for k in sides:
            for s in sides:
                front=s<0
                track=self.track if self.name!='Huracan' or not front else .817
                hub=V((track*k,s*self.ax,self.r))
                key=('F' if front else 'R')+('L' if k>0 else 'R')
                w=self.part('Wheel'+key,hub)
                axis=X*k
                h=(.245 if self.name=='Huracan' and front else self.tw)*.5;rm=self.rm
                res=n(64,19,10,32)
                def lathe(col,section,steps=res,cap=False,flat=False):
                    w.spindle(col,hub,axis,section,steps,close=cap,flat=flat)
                def R(t):return V((0,sin(t),cos(t)))
                def pt(t,r,x):return hub+R(t)*r+axis*x
                if self.far:
                    lathe(TREAD,[(-h,self.r),(h,self.r)],res,True)
                    lathe(STEEL,[(h,rm),(h+.002,rm)],res,True)
                    continue
                # Crown, circumferential drainage channels, shoulder grooves and
                # a rolled sidewall with a separate rim protector.
                r=self.r
                steps=[(-h,rm-.011),(-h*1.031,rm+.026),(-h*.96,r-.022),(-h*.862,r-.009),(-h*.72,r-.002)]
                if self.fine:
                    for j in (-.56,-.19,.19,.56):
                        steps.extend([((j-.061)*h,r),((j-.046)*h,r-.007),((j+.046)*h,r-.007),((j+.061)*h,r)])
                lathe(TREAD,steps+[(h*.72,r-.002),(h*.852,r-.008),(h*.923,r-.018)])
                lathe(TYRE,[(h*.923,r-.018),(h*.986,r-.033),(h*1.042,(r+rm)*.5),(h*1.024,rm+.013),(h*1.04,rm+.007),(h,rm-.004)])
                lathe(GRILL,[(-h*.71,rm-.008),(-h*.7,rm)],res,True)
                lathe(RIM,[(-h*.62,rm),(h*.98,rm),(h*1.024,rm-.004),(h*1.036,rm-.012),(h*.956,rm-.018),(h*.792,rm-.019),(-h*.565,rm-.018)])
                lathe(STEEL,[(h*.512,.044),(h*.612,.046)],n(24,8,5),True)
                lathe(EDGE,[(h*.614,.035),(h*.651,.034)],n(28,10,6),True)
                if self.fine:
                    for dr in [rm+.018,r-.037,r-.032]:
                        x=h*(1.04 if dr<(rm+r)*.5 else 1.005)
                        lathe(TREAD,[(x,dr-.0018),(x+.0017,dr),(x,dr+.002)])
                    for j in range(54):
                        a=tau*j/54
                        for direction in sides:
                            t=a*direction
                            path=[pt(a+x,r+z,h*dirx*direction) for x,dirx,z in [(-.017,.45,-.001),(.004,.653,-.001),(.031,.814,-.004),(.043,.922,-.017),(.041,.969,-.027)]]
                            w.sweep(LINE,path,.0022,4)
                    # Raised rubber size lettering and tyre balancing dots.
                    for j in range(14):
                        a=tau*j/14
                        path=[pt(a+x,(r+rm)*.5+z,h*1.042) for x,z in [(-.041,-.01),(-.015,.01),(.01,-.01),(.038,.01)]]
                        w.sweep(EDGE,path,.0015,4)
                    lathe(BRIGHT,[(h*1.038,rm-.008),(h*1.036,rm-.006)])
                    w.sweep(TREAD,[pt(.602,rm-.018,h*.907),pt(.602,rm-.034,h*1.02)],.0049,8,cap=True)
                # Rotor rotates with the hub. Only the caliper follows the steering.
                if self.hi:
                    radius=rm*(.799 if front else .714)
                    dx=h*(.448 if self.civil else .382)
                    lathe(DISC,[(dx-.024,radius),(dx-.005,radius),(dx,radius-.003)],res,True)
                    lathe(STEEL,[(dx,.077),(dx+.003,.08)],n(28,12,6),True)
                    if self.fine:
                        for j in range(22):
                            for u in range(3):
                                t=(j+u*.147)*tau/22
                                w.spindle(GRILL,pt(t,radius*(.645+u*.116),dx+.0006),axis,[(0,.0041),(.001,.0045)],6,close=True)
                        for q in (.553,.936):lathe(SATIN,[(dx+.0003,radius*q),(dx+.0003,radius*q+.0017)])
                    caliper=self.part('Brake'+key,hub)
                    t0=1.29 if front else -1.81
                    def pad(j,x,t):return pt(t,radius*j,dx+x)
                    for c,x0,x1,v0,v1,left,right in [(CAL,-.044,.025,.717,1.044,-.427,.427),(EDGE,.0251,.0262,.805,.969,-.293,.293),(CAL,.0263,.028,.811,.947,-.25,.25)]:
                        shape=[[pad(r,x,t) for r,x in ((v0,x0),(v1,x0),(v1,x1),(v0,x1))] for t in lin(t0+left,t0+right,n(9,4,2))]
                        caliper.grid(c,shape,loop=True,flat=True,flip=k<0)
                        caliper.cap(c,shape[0]);caliper.cap(c,shape[-1][::-1])
                    if self.fine:
                        for j in (-1,0,1):caliper.sweep(WHITE,[pad(u,.029,t0+j*.068+.126*(u-.839)) for u in [.846,.915]],.0023,4)
                # Hollow radial spokes. Face follows the dished centre and remains
                # inside the tyre shoulder even with the wheels at full lock.
                bifurcate=(self.name in ('M4','Huracan','Charger','R8','WRX','GR86','Mustang','Z370','Golf','Tourer','Limo','Wagon','Sportback'))
                twist=(0,.104,.196,-.063,-.091,.075,0,-.155,.11,.226,.074,.135)[self.id%12]
                for j in range(self.spokes):
                    a=tau*j/self.spokes
                    for branch in (sides if bifurcate and self.hi else [0]):
                        angle=branch*.812*pi/self.spokes
                        rings=[]
                        for u in ([.16,.29,.445,.736,.904,.956] if self.hi else [.146,.945]):
                            t=a+twist*(u-.157)*k+angle*smooth((u-.25)/.85)
                            span=(.386 if self.name in ('R8','Golf','Retro','Charger','Huracan','Trail') else .319)
                            span*=pi/self.spokes*(1.41-.61*u)
                            if branch:span*=.677-.181*smooth((u-.182)/.313)
                            d=(.596+.416*smooth((u-.122)/.84))*h
                            if self.name in ('Huracan','M4','GR86'):d+=.009*sin(pi*u)
                            if self.name=='Huracan':
                                span*=.774
                                t=a+.066*(u-.28)*k+angle*smooth((u-.403)/.67)
                                d-=.011*sin(pi*u)
                            ring=[pt(t+p*span,u*rm,d-z) for p,z in [(-1,.024),(-1,.004),(-.804,0),(.804,0),(1,.005),(1,.024)]]
                            rings.append(ring)
                        w.grid(RIM,rings,loop=True,flat=True,flip=k>0)
                        if self.fine:
                            w.sweep(BRIGHT,[r[2]+axis*.001 for r in rings[1:]],.0011,3)
                            if self.name in ('Golf','M4','R8','Huracan'):w.sweep(EDGE,[lerp(r[2],r[3],.5)+axis*.001 for r in rings[1:]],.0031,4)
                lathe(RIM,[(h*.54,.061),(h*.646,.055),(h*.676,.051)],n(28,8,6),True)
                lathe(TINT,[(h*.676,.031),(h*.693,.031)],n(25,8,5),True)
                if self.hi and self.name=='Huracan':
                    lathe(SATIN,[(h*.69,.032),(h*.708,.03),(h*.708,.028)],24)
                    for q in [0,2*pi/3,4*pi/3]:
                        w.sweep(BRIGHT,[pt(q,.001,h*.701),pt(q,.019,h*.706)],.0026,5)
                    for j in range(5):
                        q=j*tau/5
                        at=pt(q,.043,h*.682)
                        w.spindle(STEEL,at,axis,[(.001,.007),(.006,.007)],6,close=True)
                if self.hi:
                    for j in range(5):
                        p=pt(j*tau/5,.043,h*.68)
                        w.spindle(GRILL,p,axis,[(-.008,.009),(.001,.009)],8,close=True)
                        w.spindle(CHROME,p,axis,[(.001,.006),(.005,.006)],6,close=True,flat=True)
                    w.sweep(BRIGHT,[pt(2*tau/3,.018,h*.702),pt(pi,.015,h*.702),pt(-2*tau/3,.018,h*.702)],.0024,4)
    def racingHelmet(self,eyes):
        # Pivot at the neck. The shell is lofted through horizontal stations
        # with a pronounced chin projection, an undercut and a rolled seal.
        h=eyes+V((0,.028,-.013))
        m=self.part('Helmet',eyes+V((0,.041,-.105)))
        rings=[(-.133,.073,.114,.047),(-.121,.103,.145,.092),(-.106,.11,.161,.11),
               (-.077,.117,.162,.131),(-.048,.125,.151,.14),(-.029,.128,.14,.144),
               (.016,.129,.135,.146),(.054,.126,.132,.143),(.076,.119,.126,.137),
               (.1,.106,.114,.125),(.126,.086,.091,.102),(.145,.063,.062,.075),
               (.156,.038,.035,.044),(.161,.012,.011,.017),(.162,.0005,.0005,.0006)]
        def shell(t,z,d=0):
            a,b=next(((a,b) for a,b in zip(rings,rings[1:]) if z<=b[0]),(rings[-2],rings[-1]))
            f=sat((z-a[0])/(b[0]-a[0]))
            rx,front,back=[lerp(a[i],b[i],f) for i in [1,2,3]]
            # Below the eye port the cheek guards wrap into the chin.
            jaw=.027*smooth((-.028-z)/.072)*sin(t)**2
            radius=(front if cos(t)>0 else back)
            return h+V((sin(t)*(rx+d),-cos(t)*(radius+d),z+jaw))
        around=lin(-pi,pi,36)[:-1]
        m.grid(IVORY,[[shell(t,s[0]) for t in around] for s in rings],loop=True,
               shade=lambda i,j:.72+min(1,i*.3)*.28)
        m.cap(LINE,[shell(t,-.133) for t in around],-Z)
        m.cap(IVORY,[shell(t,.162) for t in around],Z)
        # Graphics are thin surface panels and follow the shell through
        # steering, suspension travel, and driver head motion.
        def band(key,a,b,low,high,d,cols=28):
            m.grid(key,[[shell(t,lerp(low(t),high(t),f),d) for t in lin(a,b,cols)] for f in unit(4)])
        band(LEATHER,-pi,pi,lambda t:-.131,lambda t:-.11,.0023,36)
        band(GRAPHITE,-pi,pi,lambda t:-.11,lambda t:-.104,.003,36)
        band(GRAPHITE,-pi,pi,lambda t:.007-.064*cos(t),lambda t:.076+.005*cos(t),.0026,52)
        def visor(t,f):
            w=abs(t)/1.43
            bottom=-.025-.009*sin(t*2.72)**2+.032*w**5
            top=.058+.012*sin(t*1.61)**2-.018*w**6
            return shell(t,lerp(bottom,top,f),.0095+.011*(1-w*w)+.0027*sin(f*pi))
        ts=lin(-1.43,1.43,32)
        m.grid(VISOR,[[visor(t,f) for t in ts] for f in unit(8)])
        for f in (0,1):
            m.sweep(TREAD,[visor(t,f) for t in ts],.004,6)
            m.sweep(EDGE,[visor(t,f)+V((sin(t),-cos(t),0))*.003 for t in ts],.00125,4)
        m.grid(GRAPHITE,[[visor(t,1)+V((sin(t)*dx,-cos(t)*dx,z)) for t in ts]
                        for dx,z in ((.003,-.005),(.005,.004),(.003,.008),(-.017,.022))])
        m.sweep(GRAPHITE,[shell(t,-.113,.0036) for t in around],.004,5,True)
        m.sweep(TREAD,[shell(t,-.125,.005) for t in around],.005,6,True)
        # Brake ducts on the chin, visor fasteners and a pair of tear-off posts.
        for k in sides:
            for x in (.153,.248,.343):
                points=[shell(k*(x+v),z,.0038) for v,z in [(-.028,-.09),(.037,-.09),(.022,-.067),(-.031,-.069)]]
                m.cap(LINE,points,-Y)
                m.sweep(EDGE,points,.001,4,True)
            c=shell(k*1.431,.019,.003)
            m.spindle(GRAPHITE,c,k*X,[(-.002,.027),(.007,.026),(.012,.02)],18,close=True)
            m.spindle(STEEL,c,k*X,[(.013,.016),(.015,.015)],16,close=True)
            m.spindle(LINE,c,k*X,[(.016,.007),(.017,.006)],6,close=True)
            m.sweep(SATIN,[c+V((k*.017,-.006,.001)),c+V((k*.017,.006,-.001))],.001,5)
            a=k*1.061
            m.spindle(SATIN,visor(a,.301),V((sin(a),-cos(a),0)),[(0,.006),(.005,.003),(.007,.005)],10,close=True)
            for d in (0,.097):
                m.sweep(GRAPHITE,[shell(k*(.673+d+.077*u),-.087+.029*u,.0045)
                                  for u in unit(5)],.0034,5,cap=True)
            # Swept side chevrons and flush twin crown vents.
            for mat,lo,hi in ((PULSE,0,.013),(GRAPHITE,.016,.023)):
                m.grid(mat,[[shell(k*t,-.088+u+.116*smooth((t-.6)/2.303),.0052)
                          for t in lin(.58,pi,26)] for u in [lo,hi]],k*X)
            for mat,a,b in [(GRAPHITE,.335,.637),(PULSE,.65,.824)]:
                m.grid(mat,[[shell(k*lerp(a,b,t),z,.004) for t in unit(4)]
                             for z in [.082,.093,.1,.112,.126,.136,.145,.152,.156]],Z-Y)
            m.grid(GRAPHITE,[[shell(k*(t+u),z,d) for u in (-.117,.117)] for t,z,d in [
                    (.48,.089,.005),(.482,.093,.012),(.555,.111,.01),(.688,.13,.003)]],Z-Y)
            m.sweep(LINE,[shell(k*t,.091,.011) for t in lin(.386,.589,7)],.003,5)
            band(PULSE,min(k*1.515,k*pi),max(k*1.515,k*pi),lambda t:.064-.044*cos(t),lambda t:.072-.047*cos(t),.004,17)
        m.grid(GRAPHITE,[[shell(t,z,d) for t in lin(-.092,.092,6)] for z,d in [(-.1,.002),(-.076,.004),(-.065,.003)]],-Y)
        m.grid(PULSE,[[shell(t,z,.005) for t in lin(-.223,.223,6)] for z in [.102,.109]],-Y)

    def pilot(self):
        # Both occupants and the steering rig share one H point in each body.
        seat=min(self.peak+.029,self.start+.614)+.55
        eyes=V((self.w*.386,seat,min(self.roof-.205,self.h+.154)))
        c=eyes+V((0,.033,-.354))
        actor=self.part('Occupant',eyes)
        cloth=DENIM if self.civil else SUIT
        n=12 if self.civil else 21
        def body(z,x,y,roll=0):
            return [c+V((sin(a)*x,-cos(a)*y+roll,z)) for a in lin(0,tau,n)[:-1]]
        levels=[(-.254,.141,.121,.021),(-.166,.177,.141,.008),(-.096,.163,.132,.004),
                (-.021,.154,.131,.006),(.059,.188,.138,.004),(.113,.207,.136,.012),
                (.149,.212,.114,.008),(.175,.198,.086,.011),(.192,.135,.074,.012),
                (.212,.084,.071,.009)]
        actor.grid(cloth,[body(*level) for level in levels[::2 if self.civil else 1]],loop=True)
        actor.spindle(SKIN if self.civil else GRAPHITE,eyes+Y*.052,Z,
                      [(-.214,.074),(-.166,.071),(-.106,.063),(-.071,.058)],n,close=True)
        actor.spindle(cloth,eyes+Y*.047,Z,[(-.172,.093),(-.15,.09),(-.136,.083)],n)
        if self.civil:
            self.commuter(actor,c,eyes)
        else:
            self.racingHelmet(eyes)
            actor.spindle(EDGE,eyes+Y*.047,Z,[(-.15,.091),(-.134,.085),(-.131,.078)],n)
            actor.sweep(EDGE,[c+V((0,y,z)) for z,y in [(-.218,-.118),(-.076,-.129),(.053,-.138),(.123,-.126),(.188,-.064)]],.006,6)
            actor.sweep(SATIN,[c+V((0,y,z)) for z,y in [(-.14,-.139),(-.076,-.133),(.053,-.143),(.123,-.13),(.185,-.069)]],.0023,6)
            actor.box(STEEL,c+V((0,-.121,.142)),(.009,.012,.021),.003,Q(X,-.47))
            actor.spindle(GRAPHITE,c-Y*.159-Z*.164,-Y,[(-.029,.054),(.014,.054),(.019,.044)],18,close=True)
            actor.spindle(SATIN,c-Y*.159-Z*.164,-Y,[(.019,.027),(.025,.026)],17,close=True)
            actor.box(BELT,c-Y*.187-Z*.164,(.053,.011,.011),.002)
            actor.sweep(GRAPHITE,[c+V((x,-.15+.106*x*x/.040,-.189)) for x in lin(-.205,.205,13)],(.007,.03),6,axis=Z)
        for k in sides:
            leg=c+V((k*.112,-.09,-.217))
            knee=leg+V((k*.071,-.306,.038));ankle=leg+V((k*.059,-.613,-.194))
            actor.sweep(cloth,[leg,knee,ankle],[.08,.074,.05],9,cap=True)
            shoulder=eyes+V((k*.179,.027,-.21))
            grip=self.handsAt+V((k*.166,0,.036))
            if self.civil:
                actor.sweep(cloth,[shoulder,lerp(shoulder,grip,.45)-Z*.154,grip],[.072,.064,.042],10,cap=True)
                actor.ellipse(SKIN,grip,(.087,.105,.105),9,5)
                continue
            # Four-point webbing with edge stitches, ribbed adjusters and a
            # common rotary buckle. Width is stable across the collar roll.
            strap=[c+V((k*x,y,z)) for x,y,z in [(.133,.144,.168),(.127,.064,.189),
                   (.119,.011,.198),(.112,-.059,.186),(.109,-.109,.148),(.107,-.136,.101),
                   (.091,-.147,.034),(.074,-.149,-.039),(.054,-.151,-.096),(.029,-.155,-.164)]]
            actor.sweep(BELT,strap,(.006,.029),8,axis=X)
            for off in (-.021,.021):
                actor.sweep(SADDLE,[p+V((off,-.004,.004)) for p in strap],.00113,4)
            loc=strap[6]
            for dx in (-.032,.032):
                actor.box(STEEL,loc+V((dx,-.008,0)),(.008,.014,.042),.002,Q(Y,k*.205))
            for dz in (-.019,.019):
                actor.box(GRAPHITE,loc+V((dz*k*.205,-.012,dz)),(.069,.013,.007),.002,Q(Y,k*.205))
            for j in range(3):
                actor.box(IVORY,strap[5]+V((.003*k*j,-.008,.009*j)),(.031,.002,.004),0,Q(Y,k*.225))
            actor.sweep(EDGE,[c+V((k*x,y,z)) for x,y,z in [(.14,-.078,.164),(.171,-.065,.158),
                                    (.184,-.046,.139),(.196,-.025,.123)]],.0052,5)
            actor.ellipse(SUEDE,knee-Y*.013+Z*.05,(.125,.151,.065),10,6)
            actor.sweep(SADDLE,[leg+X*k*.081,knee+X*k*.074,ankle+X*k*.051],.0034,5)
            actor.ellipse(GRAPHITE,ankle-Y*.039,(.12,.197,.107),10,6,Q(X,-.34))
            actor.box(TREAD,ankle+V((0,-.034,-.042)),(.123,.199,.024),.008,Q(X,-.34))
            self.racingSleeve(eyes,k,shoulder,grip)

    def racingSleeve(self,eyes,k,shoulder,grip):
        label='L' if k>0 else 'R'
        for name,rad,at in [('Sleeve',.069,shoulder),('Cuff',.057,shoulder+V((k*.074,-.121,-.241)))]:
            link=self.part(name+label,at)
            cuff=name=='Cuff'
            profile=[(-.156,.516),(-.1,.847),(.018,1.06),(.137,1.14),(.192,1.121),
                     (.238,1.041),(.256,1.082),(.308,1.046),(.393,1.081),(.464,1.016),(.653,.944),
                     (.712,1.023),(.744,.944),(.767,.981),(.811,.933),(.873,.922),(.961,.867),
                     (1.,.815),(1.087,.543)]
            link.spindle(SUIT,at,-Y,[(f,r*rad) for f,r in profile],16,close=True)
            def spot(t,z,r):
                return at+V((sin(t)*r*rad,-z,cos(t)*r*rad))
            # Angular inserts and piping follow the fabric folds.
            for side in sides:
                az=(pi/2)*side
                link.grid(GRAPHITE,[[spot(az+dx-.211*z,z,r+.011) for dx in lin(-.434,.434,5)]
                                  for z,r in profile[2:-2]],X*side)
                for dx in (-.442,.442):
                    link.sweep(SADDLE if side*dx<0 else EDGE,[spot(az+dx-.211*z,z,r+.021)
                               for z,r in profile[2:-2]],(.0017,.0021),5,axis=X)
            for z,r,width,key in [(.307,1.074,.069,PULSE),(.389,1.096,.021,SADDLE),(.566,1.007,.032,GRAPHITE)]:
                link.spindle(key,at,-Y,[(z,r*rad), (z+width,(r+.016)*rad)],16)
            if cuff:
                link.spindle(GRAPHITE,at,-Y,[(.762,rad*1.063),(.824,rad*1.016),(.94,rad*.966),(1.013,rad*.793)],16)
                link.spindle(IVORY,at,-Y,[(.785,rad*1.076),(.814,rad*1.049)],16)
                link.spindle(BELT,at,-Y,[(.818,rad*1.049),(.832,rad*1.037)],16)
                for z in (.853,.877):
                    link.spindle(EDGE,at,-Y,[(z,rad*1.028),(z+.006,rad*1.025)],16)
        glove=self.part('Grip'+label,grip)
        def pt(x,y,z):return grip+V((k*x,y,z))
        glove.ellipse(GRAPHITE,pt(.016,.021,.001),(.092,.081,.116),16,11)
        glove.ellipse(SUEDE,pt(.021,.038,.006),(.071,.056,.101),16,9)
        glove.ellipse(GRAPHITE,pt(.046,.018,.004),(.033,.047,.102),14,8)
        glove.sweep(PULSE,[pt(x,y,z) for x,y,z in [(-.006,.049,-.041),(.011,.061,-.019),(.019,.067,.024),(.033,.046,.053)]],.0039,5)
        glove.sweep(SADDLE,[pt(x,y,z) for x,y,z in [(.042,.042,-.034),(.046,.052,.004),(.046,.043,.042)]],.00145,4)
        for j in range(4):
            h=(j-1.5)*.022
            glove.sweep(GRAPHITE,[pt(x,y,h) for x,y in [(.047,.026),(.048,-.008),(.033,-.033),(.009,-.044),(-.014,-.035),(-.024,-.01)]],
                        [.013,.013,.013,.012,.012,.011],9,cap=True)
            glove.ellipse(LEATHER,pt(.054,.019,h),(.021,.049,.019),10,5)
            glove.sweep(SADDLE,[pt(x,y,h+.007) for x,y in [(.061,.024),(.06,-.009),(.044,-.036),(.017,-.051)]],.00134,4)
            glove.sweep(PULSE if j==3 else EDGE,[pt(.06,-.012,h-.006),pt(.062,-.012,h+.006)],.003,5)
        thumb=[pt(x,y,z) for x,y,z in [(.011,.03,-.024),(-.014,.035,.002),(-.035,.022,.029),(-.038,.001,.041),(-.025,-.024,.037)]]
        glove.sweep(GRAPHITE,thumb,[.022,.019,.016,.015,.012],9,cap=True)
        glove.sweep(LEATHER,[p+V((-.011*k,.009,.002)) for p in thumb],.006,6,cap=True)
        glove.ellipse(SATIN,pt(.016,.064,.018),(.032,.011,.039),11,6)
        glove.ellipse(GRAPHITE,pt(.016,.069,.018),(.024,.004,.03),10,5)

    def commuter(self,actor,c,eyes):
        # Commuters use a lighter face and one diagonal three-point belt.
        variant=list(civil_specs).index(self.name)
        h=eyes+V((0,.028,-.016))
        hair=(GRAPHITE,HAIR,MALT,SUEDE)[variant%4]
        skin=(SKIN,OCHRE,SANDSTONE,TAWNY)[(variant*5+variant//4)%4]
        actor.ellipse(skin,h,(.179,.216,.243),16,11,Q(X,.112))
        actor.ellipse(skin,h+V((0,-.032,-.042)),(.154,.148,.153),13,9)
        actor.ellipse(skin,h+V((0,-.11,-.002)),(.031,.038,.057),10,6,Q(X,-.25))
        actor.ellipse(skin,h+V((0,-.122,-.01)),(.034,.031,.021),10,5)
        actor.ellipse(hair,h+V((0,.028,.057)),(.195,.213,.164+(.016 if variant%2 else 0)),16,9)
        actor.ellipse(hair,h+V((0,.088,.004)),(.157,.069,.174),12,6)
        if variant%3==0:
            actor.ellipse(hair,h+V((0,.021,.106)),(.177,.205,.104),11,6)
        for k in sides:
            actor.ellipse(hair,h+V((k*.079,.009,.046)),(.036,.098,.105),9,6)
            actor.ellipse(skin,h+V((k*.09,-.005,-.002)),(.028,.041,.061),8,6)
            actor.sweep(hair,[h+V((k*x,y,z)) for x,y,z in [(.009,-.102,.037),(.041,-.097,.043),(.062,-.081,.039)]],.004,5)
            actor.ellipse(IVORY,h+V((k*.038,-.096,.017)),(.034,.012,.012),8,4)
            actor.ellipse(LINE,h+V((k*.036,-.102,.017)),(.011,.006,.011),7,4)
            if variant%3!=1:
                actor.ellipse(TINT,h+V((k*.043,-.104,.015)),(.078,.024,.047),10,5,Q(Z,k*.184))
                actor.sweep(EDGE,[h+V((k*x,y,z)) for x,y,z in [(0,-.115,.023),(.079,-.094,.023),(.095,.007,.018)]],.004,5)
        actor.sweep(HAIR,[h+V((.021*k,-.109,-.043)) for k in [-1,1]],.0019,4)
        actor.sweep(GRAPHITE,[c+V((x,y,z)) for x,y,z in [(.248,.108,.243),(.137,-.087,.18),(.071,-.141,.118),
                             (-.041,-.144,-.054),(-.152,-.128,-.187)]],(.007,.026),6,axis=X)

    def interiorTrim(self,steering,sw,tilt,circle,m,p,dash,cushion,seat):
        # Raised switch bezels, seam at ten/two and a stitched horn pad.
        def W(x,y,z):return sw+tilt@V((x,y,z))
        material=CARBON if self.super else SUEDE
        for k in sides:
            for t in [.156,.163]:
                steering.sweep(SADDLE,[circle(k*a,t)+tilt@Y*.011 for a in lin(.112,2.899,35)],.001,4)
            press=W(.095*k,.031,.004)
            steering.box(material,press,(.059,.019,.04),.008,tilt)
            for j in range(3):
                x=(.079+j*.016)*k
                steering.box(GRAPHITE,W(x,.041,.005),(.014,.009,.03),.002,tilt)
                for r in range(1 if j!=1 else 3):
                    steering.box(DIAL,W(x,.046,.001+.004*r),(.008,.001,.0014),0,tilt)
            steering.sweep(SATIN,[W(x*k,y,z) for x,y,z in [(.049,.03,-.012),(.059,.026,-.042),
                                 (.027,.022,-.112),(.018,.02,-.124)]],.0037,5)
            steering.sweep(EDGE,[W(x*k,.045,z) for x,z in [(0,.053),(.039,.044),(.054,.023),(.05,-.02),(.023,-.044),(0,-.047)]],.0022,5)
            # Indicator and washer stalks fixed to the column behind the rim.
            m.sweep(GRAPHITE,[sw+V((x*k,y,z)) for x,y,z in [(.021,-.071,.002),(.113,-.085,.019),
                      (.148,-.086,.031),(.195,-.092,.044)]],[.011,.009,.014,.013],8,cap=True)
            for x in (.154,.181):m.spindle(EDGE,sw+V((x*k,-.089,.036)),X*k,[(0,.015),(.004,.015)],8)
            # Surrounds and aluminium thumb wheels on the climate vents.
            hub=p(k*self.w*.675,.636,dash-.122)
            points=bevel([(-.092,0),(-.073,.036),(.073,.036),(.092,0),(.074,-.036),(-.074,-.036)],.19,1)
            m.sweep(BRIGHT,[hub+V((q.x,0,q.y)) for q in points],.0021,5,True)
            m.box(STEEL,hub,(.049,.009,.011),.002)
            m.box(SATIN,hub+Y*.006,(.036,.004,.004))
            m.sweep(SADDLE,[p(k*x,.553,dash+.027*cos(x*4)-.04) for x in lin(.159,self.w*.801,17)],.0018,4)
            m.sweep(EDGE,[p(k*x,.56,dash+.027*cos(x*4)-.044) for x in lin(.159,self.w*.801,19)],.003,4)
            for x in [.159,.188]:
                m.sweep(CARBON,[p(k*x,.61,dash-.116),p(k*x,.667,dash-.172),p(k*x*.694,.785,dash-.285)],.012,6)
            # One-piece bucket different from the standard head restraints.
            at=V((k*self.w*.386,seat+(.316 if self.super or self.name in ("GR86","Z370","Mustang") else .26),min(self.roof-.164,cushion+.603)))
            if self.super or self.name in ('GR86','Z370','Mustang'):
                m.grid(material,[[at+V((u*w,y+.057*u*u,z)) for u in lin(-1,1,14)]
                        for w,y,z in [(.239,-.093,-.336),(.198,-.11,-.133),(.143,-.083,-.066),
                                     (.126,-.061,.087),(.104,-.019,.115),(.104,.047,.094),
                                     (.14,.076,.022),(.213,.062,-.171),(.253,.044,-.32)]],-Y)
                m.ellipse(LEATHER,at+V((0,-.056,.008)),(.22,.089,.178),19,11,Q(X,-.172))
                for s in sides:
                    m.sweep(PULSE,[at+V((x*s,y,z)) for x,y,z in [(.186,-.078,-.23),(.171,-.063,-.124),
                              (.144,-.038,-.053),(.115,-.029,.084),(.088,-.029,.109),(.0,-.025,.115)]],.0032,5)
                    m.box(GRAPHITE,at+V((.139*s,-.079,-.138)),(.059,.067,.049),.01)
            else:
                m.sweep(SADDLE,[at+V((t*.103,-.043,.071-.009*t*t)) for t in lin(-1,1,11)],.0016,4)
            # Flush door pulls and window rockers.
            for i in range(2):
                hub=V((k*self.w*.734,seat-.184+i*.061,self.h-.289))
                m.box(GRAPHITE,hub,(.046,.049,.017),.003)
                m.box(SATIN,hub+Z*.009,(.029,.027,.004))
        steering.spindle(GRAPHITE,sw,tilt@Y,[(.045,.02),(.046,.019)],18,close=True)
        steering.sweep(BRIGHT,[W(-.011,.049,.005),W(0,.049,-.008),W(.011,.049,.005)],.0017,5)
        for j in range(-3,4):
            at=p(j*.034,.67,dash-.172)
            m.box(GRAPHITE,at,(.032,.091,.041),.005,Q(X,-.27))
            m.box(PULSE if not j else BRIGHT,at+V((0,.047,-.002)),(.019,.013,.005))
            m.box(DIAL,at+V((0,.046,.01)),(.011,.003,.002))
        if self.super:
            at=p(0,.867,dash-.261)
            m.box(CARBON,at,(.232,.321,.076),.016,Q(X,-.277))
            m.box(BELT,at+Z*.062,(.063,.095,.024),.009,Q(X,-.277))
            m.sweep(SATIN,[at+V((x,-.055,.073)) for x in [-.034,.034]],.005,7,cap=True)

    def inside(self):
        m=self.shell;cw=self.w
        high=self.roof;h=self.h;y0=self.start
        def p(x,f,d):return V((x,y0+f,d))
        # Dash, stitched coaming and a double shelf above the foot wells.
        dash=h-.076
        handLift=max(0,min(.025,(self.roof-self.h-.36)*.33))
        wy=min(self.peak+.029,y0+.614)
        seat=wy+.584
        # +X in Blender becomes the driver side after FBX axis conversion.
        sx=-cw*.386
        m.box(CAB,p(0,.316,dash-.227),(1.68*cw,.531,.392),.074)
        # Pad and A pillar liners hide body stampings from the interior camera.
        m.grid(SUEDE,[[p(x,t,dash+v*(1-.17*abs(x))) for x in lin(-cw*.905,cw*.905,28)] for t,v in [(-.103,.008),(.03,.046),(.121,.036),(.213,.01),(.466,-.014)]],Z)
        for k in sides:
            for section in [(self.start,self.peak),(self.peak,self.rear)]:
                a,z=section
                if self.roadster and a!=self.start:continue
                m.grid(LEATHER,[[self.D(y,k*f)-Z*.015-X*k*.012 for f in (.903,.951,1)] for y in lin(a,z,17)],-Z)
            m.sweep(CAB,[self.pane(k,y,.015,-.016) for y in lin(self.start,self.end,32)],.022,7)
            m.grid(LEATHER,[[self.pane(k,y,t,-.036)-Z*.004 for t in unit(5)] for y in lin(self.start,self.start+.126,8)],-k*X)
            m.sweep(CAB,[self.pane(k,y,0,-.057)-Z*.026 for y in lin(self.start,self.end,24)],(.044,.054),8)
        for k in sides:
            m.sweep(SATIN,[p(k*u,.601,dash-.165+.014*cos(7*u)) for u in lin(.043,cw*.804,17)],.0075,6)
            m.box(VENTS,p(k*cw*.675,.601,dash-.122),(.178,.039,.074),.015)
            for i in range(3):m.box(EDGE,p(k*cw*.675,.625,dash-.142+i*.019),(.152,.021,.006))
            m.ellipse(SUEDE,p(k*cw*.742,.18,dash-.036),(.113,.189,.034),14,5)
        m.grid(SUEDE,[[p(x,t,dash+.027*cos(x*4)-v) for x in lin(-cw*.832,cw*.832,36)] for t,v in [(0,.086),(.152,.021),(.416,.012),(.553,.025),(.596,.044),(.611,.082)]],Z)
        m.ellipse(CAB,p(-sx,.479,dash-.012),(.487,.291,.163),18,7)
        m.box(TINT,p(-sx,.611,dash-.022),(.381,.061,.154),.022,Q(X,.11))
        m.screen(CLUSTER,p(-sx,.645,dash-.021),.341,.129,Q(X,.11))
        self.handsAt=V((-sx,wy+.137,dash-.069+handLift))
        self.pilot()
        if self.name not in ('Retro','Ranger'):
            q=Q(X,.103)
            m.box(TINT,p(0,.621,dash-.039),(.297,.035,.163),.014,q)
            m.screen(TABLET,p(0,.642,dash-.04),.272,.146,q)
            for k in sides:m.spindle(STEEL,p(.116*k,.634,dash-.189),Y,[(0,.024),(.031,.026)],16,close=True)
        # Wheel pivot uses the same local frame on both sides of FBX import.
        sw=self.handsAt
        steering=self.part('Handwheel',sw)
        tilt=Q(X,-.305)
        def circle(t,r):return sw+tilt@V((r*sin(t),0,r*max(-.903,cos(t))))
        steering.sweep(LEATHER,[circle(a,.171) for a in lin(0,tau,53)[:-1]],(.019,.017),9,True,axis=Y)
        for t in [1.55,pi,-1.55]:
            steering.sweep(SATIN,[circle(t,.042),circle(t,.149)],[.029,.016],7)
            steering.sweep(EDGE,[circle(t,.042)+Y*.007,circle(t,.149)+Y*.007],[.028,.014],6)
        steering.ellipse(CAB,sw,(.143,.089,.133),16,6,tilt)
        steering.spindle(CHROME,sw,tilt@Y,[(.042,.022),(.045,.023)],16,close=True)
        if self.fine:
            steering.sweep(BODY,[circle(a,.172) for a in lin(-.059,.059,4)],.0195,8)
            for s in sides:
                steering.box(STEEL,sw+V((s*.129,-.062,.021)),(.032,.011,.125),.004,Q(Y,.18*s))
                for j in range(3):
                    steering.box(DIAL,sw+V((s*(.079+j*.019),.028,.001)),(.007,.004,.006))
        m.sweep(CAB,[p(-sx,.412,dash-.198),sw-Y*.028],.042,11)
        # Seats, head restraints, door inserts and window switches.
        cushion=min(high-.755,h*.606)
        cushion=max(.318,cushion)
        m.box(CAB,(0,(self.start+self.end)*.5,self.base+.15),(1.68*cw,self.end-self.start,.146))
        m.box(CAB,(0,seat-.144,cushion-.047),(.222,1.09,.255),.022)
        for k in sides:
            x=k*sx
            c=V((x,seat,cushion))
            back=c+V((0,.21,.234))
            lean=Q(X,-.224)
            m.box(LEATHER,c,(.567,.531,.138),.056)
            m.box(LEATHER,back,(.525,.159,.521),.068,lean)
            m.box(SUEDE,back-Y*.077,(.366,.043,.368),.018,lean)
            neck=min(high-.164,cushion+.603)
            for j in sides:
                m.ellipse(LEATHER,back+V((j*.214,-.094,-.035)),(.113,.202,.401),10,6,lean)
                m.ellipse(LEATHER,c+V((j*.222,0,.057)),(.105,.473,.098),12,6)
                m.sweep(STEEL,[back+X*(j*.068),V((x+j*.068,seat+.273,neck))],.0087,6)
                if self.fine:
                    m.sweep(SEAT,[back+lean@V((j*.149,-.099,z)) for z in lin(-.177,.168,8)],.003,5)
            if not (self.fine and (self.super or self.name in ('GR86','Z370','Mustang'))):m.box(LEATHER,(x,seat+.283,neck),(.27,.158,.194),.041,lean)
            m.sweep(CAB,[V((k*cw*.81,seat+.251,h)),back+V((k*.165,-.123,.137)),back+V((k*.189,-.141,-.211))],.021,4)
            m.box(CAB,(k*cw*(.812 if self.name=='Huracan' else .841),seat-.094,h-.276),(.088,1.183,.456),.028)
            m.box(SUEDE,(k*cw*.789,seat-.094,h-.235),(.052,.78,.186),.024)
            m.box(SATIN,(k*cw*.754,seat-.281,h-.211),(.021,.149,.025),.009)
            if self.fine:
                m.ellipse(TINT,(k*cw*.754,seat-.436,h-.405),(.046,.185,.185),13,5)
                m.box(EDGE,(k*cw*.737,seat-.077,h-.333),(.083,.573,.077),.022)
            if self.end-seat>.945 and self.name not in ('Huracan','R8','Z370'):
                m.box(LEATHER,(x,seat+.837,cushion),(.664,.413,.18),.06)
                m.box(LEATHER,(x,seat+.992,cushion+.256),(.613,.139,.494),.038,lean)
                m.box(LEATHER,(x,seat+1.049,min(h,cushion+.546)),(.227,.122,.136),.031,lean)
        if self.fine:self.interiorTrim(steering,sw,tilt,circle,m,p,dash,cushion,seat)
        if not self.super:m.spindle(CHROME,V((0,seat-.414,cushion)),Z,[(0,.023),(.173,.018)],12,close=True)
        if not self.super:m.ellipse(CAB,(0,seat-.414,cushion+.155),(.063,.066,.082),12,5)
        p=self.D(lerp(self.start,self.peak,.882),0)
        m.sweep(CAB,[p,p+V((0,.064,-.064))],.009,6)
        m.box(CAB,p+V((0,.088,-.064)),(.237,.041,.069),.009)
        m.screen(REARVIEW,p+V((0,.11,-.064)),.218,.057)
        if not self.roadster:
            m.grid(SUEDE,[[self.D(y,u)-Z*.024 for u in lin(-.982,.982,19)] for y in lin(self.peak,self.rear,11)],-Z)
        if self.end<self.a-.13:
            m.box(CAB,(0,self.end-.153,self.h-.071),(1.529,.366,.08),.017)

class Evo(Coach):
    """Low wedge, individual radiators and a chamfered sill. Metres, axle datum."""
    def __init__(self,name):
        super().__init__(name)
        self.plateFront=.232
        self.plateRear=.411
        self.base=.121
        self.upper=self.h-self.base
        self.xwindow=.901
        self.R=.362
        self.track=.791
    @staticmethod
    def rail(y,points):
        # Stations carry the authored tangent as well as the ordinate. Keeping
        # the derivative common to two spans avoids a kink in the reflections.
        for (a,v,g),(b,w,h) in zip(points,points[1:]):
            if y<=b:
                u=sat((y-a)/(b-a))
                return lerp(v,w,smooth(u))+(b-a)*u*(1-u)*((1-u)*g-u*h)
        return points[-1][1]
    def width(self,y):
        return self.rail(y,[(-self.a,.914,.094),(-1.77,.94,.049),(-1.31,.954,0),
            (-.783,.919,-.077),(-.16,.893,0),(.424,.914,.071),(1.31,self.w,0),
            (1.794,.951,-.043),(self.a,.902,-.21)])
    def crest(self,y):
        return self.rail(y,[(-self.a,self.nose,.519),(-1.98,.507,.386),(-1.66,.612,.285),
            (self.start,self.h-.016,.365),(-.13,.816,.026),(.7,.832,.025),
            (1.38,.855,.026),(1.805,.864,-.025),(self.a,self.boot,-.121)])
    def shoulder(self,y):
        return self.rail(y,[(-self.a,.448,.67),(-1.917,.622,.439),(-1.665,.736,.368),
            (-1.32,.831,.053),(-1.157,.833,-.034),(-.756,.798,-.063),
            (-.448,.785,0),(.177,.808,.061),(.82,.871,.113),(1.32,.912,0),
            (1.88,.868,-.105),(self.a,.811,-.224)])
    def crown(self,y):
        return self.shoulder(y)-.046-.028*smooth((-y-1.63)/.595)
    def xSide(self,y,z):
        t=sat((z-self.base)/(self.crown(y)-self.base))
        # Shallow negative door, sharp lower fold rising into the cooling duct.
        centre=smooth((y+1.35)/.58)*smooth((1.32-y)/.57)
        lower=exp(-((z-.255-.168*(y+.73))/.143)**2)
        edge=exp(-((z-.588-.138*(y+.73))/.036)**2)
        return self.width(y)-.019*(1-t)**3-.013*(1-t)*self.bulge(y)+centre*(.009*edge-.04*lower)
    def inset(self,x,y,z):
        if y>0:return super().inset(x,y,z)
        # The peak of the chevron sits forward. A much deeper chamfer
        # at the outer end connects the foremost faces to the wheelhouse.
        fade=smooth((-y-1.724)/(self.a-1.724))
        u=min(1.035,abs(x)/self.width(y))
        tip=.048*(sqrt(u*u+.001)-.03162)+.089*u*u+.096*u**6
        tip+=.058*u**5*smooth((.367-z)/.245)
        tip+=.049*smooth((z-.336)/.155)+.004*smooth((.225-z)/.097)
        return V((x*(1-.027*fade*u**8),y+tip*fade,z))
    def D(self,y,u):
        p=abs(u);w=self.width(y)*self.xwindow
        if y<self.peak:
            t=sat((y-self.start)/(self.peak-self.start))
            bias=-.119*smooth((y+self.a)/.526)*(1-.45*t)
        elif y>self.rear:
            t=sat((self.end-y)/(self.end-self.rear))
            bias=.116*smooth((self.a-y)/.537)*(.58+.42*t)
        else:
            t=1.
            bias=lerp(-.119*.55,.116,sat((y-self.peak)/(self.rear-self.peak)))
        f=t*(1.056-.056*t)+.89*t*t*(1-t)
        edge=lerp(.622,.38,smooth((y+self.a)/(self.start+self.a)))
        lift=smooth((p-edge)/(1-edge))
        base=lerp(self.crest(y),self.shoulder(y),lift)+.008*(1-p*p)
        if y<=self.start:
            # Two converging ridges stamped into the bonnet, no raised vents.
            s=sat((y+self.a)/(self.start+self.a))
            crease=lerp(.214,.672,s)-.051*sin(pi*s)
            base+=.017*exp(-abs(p-crease)/.051)*smooth(s/.203)*smooth((1-s)/.255)
        roof=self.roof-.052*p*p-.048*p**12-.105*(y-self.mid)**2
        return self.inset(u*lerp(w,self.w*(self.rw-.017*((y-self.mid)/1.5)**2),f),
                          y+bias*(1-p*p),lerp(base,roof,f))
    def frontBay(self):
        # The shaded radiator wall is inside the shell. A return around both
        # front corners and the top edge prevents daylight through the cavity.
        m=self.shell;n=self.count
        def P(u,f):
            return self.surf(-1,u,f)+Y*(.1*(1-smooth((abs(u)-.887)/.113))*smooth((1-f)/.119))
        levels=sorted(set(unit(n(10,4,2))+[.879]))
        m.grid(GRILL,[[P(u,f) for u in self.cross] for f in levels],-Y)
        m.grid(EDGE,[[P(u,0),self.surf(-1,u,0)] for u in self.cross],Z)
        for k in sides:
            m.grid(BODY,[[self.surf(-1,u*k,f,.001) for u in lin(.924,1,n(6,3,1))]
                   for f in levels],-Y+X*k)
    def prow(self):
        m=self.shell;n=self.count
        def F(x,z,depth=0):
            p=self.surf(-1,x,(z-self.base)/(self.crown(-self.a)-self.base))
            return p+Y*depth
        for k in sides:
            def S(x,z,d=0):return F(x*k,z,d)
            def stripe(material,pts,d,rad=.005):
                m.sweep(material,[S(x,z,d) for x,z in pts],rad,n(6,4,3),cap=True)
            def panel(material,rails,normal=-Y,flat=False):
                m.grid(material,[[S(*p) for p in row] for row in rails],normal,flat=flat)
            # Upper arrow spans both air intakes. The lower lip dives under it.
            panel(BODY,[[(u,.377,.001),(u,.356+.015*u,-.003),(u,.321+.045*u,-.009),
                         (u,.31+.046*u,-.008),(u,.298+.045*u,.019)]
                         for u in unit(n(22,9,4))])
            # V under the number mount and the two outer eyebrows.
            panel(BODY,[[(.0,.321,-.005),(.261,.329,-.006),(.326,.332,-.004)],
                       [(.0,.274,-.006),(.263,.274,-.004),(.298,.305,-.003)],
                       [(.0,.199,.013),(.197,.196,.009),(.247,.252,.002)],
                       [(.0,.157,.029),(.121,.158,.021),(.181,.189,.02)]])
            # Sculpted arc blade. A fork with a hidden lower turn, rounded
            # return and a short, separate horizontal fin crosses the plenum.
            panel(BODY,[[(.276,.149,-.016),(.332,.155,-.016),(.409,.174,-.015)],
                        [(.36,.162,-.012),(.482,.183,-.014),(.54,.209,-.009)],
                        [(.489,.196,-.017),(.558,.233,-.017),(.63,.268,-.009)],
                        [(.644,.331,-.008),(.692,.341,-.009),(.747,.341,-.004)]])
            panel(BODY,[[(.551,.24,-.004),(.606,.267,-.008),(.632,.282,-.005)],
                       [(.769,.299,-.009),(.801,.304,-.011),(.852,.326,-.004)],
                       [(.902,.337,-.003),(.939,.352,-.004),(.968,.36,-.002)]])
            panel(BODY,[[(1,.371,-.001),(.957,.364,-.005),(.842,.334,-.006)],
                        [(1,.289,-.001),(.961,.29,-.004),(.912,.31,-.005)],
                        [(1,.18,-.001),(.964,.196,-.005),(.918,.227,-.006)],
                        [(1,.131,-.001),(.907,.152,-.004),(.83,.183,-.003)]],X*k-Y)
            panel(BODY,[[(.57,.155,-.001),(.565,.166,-.004),(.578,.177,-.001)],
                        [(.721,.159,-.006),(.733,.173,-.01),(.786,.179,-.003)],
                        [(.902,.145,-.005),(.94,.168,-.002),(.962,.193,-.001)]])
            # The front splitter is separate from the gloss paint and takes
            # the body kit colour. Its upturned shoulder meets the outer fin.
            panel(AERO,[[(u,.161+.021*u,.04),(u,.155+.019*u,-.008),(u,.143+.008*u,-.028),
                         (u,.126,-.032),(u,.117,-.022),(u,.117,.121)]
                         for u in unit(n(24,8,3))],-Y,True)
            panel(CARBON,[[(.0,.148,-.007),(.117,.157,-.004),(.19,.168,.013)],
                          [(.206,.152,-.01),(.232,.171,-.007),(.26,.191,.008)],
                          [(.335,.16,-.011),(.4,.165,-.008),(.455,.182,.006)]])
            if self.far:continue
            # Looped edge profiles create real recessed ducts, with a
            # blocked-off rear wall and dark louvres behind the honeycomb.
            for pts in [[(.188,.18),(.334,.321),(.642,.332),(.515,.209),(.438,.177)],
                        [(.551,.179),(.618,.253),(.882,.318),(.914,.236),(.833,.193)]]:
                outline=bevel(pts,.057,n(3,1,1))
                loop=[S(*v,.003) for v in outline]
                rear=[p+Y*.065 for p in loop]
                m.grid(EDGE,[loop,[p+Y*.006 for p in loop],rear],loop=True)
                m.cap(GRILL,rear,-Y)
                m.sweep(LINE,loop,.004,n(5,3,3),True)
            for j in range(n(5,3,2)):
                z=.185+j*.118/n(5,3,2)
                stripe(TREAD,[(.221+1.1*(z-.185),z),(.483,z),(.53+z-.185,z)],.053,.006)
                stripe(STEEL,[(.595+(z-.185)*1.95,z),(.853,z)],.049,.004)
            stripe(CARBON,[(.288,.161),(.411,.164),(.504,.195),(.57,.24),(.641,.326)],.006,.007)
            stripe(CARBON,[(.592,.247),(.775,.296),(.901,.334)],.007,.006)
            if self.hi:
                # Corrugated hexagonal cell edges using six quads per cell.
                for j in range(7):
                    z=.19+.019*j
                    for col in range(25):
                        u=.214+.028*(col+.5*(j%2))
                        if not (.224+(z-.19)<u<.487+1.06*(z-.19) or
                                .605+1.36*(z-.19)<u<.866 and z<.213+.301*(u-.596)):continue
                        m.grid(EDGE,[[S(u+.014*r*cos(t),z+.0126*r*sin(t),depth)
                             for t in lin(pi/6,2*pi+pi/6,6)[:-1]]
                             for r,depth in ((1,.034),(.855,.035))],-Y,loop=True)
                m.spindle(TREAD,S(.821,.348,-.002),-Y,[(0,.013),(.003,.014)],14,close=True)
                m.spindle(BODY,S(.821,.348,-.006),-Y,[(0,.011),(.002,.011)],14,close=True)
        if self.hi:
            p=V((0,-(self.a+self.plateZ-.006),self.plateFront))
            m.box(TINT,p+Y*.037,(.484,.074,.139),.008)
            for s in sides:m.box(STEEL,p+X*.236*s+Y*.003,(.011,.009,.037))

    def shoulderPanels(self):
        m=self.shell;n=self.count
        for k in sides:
            # Skew pentagonal lights, split Y light guides and two individual
            # projectors. Everything conforms to the compound fender surface.
            def H(t,r,h):
                y=-self.a+.062+.484*t+.048*r
                u=lerp(.51+.334*t,.835+.158*t,r)
                return self.D(y,u*k)+Z*h
            def guide(mat,points,h,r):
                path=[]
                for (a,b),(x,y) in zip(points,points[1:]):
                    path.extend(H(lerp(a,x,t),lerp(b,y,t),h) for t in unit(n(6,2,1))[:-1])
                path.append(H(*points[-1],h))
                m.sweep(mat,path,r,n(7,4,3),cap=True)
            def lens(material,depth,start,stop):
                m.grid(material,[[H(t,u,depth+.003*sin(pi*t)*sin(pi*u)) for u in lin(start,stop,n(10,5,2))]
                                for t in lin(.016,.987,n(15,7,3))],Z-Y,shade=(lambda i,j:.25) if material==GLASS else None)
            lens(TINT,.006,0,1)
            loop=[H(t,0,.008) for t in unit(n(14,6,2))[:-1]]+[H(1,v,.008) for v in unit(n(8,3,2))[:-1]]+[
                H(1-t,1,.008) for t in unit(n(14,6,2))[:-1]]+[H(0,1-v,.008) for v in unit(n(8,3,2))[:-1]]
            if not self.far:
                m.sweep(EDGE,loop,.0051,n(6,4,3),True)
                guide(SATIN,[(.038,.075),(.022,.506),(.015,.972),(.841,.957),(.986,.84)],.013,.0031)
            for t0,r0 in ((.177,.509),(.515,.477)):
                for pts in [[(t0-.135,.078),(t0,r0),(t0+.071,.942)],[(t0,r0),(t0+.235,.183)]]:
                    if self.hi:guide(EDGE,pts,.015,.0105)
                    guide(LAMP,pts,.026,.0069 if not self.far else .013)
            if self.far:continue
            for t,r in [(.344,.752),(.737,.71)]:
                origin=H(t,r,.0155)
                axis=(H(t+.025,r,0)-origin+Z*.0155).cross(H(t,r+.025,0)-origin+Z*.0155).normalized()
                if axis.z<0:axis=-axis
                radius=.034-.018*t
                m.spindle(STEEL,origin,axis,[(-.006,radius),(.007,radius),(.009,radius*.79)],n(18,8,4),close=True)
                m.spindle(MIRROR,origin,axis,[(.008,radius*.77),(.012,radius*.65),(.016,radius*.3)],n(18,8,4),close=True)
                m.spindle(WHITE,origin,axis,[(.016,radius*.253),(.017,radius*.21)],n(14,7,3),close=True)
            if self.hi:
                guide(AMBER,[(.565,.952),(.954,.946)],.014,.003)
                guide(BRIGHT,[(.151,.055),(.91,.067)],.013,.0024)
                lens(GLASS,.035,.023,.976)
                # Seam wraps around the lower edge of the lamp, sweeping back
                # to the base of the windscreen.
                path=[self.D(-self.a+.032+.039*u,k*u*.494)+Z*.0025 for u in unit(12)]
                path+=[self.D(lerp(-self.a+.071,self.start,u),k*(.494+.319*u))+.0024*Z for u in unit(35)[1:]]
                m.sweep(LINE,path,.0021,5)
                p=[self.D(-self.a+.097+y,x)+Z*.004 for x,y in [(-.031,.041),(.031,.041),(.026,.008),(0,-.021),(-.026,.008)]]
                if k>0:
                    m.cap(TINT,p,Z)
                    m.sweep(BRIGHT,p,.002,5,True)
                    m.sweep(AMBER,[p[0]*.57+p[2]*.43+Z*.003,p[3]*.48+p[1]*.52+Z*.003,p[1]*.57+p[4]*.43+Z*.003],.0024,5)
            self.sideDuct(k)
    def sideDuct(self,k):
        m=self.shell;n=self.count
        def P(y,z,d=0):return self.S(k,y,z,d)
        # The lower crease climbs into the rear radiator before the arch.
        m.grid(BODY,[[P(y,.171,.028),P(y,.187,.035),P(y,.209+.041*t,.028),
                      P(y,.22+.084*t,.013),P(y,.245+.063*t,.003)]
                      for t,y in zip(unit(n(23,8,3)),lin(-.909,.878,n(23,8,3)))],X*k,flat=True)
        if self.far:return
        ring=[P(y,z,.017) for y,z in bevel([(.309,.248),(.823,.269),(.912,.549),(.807,.539),(.676,.452)],.086,n(3,1,1))]
        m.cap(GRILL,ring,X*k)
        m.sweep(TREAD,ring,.0075,n(5,4,3),True)
        m.grid(AERO,[[P(y,z,.015) for y,z in line] for line in [
            [(-.39,.206),(.174,.232),(.358,.264),(.675,.456),(.787,.54)],
            [(-.391,.195),(.166,.213),(.368,.245),(.694,.444),(.82,.545)],
            [(-.389,.189),(.18,.197),(.382,.22),(.74,.399),(.877,.556)]]],k*X,flat=True)
        m.grid(BODY,[[P(y,z,d) for y,z,d in line] for line in [
            [(.03,.224,.009),(.311,.283,.012),(.572,.421,.008),(.701,.529,.007),(.884,.705,.003)],
            [(.056,.224,.017),(.343,.273,.024),(.589,.403,.033),(.731,.536,.031),(.897,.697,.004)],
            [(.093,.222,.023),(.339,.247,.025),(.64,.416,.028),(.782,.531,.024),(.894,.683,.002)]]],k*X,flat=True)
        if self.hi:
            for j in range(8):
                z=.285+.031*j
                m.sweep(TREAD,[P(y,z,.024) for y in lin(.488+j*.046,.808+j*.012,6)],.0052,4)
            seal=[P(y,.609+.11*(y+.774),.003) for y in lin(-.817,.732,28)]
            m.sweep(BODY,seal,.0038,4)
            m.sweep(SATIN,[P(y,.137,.034) for y in lin(-.881,.885,19)],.0021,4)

def coach_for(name):
    return Evo(name) if name=='Huracan' else Coach(name)

def assemble(name):
    car=coach_for(name)
    b.ops.wm.read_factory_settings(use_empty=True)
    b.context.preferences.filepaths.save_version=0
    mats=[]
    for j,(key,swatch) in enumerate(palette):
        m=b.data.materials.new(key)
        m.diffuse_color=srgb(car.color if j==BODY else swatch)
        m.roughness=.183 if j in (BODY,GLASS,MIRROR,TINT,CHROME,RIM,BRIGHT) else .52
        m.metallic=.892 if j in (MIRROR,CHROME,RIM,STEEL,SATIN,BRIGHT,DISC) else (.34 if j==BODY else 0.)
        m.use_nodes=True
        bs=m.node_tree.nodes.get('Principled BSDF')
        if j==BODY:bs.inputs['Coat Weight'].default_value=.458
        if j==GLASS:
            bs.inputs['Transmission Weight'].default_value=.79
            bs.inputs['IOR'].default_value=1.49
        if j in (LAMP,TAIL,FOG,STOP,DIAL):
            bs.inputs['Emission Color'].default_value=m.diffuse_color
            bs.inputs['Emission Strength'].default_value=1.25
        mats.append(m)
    for lod in range(3):car.model(lod)
    counts=[]
    for m in car.parts:
        counts.append(sum(len(ix)-2 for ix in m.f))
        if not all(all(math.isfinite(c) for c in x) for x in m.v):raise ValueError('Non-finite '+m.name)
    print('COACH',name,'near',sum(counts[:-2]),'street',counts[-2],'horizon',counts[-1],'panels',len(counts),flush=True)
    if '--audit' in args:return
    group=[m.object(mats) for m in car.parts]
    shell,street,far=group[0],group[-2],group[-1]
    for obj in group:
        if obj in (street,far):
            obj.hide_set(True)
            obj.hide_render=True
    b.context.view_layer.objects.active=shell
    b.context.view_layer.update()
    if not '--lod-check' in args:
        b.ops.wm.save_as_mainfile(filepath=str(root/'Tools'/(name+'.blend')),compress=True)
    opaque=b.data.materials.new('Coachwork')
    transparent=b.data.materials.new('Glazing')
    for obj,part in zip(group,car.parts):
        obj.hide_set(False);obj.hide_render=False
        mesh=obj.data
        mesh.materials.clear()
        mesh.materials.append(opaque)
        if GLASS in part.ids:
            mesh.materials.append(transparent)
            mesh.polygons.foreach_set('material_index',array.array('i',(int(i==GLASS) for i in part.ids)))
        mesh.update()
    dest=root.parent/'Visual010' if '--lod-check' in args else out
    b.ops.export_scene.fbx(filepath=str(dest/(name+'.fbx')),axis_forward='-Z',axis_up='Y',bake_space_transform=True,bake_anim=False,object_types={'MESH'},use_mesh_modifiers=True,add_leaf_bones=False,use_custom_props=False)
    print('WROTE',name,(dest/(name+'.fbx')).stat().st_size,flush=True)

def export_fit(names):
    def F(x):return ('%.5f'%x).rstrip('0').rstrip('.')+'f'
    rows=[]
    for name in names:
        c=coach_for(name)
        seat=min(c.peak+.029,c.start+.614)+.55
        eye=(c.w*.386,min(c.roof-.205,c.h+.154),-seat)
        ports=c.pipes()
        # The FBX importer flips X. The runtime puts the eye in the LH seat.
        wiper=-math.degrees(atan2(c.roof-c.h-.019,c.peak-c.start))
        record=[c.r,c.plateRear,c.plateFront,c.plateZ,*eye,ports[0][0],ports[1][0] if len(ports)>1 else 0,ports[0][1],wiper,*c.mouth(*ports[0]),*(c.mouth(*ports[1]) if len(ports)>1 else (0,0,0,0))]
        rows.append('  new Fit('+','.join(map(F,record))+'), // '+name)
    (root/'Assets'/'CoachDimensions.cs').write_text("""// Generated by Tools/cars.py from the same stations used for the FBX surfaces.
using V=UnityEngine.Vector3;
public partial class Rivals {
 readonly struct Fit {
  public readonly float radius,tail,chin,seatDepth,exhaust,dual,height,windshield;
  public readonly V eye;
  public readonly UnityEngine.Vector4 pipeA,pipeB;
  public Fit(float r,float t,float c,float d,float x,float y,float z,float e,float extra,float h,float a,float u,float v,float w,float s,float i,float j,float k,float l){
   radius=r;tail=t;chin=c;seatDepth=d;eye=new V(-x,y,z);
   exhaust=e;dual=extra;height=h;windshield=a;
   pipeA=new UnityEngine.Vector4(u,v,w,s);pipeB=new UnityEngine.Vector4(i,j,k,l);
  }
 }
 static readonly Fit[] coachFit={
"""+'\n'.join(rows)+"""
 };
}
""",encoding='utf-8',newline='\n')

if __name__=='__main__':
    cars=[s[0] for s in specs]+list(civil_specs)
    if not ('--audit' in args or '--lod-check' in args):export_fit(cars)
    if "--fit-only" in args:cars=[]
    requested=[a for a in args if not a.startswith('--')]
    if requested:cars=requested
    for name in cars:
        if '--traffic-only' in args and name not in civil_specs:continue
        if '--sports-only' in args and name in civil_specs:continue
        assemble(name)
