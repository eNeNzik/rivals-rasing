"""Background Blender dimensional checks for the articulated racing driver.
blender -b --factory-startup --python-exit-code 3 --python Tools/fittings.py
"""
import pathlib
import sys
from math import radians
from mathutils import Vector as V, Euler
from mathutils.bvhtree import BVHTree
sys.path.insert(0,str(pathlib.Path(__file__).resolve().parent))
from cars import coach_for, specs, civil_specs, lin, Z

def upper_surface(c):
    pts=[]
    faces=[]
    for y in lin(c.start,c.end,72):
        for u in lin(-1,1,32):
            i=len(pts)
            pts.append(c.D(y,u))
            if i>=33 and i%33:faces.append((i-34,i-33,i,i-1))
    return BVHTree.FromPolygons(pts,faces)

def clearance(roof,h):
    least=1.
    for yaw,pitch,roll in [(0,0,0),(-19,7,5),(19,7,-5),(-19,-3,5),(19,-3,-5)]:
        turn=Euler(tuple(map(radians,(pitch,roll,-yaw)))).to_matrix()
        for point in h.v:
            if point.z<.091:continue
            pos=h.origin+turn @ point
            hit=roof.ray_cast(V((pos.x,pos.y,.2)),Z,2.)[0]
            if hit is None:raise ValueError('seat outside cabin')
            least=min(least,hit.z-pos.z-.024)
    return least

def check(name):
    c=coach_for(name)
    c.model(0)
    parts={m.name:m for m in c.parts}
    wheels=[p.origin for k,p in parts.items() if k.startswith('Wheel')]
    assert len(wheels)==4 and all(abs(abs(p.y)-c.ax)<.0003 and abs(p.z-c.r)<.0003 for p in wheels)
    assert sum(len(ix)-2 for ix in parts['Occupant'].f)>0
    if c.civil:return
    gap=clearance(upper_surface(c),parts['Helmet'])
    rim=parts['Handwheel'].origin
    for k in ['L','R']:
        grip=parts['Grip'+k].origin
        assert abs((grip-rim).length-.171)<.003
    report=f'coach={name} headroom={gap*1000:.2f}mm'
    if name=='Huracan':
        tyre_centres=sorted(set(round(w.y,3) for w in wheels))
        wheelbase=tyre_centres[-1]-tyre_centres[0]
        # Body only excludes mirrors, with mirrors includes pods and stems.
        pts=[p+parts['Shell'].origin for p in parts['Shell'].v]
        width=2*max(abs(p.x) for p in pts)
        mirror=2*max(abs(p.x+m.origin.x) for m in c.parts if m.name.startswith('Mirror') for p in m.v)
        length=max(p.y for p in pts)-min(p.y for p in pts)
        height=max(p.z for p in pts)
        report+=f' l={length:.4f} w={width:.4f} h={height:.4f} mirrors={mirror:.4f} base={wheelbase:.4f}'
        for actual,want in zip((length,width,height,mirror,wheelbase),(4.52,1.933,1.165,2.236,2.62)):
            if abs(actual-want)>.025:errors.append((name,actual,want))
    print(report,flush=True)
    if gap<.004:errors.append((name,'clearance',gap))

errors=[]
for v in [s[0] for s in specs]+list(civil_specs):check(v)
if errors:raise ValueError(errors)
print('FITTINGS_PASS',len(specs),len(civil_specs))
