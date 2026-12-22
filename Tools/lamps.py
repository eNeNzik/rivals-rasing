"""Extract the two lamp sockets from each original coach, in Unity local metres."""
import sys,pathlib
from statistics import median
sys.path.insert(0,str(pathlib.Path(__file__).resolve().parent))
from cars import coach_for as Coach,specs,civil_specs,LAMP,TAIL,STOP,root
def socket(car,face):
    m=car.shell;keys=(LAMP,) if face==1 else (TAIL,STOP)
    points={k for ix,key in zip(m.f,m.ids) if key in keys for k in ix}
    vs=[m.v[k] for k in points if -m.v[k].y*face>car.a*.54 and m.v[k].x>.35*car.w]
    if not vs:raise ValueError(car.name+' missing light')
    lateral=median(v.x for v in vs)
    near=[v for v in vs if abs(v.x-lateral)<.094]
    on=near or vs
    top=median(v.z for v in on)
    reach=max(v.y*(-face) for v in on)
    if not (.288<top<1.66 and .35<lateral<=1.1):raise ValueError(car.name+' geometry')
    return ','.join(f'{n:.5f}f' for n in (lateral,top,face*(reach+.025)))
rows=[]
for name in [s[0] for s in specs]+list(civil_specs):
    car=Coach(name)
    car.model(0)
    main=socket(car,1);tail=socket(car,-1)
    rows.append(f'  (new V({main}),new V({tail})), // {name}')
(root/'Assets'/'LampFit.cs').write_text('''// Measured from the luminous geometry by Tools/lamps.py
using V=UnityEngine.Vector3;
public partial class Rivals {
 static readonly (V head,V tail)[] lightPairs={
'''+'\n'.join(rows)+'''
 };
}
''',encoding='utf8',newline='\n')
print('FITTED LAMP PAIRS',len(rows))
