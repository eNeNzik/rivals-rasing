import bpy as b, math, pathlib, bmesh, sys
from math import pi,cos,sin
from mathutils import Vector
root=pathlib.Path(__file__).resolve().parents[1]
out=root/'Assets'/'Resources'
out.mkdir(exist_ok=True,parents=True)
def finish(o,mat,bevel=0):
    o.data.materials.append(mats[mat])
    if bevel:
        mod=o.modifiers.new('Edge','BEVEL'); mod.width=bevel;mod.segments=3;mod.harden_normals=True
        o.modifiers.new('Weighted normals','WEIGHTED_NORMAL')
    return o
def box(mat,x,y,z,w,l,h,bevel=.012,rot=(0,0,0)):
    b.ops.mesh.primitive_cube_add(size=1,location=(x,y,z))
    o=b.context.object
    o.dimensions=(w,l,h)
    b.ops.object.transform_apply(location=False,rotation=False,scale=True)
    o.rotation_euler=rot
    return finish(o,mat,min(bevel,min(w,l,h)*.43))
def cyl(mat,x,y,z,r,d,rot=(0,pi/2,0)):
    b.ops.mesh.primitive_cylinder_add(vertices=48,radius=r,depth=d,location=(x,y,z),rotation=rot)
    return finish(b.context.object,mat,min(.016,d*.25))
def tube(mat,pts,r,closed=False):
    curve=b.data.curves.new(mat,'CURVE')
    curve.dimensions='3D';curve.bevel_depth=r;curve.bevel_resolution=1;curve.use_fill_caps=True
    spl=curve.splines.new('POLY');spl.points.add(len(pts)-1)
    for pt,vec in zip(spl.points,pts):pt.co=(*vec,1)
    spl.use_cyclic_u=closed
    obj=b.data.objects.new(mat,curve);b.context.collection.objects.link(obj)
    obj.data.materials.append(mats[mat])
def badge(txt,y,z,size,mat):
    b.ops.object.text_add(location=(0,y,z),rotation=(pi/2,0,pi if y>0 else 0))
    g=b.context.object;g.data.body=txt;g.data.size=size;g.data.extrude=.002;g.data.align_x='CENTER';g.data.align_y='CENTER';g.data.resolution_u=4
    g.data.materials.append(mats[mat]);b.ops.object.convert(target='MESH')
def panel(mat,rings,smooth=True):
    n=len(rings[0]);faces=[]
    for k in range(1,len(rings)):
        for j in range(n):
            a=(k-1)*n+j;d=(k-1)*n+(j+1)%n
            faces.append((a,d,d+n,a+n))
    faces.extend([tuple(range(n)),tuple(range((len(rings)-1)*n,len(rings)*n))])
    mesh=b.data.meshes.new(mat);mesh.from_pydata([pt for row in rings for pt in row],[],faces)
    bm=bmesh.new();bm.from_mesh(mesh);bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]);bm.to_mesh(mesh);bm.free()
    if smooth:
        for f in mesh.polygons:f.use_smooth=len(f.vertices)==4
    obj=b.data.objects.new(mat,mesh);b.context.collection.objects.link(obj)
    return finish(obj,mat)
def shell():
    def width(y):
        u=y/a
        return (.923 if sport else .942)+(.092 if sport else .066)*math.exp(-((abs(y)-ax)/.61)**2)-nose*.67*abs(u)**8
    def belt(y):
        u=y/a
        return h+.032*u-.008*u*u-.87*dip*max(-u,0)**3+(.021 if sport else .013)*math.exp(-((abs(y)-ax)/.5)**2)
    def arc(y):
        return .155+math.sqrt(max(0,.435**2-(abs(y)-ax)**2))+.205*min(1,max(0,(.485-abs(abs(y)-ax))/.05))
    layers=[]
    for j in range(193):
        y=a*(j/96-1)
        w=width(y);top=belt(y);floor=arc(y)
        if floor>top-.066: floor=top-.066
        profile=[(.60,.15),(.70,floor),(.91,floor),(.961,floor+.018),(.98,floor+.046),(.974,floor+(top-floor)*.27),(.975,floor+(top-floor)*.42),(.987,floor+(top-floor)*.66),(.992,top-.146),(1,top-.10),(.999,top-.083),(.994,top-.069),(.984,top-.054),(.967,top-.035),(.942,top-.016),(.905,top-.003),(.84,top+.008),(.795,top+.012),(.728,top+.012),(.681,top+.008),(.606,top+.006),(.532,top+.009),(.491,top+.017),(.47,top+.019),(.41,top+.018),(.27,top+.019),(.12,top+.021),(.025,top+.021)]
        # Keep the arch lip concentric above the tyre, with no folded surfaces.
        profile=[(x,max(floor+.047,z) if 7<=i<=11 else z) for i,(x,z) in enumerate(profile)]
        if start+.06<y<end-.06:
            profile=[(x,min(z,h-.17) if x<.74 else z) for x,z in profile]
        layers.append([(w*x,y,z) for x,z in profile]+[(-w*x,y,z) for x,z in reversed(profile)])
    # Radius the bonnet and boot returns before closing the bumper skin.
    for end_sign in [-1,1]:
        border=layers[0 if end_sign<0 else -1]
        for j in range(1,8):
            u=j*pi/14
            lip=[]
            for x,y,z in border:
                k=min(1.,max(0.,(z-.44)/.19))
                radius=(.095 if sport else .076) if end_sign<0 else .052
                # Outer edge rolls down into the bumper instead of a sharp vertical cap.
                y+=end_sign*(.049*math.sin(u)*k+.003*(1-k)*math.sin(u))
                z-=radius*(1-cos(u))*k
                x*=1-.028*(1-cos(u))*k
                lip.append((x,y,z))
            if end_sign<0:layers.insert(0,lip)
            else:layers.append(lip)
    panel('Body',layers)
    # Curved roof, windshield and rear glass.
    def greenhouse(t):
        y=start+t*(end-start)
        m=peak
        if y<m: rise=max(0,(y-start)/(peak-start))**.91
        elif y>rear: rise=max(0,1-(y-rear)/(end-rear))**.89
        else:rise=1
        rise=1-(1-rise)**(1.83 if idx in [6,10] else 1.36)
        z=h+.025+(roof-h-.025)*rise+.024*math.sin(pi*t)
        return y,z,.859-(.208 if idx in (6,9,10,11) else .158)*rise
    cab=[];top=[];paths=[[],[]]
    for i in range(65):
        t=i/64;y,z,w=greenhouse(t)
        row=[(.805,h-.048),(.85,h+.007),(w+.064,z-.068),(w+.04,z-.037),(w,z-.023),(.90*w,z-.006),(.63*w,z+.009),(.19*w,z+.018)]
        cab.append([(x,y,v) for x,v in row]+[(-x,y,v) for x,v in reversed(row)])
        for j,s in enumerate((-1,1)):paths[j].append((s*(w+.008),y,z-.012))
        if peak-.08<=y<rear+.12:
            xw=w+.037
            row=[(xw,-.044),(xw,-.015),(xw-.012,.004),(xw*.86,.024),(xw*.6,.038),(.12,.046)]
            top.append([(x,y,z+v) for x,v in row]+[(-x,y,z+v) for x,v in reversed(row)])
    panel('Glazing',cab);panel('Body',top)
    # Cockpit, seat bolsters and upholstery visible through the tinted glass.
    box('Leather',0,(end+start)*.5,h-.109,1.68,end-start-.015,.19,.036)
    box('Metal',0,start+.22,h+.039,1.58,.365,.098,.041,(-.09,0,0))
    for side in (-1,1):
        xx=side*.405
        yc=(peak+rear)*.5+.07
        zz=roof-.28
        box('Leather',xx,yc,zz,.425,.146,.449,.061,(.167,0,0))
        for sign in (-1,1):
            box('Leather',xx+sign*.182,yc-.049,zz,.096,.19,.355,.034,(.16,0,sign*.22))
            tube('Brake',[(xx+sign*.173,yc-.143,zz-.071),(xx+sign*.167,yc-.127,zz+.085),(xx+sign*.127,yc-.053,zz+.141)],.003)
            cyl('Steel',xx+sign*.079,yc+.031,roof-.131,.007,.14,(0,0,0))
        box('Leather',xx,yc+.049,roof-.107,.242,.137,.161,.054,(.145,0,0))
    tube('Leather',[(-.4+.169*cos(i*pi/24),start+.564+.056*sin(i*pi/24),h+.046+.167*sin(i*pi/24)) for i in range(48)],.019,True)
    box('Metal',-.4,start+.56,h+.064,.127,.058,.085)
    box('Rubber',0,peak+.042,roof-.081,.249,.044,.072,.016)
    box('Glass',0,peak+.069,roof-.081,.216,.01,.054)
    tube('Metal',[(0,peak+.025,roof-.08),(0,peak+.01,roof+.012)],.013)
    for side in (-1,1):
        tube('Metal',[(side*.845,start+.115,h+.013),(side*.771,peak-.166,roof-.116),(side*.72,peak+.07,roof-.045),(side*.724,rear-.08,roof-.03),(side*.851,end-.14,h+.019)],.017)
        tube('Body',[(side*.865,end-.125,h+.006),(side*.826,end-.27,h+.106),(side*.735,rear+.023,roof-.044)],.049)
        if not hatch:tube('Rubber',[(side*.858,.1,h+.01),(side*.736,.107,roof-.041)],.023)
    for j in range(8):
        y=rear+.18+(end-rear-.28)*j/8
        yy,zz,ww=greenhouse((y-start)/(end-start))
        tube('Metal',[(k*ww/10,yy+.003,zz+.022-.026*(k/10)**2) for k in range(-9,10)],.00165)
    for path in paths:
        tube('Body',path,.028)
        tube('Body',[(x*.96,y,z-.052) for x,y,z in path[-(9 if hatch else 14):]],.075)
    for s in (-1,1):
        tube('Rubber',[(s*.858,y,h+.012) for y in [start+.1,0,end-.25,end-.11]],.017)
        if not sport:tube('Rubber',[(s*.854,.152,h),(s*.727,.152,roof-.005)],.034)
        for side in [-1,1]:
            seq=[]
            for j in range(37):
                t=j*pi/36;y=side*ax+.421*math.cos(t)
                seq.append((s*(width(y)*.979+.002),y,min(.354+.421*math.sin(t),belt(y)-.068)))
            tube('Body',seq,.015)
            tube('Rubber',[(x,y,z-.038) for x,y,z in seq],.022)
        tube('Rubber',[(s*.917,-ax+.41,.164),(s*.939,-.60,.177),(s*.938,.62,.177),(s*.93,ax-.4,.164)],.044)
        for y in ([-.84,min(.67,ax-.42)] if sport else [-.85,.157,ax-.43]):
            tube('Rubber',[(s*width(y)*k,y,v) for v,k in [(.183,.961),(.201,.982),(.33,.976),(.46,.978),(.64,.986),(belt(y)-.16,.993),(belt(y)-.106,1.002),(belt(y)-.061,.989)]],.0038)
        for y in ([.42] if sport else [.017,ax-.59]):
            box('Rubber',s*(width(y)-.016),y,h-.151,.013,.181,.027)
            box('Chrome',s*(width(y)-.007),y,h-.149,.012,.137,.017)
        if idx in [6,9,11]:
            tube('Rubber',[(s*.943,-.38,.285),(s*.966,.528,.389),(s*1.004,.875,.618)],.034)
        for i in range(3 if idx in [5,7,8] else 0):
            box('Rubber',s*.989,-ax+.49+i*.059,h-.195,.021,.034,.155,.009,(-.26,0,0))
        tube('Body',[(s*.83,-.866,h-.041),(s*.994,-.844,h+.092)],.043)
        box('Rubber',s*1.047,-.822,h+.107,.206,.183,.123,.047)
        box('Body',s*1.049,-.85,h+.144,.211,.147,.076,.033)
        box('Glass',s*1.049,-.727,h+.106,.172,.009,.077)
        # Mirror indicators, beltline trim, door sill and opening panel gaps.
        box('Lamp',s*1.06,-.923,h+.132,.134,.012,.012,.003)
        tube('Metal',[(s*(width(y)*.98),y,belt(y)-.035) for y in [start+i*(end-start)/18 for i in range(19)]],.005)
        tube('Rubber',[(s*width(y)*.69,y,belt(y)+.012) for y in [-a+.07+i*(-1.12+a)/18 for i in range(19)]],.005)
        box('Aero',s*.934,0,.168,.07,2*ax-.9,.083)
        if idx in (3,5,7,9,11): box('Brake',s*.972,0,.175,.014,2*ax-.91,.015,.002)
        if idx in (9,11):
            tube('Rubber',[(s*.938,.15,.22),(s*.975,.60,.611),(s*1.013,.844,.715)],.08)
            box('Metal',s*.966,.566,.46,.037,.26,.36,.016,(-.42,0,0))
            for j in range(5):box('Rubber',s*.993,.49+j*.03,.34+j*.054,.025,.212,.029)
    tube('Rubber',[(-.66,start+.08,h+.083),(-.25,start+.14,h+.121),(.06,start+.21,h+.154)],.012)
    tube('Rubber',[(.02,start+.08,h+.083),(.38,start+.16,h+.13),(.69,start+.21,h+.142)],.012)
    if idx in (0,3,5,7,11):
        for s in (-1,1):
            for i in range(6):
                y=-a+.48+.056*i
                box('Rubber',s*.357,y,belt(y)+.031,.135,.029,.016,.006,(.075,0,0))
    if idx in (0,5):
        box('Rubber',0,-a+.66,belt(-a+.66)+.037,.46,.217,.031,.022,(.08,0,0))
        box('Body',0,-a+.79,belt(-a+.79)+.051,.50,.417,.026,.009,(-.045,0,0))
    if idx in (9,11,10):
        for j in range(6):
            y=end-.22+.062*j
            box('Metal',0,y,belt(y)+.065,.92,.037,.031)
    # Separate wheel liners, swept shoulder crease and chrome sill surround.
    for side in (-1,1):
        for axle in (-ax,ax):
            arcpts=[(side*(width(axle+.409*cos(k*pi/46))*.979),axle+.409*cos(k*pi/46),.363+.404*sin(k*pi/46)) for k in range(47)]
            tube('Rubber',arcpts,.02)
        tube('Aero',[(side*.96,-ax+.45,.16),(side*.978,-.6,.143),(side*.977,.46,.144),(side*.977,ax-.38,.19)],.031)
        tube('Chrome' if idx in (0,2,8,10) else 'Metal',[(side*.857,start+.14,h+.015),(side*.86,.32,h+.019),(side*.856,end-.12,h+.05)],.009)
        tube('Metal',[(side*(width(t)*.991),t,belt(t)-.12) for t in [(-ax+.52)+u*(2*ax-1.04)/30 for u in range(31)]],.007)
        for j in range(6):
            box('Lens',side*(.594+.032*j),a+.052,h-.183,.021,.011,.023,.004)
        tube('Aero',[(side*.89,-a+.25,.153),(side*.887,-a+.034,.135),(side*.66,-a-.083,.142),(side*.45,-a-.098,.141),(side*.02,-a-.093,.151)],.023)
        # Black trim strips curve up to the lower rear valance.
        tube('Rubber',[(side*.841,a-.047,.36),(side*.74,a+.066,.362),(side*.52,a+.074,.318),(side*.3,a+.09,.322)],.017)
        box('Lens',side*.69,a+.034,.39,.229,.043,.038,.012)
        if idx in (1,4,7,10):
            box('Body',side*.324,a-.063,h+.042,.658,.13,.047,.019,(-.08,0,0))
    if idx not in (1,9,11):
        box('Body',0,rear-.11,roof+.062,.068,.152,.038,.022,(.22,0,0))
    # Lower intakes, splitter, projector housings and model-specific daytime running lights.
    z0=h-dip-(.06 if idx in (1,9,11) else .111)
    f=-a
    def ring(mat,x,y,z,r,thick):
        tube(mat,[(x+cos(i*pi/20)*r,y,z+sin(i*pi/20)*r) for i in range(40)],thick,True)
    def front(mat,coords,r=.012):
        tube(mat,[(s*x,f-.085,z) for x,z in coords],r)
    box('Aero',0,f+.034,.148,1.81,.219,.047,.02)
    box('Metal',0,f-.074,.151,1.64,.028,.019)
    gw=[.55,.51,.56,.54,.536,.48,.523,.512,.51,.575,.436,.48][idx]
    box('Rubber',0,f-.009,.349,gw*2,.107,.275,.046)
    # Extruded hexagonal grille cells with a recessed black backing.
    vs=[];fs=[]
    for row in range(7):
        for j in range(-14,15):
            X=(j+.5*(row%2))*.039;Z=.236+row*.035
            if abs(X)>gw-.04: continue
            base=len(vs)
            for radius,dy in [(.023,-.071),(.019,-.071),(.019,-.056)]:
                for k in range(6):
                    t=pi*(k+.5)/3;vs.append((X+radius*cos(t),f+dy,Z+radius*sin(t)))
            for k in range(12):
                n=k+1 if k%6!=5 else k-5
                fs.append((base+k,base+n,base+n+6,base+k+6))
    mesh=b.data.meshes.new('Grille');mesh.from_pydata(vs,[],fs)
    grille=b.data.objects.new('Grille',mesh);b.context.collection.objects.link(grille);finish(grille,'Mesh')
    if idx in (0,2,3,5,7,8,9):
        box('Metal',0,f-.086,z0-.088,.14,.009,.058)
        badge(['S R T','','GTI','R','','STI','','GT','M','V10','',''][idx],f-.095,z0-.088,.041,'Chrome')
    if idx in (0,2,3,5,7,9):
        box('Rubber',0,f-.009,z0-.092,1.687,.115,.193,.04)
        for j in range(4):box('Metal',0,f-.07,z0-.138+j*.039,.84,.01,.009,.002)
        if idx in [2,3]:box('Brake',0,f-.081,z0-.038,1.52,.016,.019)
    for s in (-1,1):
        box('Rubber',s*.729,f-.014,.351,.264,.125,.226,.041,(0,s*(.21 if sport else 0),0))
        for j in range(4):
            box('Metal',s*.729,f-.081,.283+j*.041,.178,.012,.01,.003)
        if idx==8:
            box('Rubber',s*.182,f-.015,.486,.349,.151,.503,.072)
            for j in range(5): box('Rim',s*(.054+.062*j),f-.093,.48,.01,.016,.386)
        if idx==10:
            cyl('Rubber',s*.645,f-.019,z0-.048,.136,.113,(pi/2,0,0))
            ring('Lamp',s*.645,f-.085,z0-.048,.113,.012)
            for k in [-1,1]:
                for l in [-1,1]:box('Lamp',s*.645+k*.046,f-.088,z0-.048+l*.04,.043,.009,.024)
        else:
            box('Rubber',s*.641,f-.012,z0-.089,.445,.109,.154,.038,(0,s*(.045 if idx<6 else -.115),0))
            for k in range(2 if idx in [0,2,5,8] else 1):
                x=s*(.686-.126*k)
                cyl('Rim',x,f-.071,z0-.092,.046,.014,(pi/2,0,0))
                cyl('Glass',x,f-.082,z0-.092,.036,.013,(pi/2,0,0))
                ring('Lamp',x,f-.091,z0-.092,.03,.008)
            if idx==11:
                front('Lamp',[(.432,z0-.127),(.72,z0-.063),(.82,z0-.111)])
                front('Lamp',[(.72,z0-.063),(.775,z0-.013)])
            elif idx==7:
                for j in range(3):front('Lamp',[(.47+j*.044,z0-.13),(.52+j*.044,z0-.038)],.01)
            elif idx==1:
                front('Lamp',[(.428,z0-.135),(.538,z0-.12),(.619,z0-.069),(.808,z0-.018)])
            elif idx in [4,6,9]:
                front('Lamp',[(.451,z0-.065),(.816,z0-.018),(.776,z0-.132),(.682,z0-.152)])
            else:front('Lamp',[(.456,z0-.042),(.799,z0-.031),(.814,z0-.114),(.751,z0-.149),(.573,z0-.144)])
        if idx!=10:
            tube('Chrome',[(s*.398,f-.063,z0-.171),(s*.792,f-.066,z0-.17),(s*.842,f-.061,z0-.072)],.006)
        for j in range(4):
            box('Metal',s*(.623+j*.059),-a-.077,.345,.012,.017,.154,.003,(0,s*.11,0))
        tube('Aero',[(s*.015,-a-.08,.193),(s*.53,-a-.082,.183),(s*.577,-a-.074,.207),(s*.763,-a-.06,.219)],.013)
    # Wraparound bumper and front valance. Long spans are split below before shaping.
    for s in (-1,1):
        if idx not in (1,9,11):tube('Body',[(s*.518,-a-.074,.221),(s*.567,-a-.074,.439),(s*.669,-a-.073,.478),(s*.803,-a-.072,.481)],.023)
        box('Lamp',s*.73,-a-.09,.264,.148,.01,.016,.004)
        tube('Metal',[(s*.603,a+.018,.358),(s*.731,a+.029,.336),(s*.858,a+.022,.373)],.009)
        if idx in (0,7,8):
            tube('Metal',[(s*.145,-a+.037,belt(-a+.037)+.036),(s*.145,-a+.42,belt(-a+.42)+.039),(s*.145,-a+.99,belt(-a+.99)+.037),(s*.145,start-.05,belt(start-.05)+.034)],.007)
    # Form a continuous cut line around the trunk and its recessed license frame.
    for side in (-1,1):
        cut=[]
        for j in range(20):
            y=end+(a-end)*j/19
            cut.append((side*(.599-.036*j/19),y,belt(y)+.009))
        tube('Rubber',cut,.004)
        tube('Rubber',[(side*.842,a+.008,h-.249),(side*.77,a+.008,h-.285),(side*.65,a+.008,h-.414),(side*.483,a+.008,h-.451),(side*.01,a+.008,h-.451)],.004)
        tube('Body',[(side*.85,a+.02,.46),(side*.743,a+.038,.428),(side*.44,a+.042,.408),(side*.03,a+.048,.405)],.018)
        box('Metal',side*.665,a+.029,.353,.356,.047,.083,.017)
        for k in range(8):
            box('Rubber',side*(.51+k*.045),a+.058,.353,.009,.014,.065,.002,(0,side*.241,0))
        for k in range(3):
            cyl('Metal',side*(.287+k*.221),a+.017,.464,.012,.009,(pi/2,0,0))
        if not hatch:
            box('Chrome',side*.124,a+.043,h-.274,.062,.034,.018,.003)
    box('Carbon',0,a+.023,.267,.91,.181,.132,.023)
    for k in range(-3,4):box('Metal',k*.115,a+.05,.201,.017,.198,.132,.004,(-.18,0,0))
    # Upper grille reveal, bumper crease and wraparound headlamp lens brows.
    for side in [-1,1]:
        tube('Body',[(side*(.014+j*.022),-a-.082,z0+.006+.014*(j/19)**2) for j in range(20)],.012)
        tube('Metal',[(side*(.015+.045*j),-a-.07,.199+.024*(j/17)**3) for j in range(18)],.008)
        tube('Rubber',[(side*.849,-a+.023,.461),(side*.891,-a+.185,.483),(side*.933,-a+.312,.521)],.006)
        if idx in (1,4,6,9,11):
            rows=[]
            for j in range(22):
                t=j/21;xx=.452+t*.42
                yy=-a-.071+.18*t*t
                zz=z0-.119+.159*t
                hh=.03+.049*math.sin(pi*t)
                rows.append([(side*xx,yy-.018,zz-hh),(side*xx,yy-.024,zz+hh*.62),(side*xx,yy+.03,zz+hh),(side*xx,yy+.12,zz+hh*1.15),(side*xx,yy+.08,zz-hh)])
            panel('Metal',rows)
            tube('Lamp',[(side*(.452+t*.42),-a-.105+.18*t*t,z0-.098+.163*t+.014*sin(t*pi)) for t in [j/21 for j in range(22)]],.009)
            tube('Chrome',[(side*(.452+t*.42),-a-.093+.18*t*t,z0-.14+.16*t) for t in [j/21 for j in range(22)]],.006)
            tube('Lamp',[(side*.721,-a+.013,z0+.031),(side*.821,-a+.098,z0+.018),(side*.818,-a+.002,z0+.051)],.006)
        else:
            tube('Metal',[(side*(.405+.448*j/20),-a-.096,z0-.004+.014*sin(j*.16)) for j in range(21)],.009)
        for j in range(5):
            tube('Lens',[(side*(.815+.007*j),a+.049,h-.162),(side*(.87+.008*j),a-.05,h-.144),(side*(.89+.007*j),a-.17,h-.092)],.006)
    if idx in (9,11):
        # angular bumper tunnels and lower carbon canards
        for side in (-1,1):
            tube('Body',[(side*.373,f-.088,.432),(side*.604,f-.121,.213),(side*.728,f-.127,.182)],.026)
            tube('Aero',[(side*.313,f-.108,.182),(side*.753,f-.124,.164),(side*.848,f-.081,.209)],.021)
            for k in range(5):
                tube('Metal',[(side*(.492+k*.039),f-.096,.376),(side*(.621+k*.032),f-.112,.222)],.008)
    # Recessed sill joint, light projector reflectors and side repeaters
    for side in (-1,1):
        for j in range(9):
            box('Steel',side*(.56+.021*j),-a-.089,z0-.128,.009,.003,.011,.001)
        tube('Carbon',[(side*(width(y)*.975),y,.203+.008*sin(y*3)) for y in [(-ax+.51)+j*(2*ax-1.02)/20 for j in range(21)]],.004)
        for j in range(6):
            box('Mesh',side*.775,a+.034,.33+j*.012,.147,.017,.004,0)
        box('Lens',side*(width(-ax-.42)*.97),-ax-.42,.52,.014,.104,.021,.004)
    # Rear glass, spoiler, deck lid and three-dimensional tail lamps.
    wing=idx in [3,5,6,7,11]
    if wing or idx in (0,4,8,9):
        lift=.162 if wing else .061
        for s in (-1,1):
            box('Metal',s*.54,a-.162,h+.048,.048,.151,lift+.008,.012,(.19,0,0))
            if wing:box('Metal',s*.894,a-.131,h+lift,.022,.265,.105)
        box('Aero',0,a-.131,h+lift,1.80 if wing else 1.641,.221,.045,.02,(-.104,0,0))
    if not hatch:box('Tail',0,end-.22,h+.216,.42,.027,.019)
    z=h-.143
    if idx in (0,3,7,9,10,11):
        box('Rubber',0,a+.006,z,1.692,.083,.219,.029)
    if idx in (9,10): box('Tail',0,a+.055,z+.035,1.56,.013,.026)
    def back(points,r=.014):
        tube('Tail',[(s*x,a+.062,z+dz) for x,dz in points],r)
    for s in (-1,1):
        if idx not in (0,3,7,9,10,11):
            box('Rubber',s*.604,a+.004,z,.506,.097,.177,.041)
        if idx==0:
            back([(0,.073),(.745,.073),(.785,.055),(.796,.023),(.794,-.046),(.766,-.079),(.395,-.079),(.324,-.049),(0,-.049)])
            for j in range(9): box('Brake',s*(.419+.04*j),a+.05,z,.019,.024,.065,.005)
        elif idx in (1,6):
            ring('Tail',s*.667,a+.063,z,.078,.018)
            ring('Brake',s*.667,a+.061,z,.041,.009)
            back([(.755,.022),(.841,.06)],.021)
            back([(.38,.016),(.57,-.015)],.011)
        elif idx==7:
            for j in range(3):
                x=.44+.134*j
                back([(x,-.078),(x+.041,.002),(x+.014,.078)],.032)
        elif idx==11:
            for j in range(3):
                x=.31+.163*j
                back([(x,.064),(x+.088,0),(x,-.052)],.014)
                back([(x+.088,0),(x+.147,0)],.014)
        elif idx in (2,4,5,8):
            back([(.362,.022),(.764,.064),(.827,.042),(.817,-.052),(.558,-.044)])
            for j in range(6): box('Tail',s*(.553+j*.037),a+.055,z+.009,.017,.016,.047,.004)
        else:
            back([(.386,.032),(.788,.063),(.827,-.014),(.785,-.05),(.689,-.052)])
            for j in range(7):back([(.49+.042*j,.012),(.455+.042*j,-.031)],.008)
        box('Tail',s*.779,a+.05,.41,.153,.021,.023)
        tube('Rubber',[(s*.831,a+.007,h-.018),(s*.842,a+.007,h-.25),(s*.608,a+.007,h-.31),(s*.562,a+.007,.413)],.006)
    badge(['D O D G E','MX - 5','GTI','TYPE R','GR 86','WRX','370 Z','GT','M 4','R 8','911','E V O'][idx],a+.073,z-(.011 if idx!=10 else .025),.055 if idx==0 else .077,'Rim')
    box('Aero',0,a-.027,.236,1.732,.192,.201,.042)
    exhaust=[-.715,-.567,.567,.715] if idx in (0,5,7,8,10,11) else [-.641,.641] if idx!=3 else [-.166,0,.166]
    for x in exhaust:
        cyl('Chrome',x,a+.041,.257,.072,.136,(pi/2,0,0));cyl('Rubber',x,a+.113,.257,.058,.012,(pi/2,0,0))
        ring('Metal',x,a+.12,.257,.046,.005)
    for x in [-.393,-.283,.283,.393]:box('Rubber',x,a-.007,.179,.022,.261,.139)
    # Recessed rear camera, reverse optics and two asymmetric trim inserts.
    box('Rubber',0,a+.065,h-.264,.087,.035,.026,.005)
    ring('Steel',0,a+.086,h-.264,.009,.002)
    for s in (-1,1):
        box('Metal',s*.77,a+.049,.387,.181,.026,.049,.008)
        for k in range(9):
            box('Lens' if k%2 else 'Tail',s*(.7+.017*k),a+.068,.389,.011,.006,.02,.002)
        for j in range(2):
            xx=s*(.362+j*.265)
            ring('Metal',xx,a+.042,.456,.014,.0025)
        # Repeated diffuser blades are level with the lower surface.
        for n in range(4):
            xx=s*(.069+.074*n)
            tube('Steel',[(xx,a+.069,.185),(xx,a+.084,.151),(xx,a+.033,.129)],.004)
        for j in range(4):
            tube('Mesh',[(s*(.384+k*.018),a+.061,.296+j*.013+.005*sin(k*.9)) for k in range(9)],.004)
        # Window weather seals and high-mounted rear-quarter outlines.
        tube('Metal',[(s*(w*.99),y,z-.008) for y,z,w in [greenhouse(.1+.81*j/36) for j in range(37)]],.006)
        tube('Chrome' if idx in (0,8,10) else 'Rubber',[(s*.861,start+.163+k*(end-start-.39)/30,h+.026) for k in range(31)],.004)
        tube('Steel',[(s*(1.046+.091*cos(k*pi/18)),-.721,h+.105+.04*sin(k*pi/18)) for k in range(36)],.002,True)
        # Thin painted shoulders following the exact bonnet surface.
        strip=[-a+.12+k*(a+start-.19)/35 for k in range(36)]
        tube('Body',[(s*.475*width(y),y,belt(y)+.018) for y in strip],.006)
        for k in range(6):
            yy=start-.107-.026*k
            tube('Mesh',[(s*(.19+.147*t/8),yy,belt(yy)+.021) for t in range(9)],.004)
        for k in range(3):
            yy=-ax+.522+.055*k
            tube('Metal',[(s*width(yy)*.997,yy,belt(yy)-.103),(s*width(yy)*.992,yy+.026,belt(yy)-.147)],.008)
        # Cluster, seat seams, buckles and dashboard air outlets.
        box('Brake',s*.162,(peak+rear)*.5-.061,h+.008,.039,.051,.028,.005)
        for sign in (-1,1):
            tube('Steel',[(s*.405+sign*(.126-.02*sin(j*pi/14)),(peak+rear)*.5-.026-.025*j/14,roof-.379+.22*j/14) for j in range(15)],.002)
        for k in range(5):box('Steel',s*.576,start+.406,h+.04+.009*k,.122,.007,.003,0)
        ring('Steel',-.4+.077*s,start+.418,h+.096,.061,.003)
        for k in range(9):
            theta=.3+k*.315
            box('Lamp',-.4+.077*s+.052*cos(theta),start+.425,h+.096+.052*sin(theta),.005,.004,.004,0)
    # Roof antenna and fuel door flush with the rear fender.
    if idx not in (1,9,11):
        yy,zz,ww=greenhouse((rear-start-.13)/(end-start))
        panel('Body',[[(x,yy+v,zz+.042+dz) for x,dz in [(-w,0),(-w*.6,z*.71),(0,z),(w*.6,z*.71),(w,0)]] for v,w,z in [(-.09,.011,.002),(-.015,.031,.024),(.039,.022,.066),(.063,.01,.052),(.079,.008,.002)]])
    sy=ax-.028
    tube('Metal',[(width(y)*.998,y,belt(y)-.101+.051*sin(k*pi/20)) for k in range(40) for y in [sy+.076*cos(k*pi/20)]],.003,True)
def merge(group,name,center):
    b.ops.object.select_all(action='DESELECT')
    for o in group:o.select_set(True)
    b.context.view_layer.objects.active=group[0]
    b.ops.object.convert(target='MESH');b.ops.object.join()
    o=b.context.object;o.name=name
    b.context.scene.cursor.location=center
    b.ops.object.origin_set(type='ORIGIN_CURSOR')
    b.ops.object.transform_apply(location=False,rotation=True,scale=True)

specs=[["Charger","Dodge Charger","SRT Hellcat",0,48,6.55,1,"F54616",2.54,1.52,0.99,1.45,1,5],["Mazda","Mazda MX-5","RF",0,45,6.05,1.09,"CF1936",1.96,1.16,0.852,1.21,0.89,8],["Golf","Volkswagen Golf","GTI",3800,50,6.8,1.08,"E2E9EB",2.12,1.31,0.994,1.47,0.924,5],["Civic","Honda Civic","Type R",5600,52,7.15,1.09,"197EF5",2.29,1.36,0.966,1.412,0.938,10],["GR86","Toyota GR86","GT",7000,53,7.45,1.13,"FC6024",2.13,1.3,0.897,1.274,0.921,7],["WRX","Subaru WRX","STI",9200,55,7.82,1.1,"1C46CB",2.28,1.342,0.99,1.45,0.947,9],["Z370","Nissan 370Z","Nismo",11800,57,8.16,1.11,"E4B429",2.18,1.275,0.918,1.29,0.955,6],["Mustang","Ford Mustang","GT",14200,60,8.7,1.04,"26463C",2.39,1.36,0.965,1.338,0.985,5],["M4","BMW M4","Competition",17400,62,9.1,1.1,"32A578",2.38,1.43,0.95,1.35,0.981,8],["R8","Audi R8","V10",21500,66,9.8,1.12,"AAADB9",2.17,1.33,0.827,1.19,1.01,5],["Carrera","Porsche 911","Carrera S",25500,68,10.15,1.16,"2E92E4",2.235,1.23,0.87,1.25,0.967,10],["Huracan","Lamborghini Huracán","EVO",32000,72,10.8,1.13,"B5E322",2.215,1.312,0.803,1.128,1.025,5]]
for idx,(name,display,trim,price,speed,power,handling,color,a,ax,h,roof,sx,spokes) in enumerate(specs):
    if '--traffic-only' in sys.argv:break
    if '--race-from' in sys.argv and idx<int(sys.argv[sys.argv.index('--race-from')+1]):continue
    if '--race-to' in sys.argv and idx>=int(sys.argv[sys.argv.index('--race-to')+1]):break
    sport=idx not in (0,2,3,5)
    hatch=idx in (2,3)
    start,peak,rear,end,nose,dip=[
        (-1.235,-.3,.72,1.745,.063,.096),(-.848,.061,.648,1.189,.153,.123),
        (-1.30,-.52,1.335,1.907,.055,.077),(-1.31,-.423,.846,2.036,.087,.115),
        (-1.03,-.164,.62,1.727,.114,.119),(-1.25,-.407,.838,1.701,.069,.082),
        (-1.005,.016,.415,1.837,.141,.126),(-1.03,-.097,.617,1.974,.064,.093),
        (-1.15,-.21,.724,1.904,.083,.078),(-1.447,-.33,.417,1.65,.121,.103),
        (-.955,-.17,.387,1.927,.146,.114),(-1.563,-.276,.336,1.61,.116,.158)][idx]
    b.ops.wm.read_factory_settings(use_empty=True)
    mats={}
    for key,c in dict(Glazing=(.16,.24,.29),Leather=(.065,.05,.05),Steel=(.33,.33,.36),Carbon=(.02,.025,.03),Mesh=(.055,.06,.065),Aero=(.04,.06,.09),Chrome=(.69,.72,.76),Tire=(.015,.017,.018),Lens=(.18,.02,.015),Metal=(.06,.07,.09),Body=(.05,.55,.78) if sport else (.92,.21,.02),Glass=(.035,.08,.12),Rubber=(.012,.015,.021),Rim=(.32,.35,.4),Lamp=(.85,.96,1),Tail=(1,.01,.02),Brake=(.85,.12,.012)).items():
        m=b.data.materials.new(key);m.diffuse_color=(*c,1);mats[key]=m
    mats['Body'].diffuse_color=tuple(int(color[i:i+2],16)/255 for i in [0,2,4])+(1,)
    for key,mat in mats.items():
        mat.use_nodes=True
        bsdf=mat.node_tree.nodes.get('Principled BSDF')
        bsdf.inputs['Base Color'].default_value=mat.diffuse_color
        bsdf.inputs['Metallic'].default_value=.92 if key in ['Chrome','Rim','Steel'] else .48 if key=='Body' else .03
        bsdf.inputs['Roughness'].default_value=.21 if key in ('Body','Chrome','Rim','Glass','Glazing') else .47
        if key=='Body':bsdf.inputs['Coat Weight'].default_value=.87
        if key=='Glazing':bsdf.inputs['Transmission Weight'].default_value=.86
    shell()
    merge(list(b.context.scene.objects),'Shell',(0,0,0))
    body=b.context.object
    bm=bmesh.new();bm.from_mesh(body.data)
    edges=[e for e in bm.edges if e.calc_length()>.39 and all(abs(v.co.y)>a-.215 for v in e.verts)]
    bmesh.ops.subdivide_edges(bm,edges=edges,cuts=6,use_grid_fill=True)
    for v in bm.verts:
        x,y,z=v.co
        taper=min(1,max(0,(abs(y)-a+.53)/.51))
        taper=taper*taper*(3-2*taper)
        curv=(.258 if sport else .173) if y<0 else .174
        # Pinch nose and pull in the rocker panels while keeping the wheel wells round.
        v.co.x*=1-.045*taper*abs(x)**2
        if abs(y)>a-.36:
            v.co.y+=(1 if y>0 else -1)*taper*(.053*math.exp(-((z-.427)/.09)**2)-.044*math.exp(-((z-.20)/.09)**2))
        if abs(y)<ax-.48 and z<h-.135:
            v.co.x*=1-.021*math.sin(pi*(max(.152,z)-.152)/h)**2
        if y<-ax and z>.38:
            if idx in (9,11):v.co.z-=.099*taper*max(0,1-x*x*1.52)*min(1,max(0,(z-.408)*4.9))
            v.co.z-=taper*(.07 if idx in (9,11,1,4) else .031)*min(1,(z-.38)*3)
        if y>ax and z>.44:v.co.z+=.036*taper*(1-x*x)
        v.co.y-=(1 if y>0 else -1)*taper*(curv*x*x+max(0,.33-z)*.14)
    bmesh.ops.triangulate(bm,faces=[f for f in bm.faces if len(f.verts)>4])
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]);bm.to_mesh(body.data);bm.free()
    body.scale.x=sx
    b.ops.object.transform_apply(location=False,rotation=False,scale=True)
    # The nickname plate is supplied by the game. Add only flat dark mounts AFTER
    # shaping the body so that a 455 x 115 x 14 mm plate stays flush on every car.
    rear_offset=(.094,.132,.094,.094,.112,.094,.109,.094,.098,.136,.124,.142)[idx]
    mounts=[]
    for sign,z,offset in [(-1,.368,.167),(1,h-.314,rear_offset)]:
        face=offset-.006
        back=-.022
        mounts.append(box('Rubber',0,sign*(a+(face+back)*.5),z,.484,face-back,.139,.008))
    merge([body]+mounts,'Shell',(0,0,0))
    for s in (-1,1):
        for f in (-1,1):
            prev=set(b.context.scene.objects)
            y=f*ax
            x=.844*sx
            # Radial tyre with rounded shoulders, bead, sidewall bulge and longitudinal rain channels.
            profile=[(-.149,.267),(-.158,.31),(-.148,.345),(-.13,.365),(-.105,.37)]
            for u in (-.084,-.035,.014,.063):
                profile.extend([(u-.006,.37),(u-.004,.36),(u+.004,.36),(u+.006,.37)])
            profile.extend([(.077,.369),(.092,.361),(.103,.345),(.111,.316),(.105,.288),(.101,.269),(.078,.261),(-.137,.261)])
            vs=[];fs=[];n=len(profile)
            for j in range(72):
                t=j*pi/36
                for k,(u,r) in enumerate(profile):
                    vs.append((s*(x+u),y+r*cos(t),.37+r*sin(t)))
                    m=(j+1)%72
                    fs.append((j*n+k,j*n+(k+1)%n,m*n+(k+1)%n,m*n+k))
            mesh=b.data.meshes.new('Radial');mesh.from_pydata(vs,[],fs)
            for face in mesh.polygons:face.use_smooth=True
            tyre=b.data.objects.new('Radial',mesh);b.context.collection.objects.link(tyre);finish(tyre,'Tire')
            cyl('Metal',s*(x+.012),y,.37,.269,.023)
            cyl('Steel',s*(x+.046),y,.37,.205,.014)
            for radius in (.201,.167,.091,.258,.271,.286,.312,.352):
                u=.053 if radius<.25 else .109 if radius<.334 else .099
                tube('Steel' if radius<.25 else 'Rim' if radius<.28 else 'Rubber',[(s*(x+u),y+radius*cos(i*pi/40),.37+radius*sin(i*pi/40)) for i in range(80)],.002 if radius>.28 else .004,True)
            for radius in [.181,.153]:
                for k in range(28):
                    t=k*pi/14+radius*6
                    box('Rubber',s*(x+.054),y+radius*cos(t),.37+radius*sin(t),.003,.009,.009,0,(t,0,0))
            box('Brake',s*(x+.067),y+.167,.37,.023,.064,.163,.011)
            for j in range(spokes):
                t=2*pi*j/spokes
                for branch in [-1,1] if spokes<8 else [0]:
                    rows=[]
                    for v in range(13):
                        u=v/12;r=.046+.22*u
                        phi=t+.086*sin(pi*u)+branch*(.06+.15*u**1.5)
                        ww=(.017 if branch else .025)-u*.008+.006*sin(2*pi*u)
                        face=.087+.016*u-.012*sin(u*pi)
                        rows.append([(s*(x+face+d),y+r*cos(phi)-w*sin(phi),.37+r*sin(phi)+w*cos(phi)) for d,w in [(0,-ww),(.002,-ww*.78),(.002,ww*.78),(0,ww),(-.014,ww),(-.014,-ww)]])
                    panel('Rim',rows)
                    tube('Chrome',[(s*(x+.09+.016*v/12-.012*sin(v/12*pi)),row[1][1],row[1][2]) for v,row in enumerate(rows)],.0016)
            for k in range(36):
                angle=k*pi/18
                tube('Rubber',[(s*(x-.132+u*.099),y+.371*cos(angle+(.04 if u==1 else 0)),.37+.371*sin(angle+(.04 if u==1 else 0))) for u in range(3)],.0036)
            for k in range(16):
                t=k*pi/8
                box('Steel',s*(x+.104),y+.244*cos(t),.37+.244*sin(t),.004,.006,.009,.001,(t,0,0))
            tube('Metal',[(s*(x+.107),y+.228+k*.004,.37-.066) for k in range(7)],.005)
            for rad in [.036,.066,.236]:
                tube('Chrome',[(s*(x+.103),y+rad*cos(k*pi/30),.37+rad*sin(k*pi/30)) for k in range(60)],.0014,True)
            cyl('Rubber',s*(x+.081),y,.37,.068,.018)
            cyl('Rim',s*(x+.095),y,.37,.036,.014)
            for j in range(5):
                t=2*pi*j/5
                cyl('Rim',s*(x+.098),y+.049*cos(t),.37+.049*sin(t),.008,.009)
            merge(list(set(b.context.scene.objects)-prev),'Wheel'+('F' if f<0 else 'R')+('L' if s<0 else 'R'),(s*x,y,.37))
    for obj in b.context.scene.objects:
        bm=bmesh.new();bm.from_mesh(obj.data)
        bmesh.ops.triangulate(bm,faces=[f for f in bm.faces if len(f.verts)>3])
        bm.to_mesh(obj.data);bm.free()
    b.context.preferences.filepaths.save_version=0; b.ops.wm.save_as_mainfile(filepath=str(root/'Tools'/(name+'.blend')))
    b.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),axis_forward='-Z',axis_up='Y',bake_space_transform=True,bake_anim=False,object_types={'MESH'},use_mesh_modifiers=True)
    print('TRIANGLES',sum(len(p.vertices)-2 for obj in b.context.scene.objects for p in obj.data.polygons));print('MODEL',name,[(o.name,tuple(round(v,3) for v in o.dimensions)) for o in b.context.scene.objects])







# Autonomous traffic. To regenerate these ten meshes without touching the players' cars,
# pass -- --traffic-only after the path to this script on Blender's command line.
# Half-length, half-width, axle offset, belt height, roof height, and the four
# longitudinal stations of the glasshouse, in metres. Blender forward is -Y.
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
    'Taxi':     (2.39, .955, 1.36, .972, 1.51, -1.31, -.47, .92, 1.63)
}
civil_colors = {
    'Body':(.24,.43,.68), 'Glass':(.022,.049,.09), 'Rubber':(.019,.021,.027),
    'Plate':(.8,.82,.78), 'Lamp':(.79,.95,1), 'Tail':(1,.018,.008),
    'Rim':(.47,.52,.57),'Brake':(1,.44,.01)
}

class TrafficMesh:
    """Batch geometry into one mesh per moving part with shared material slots."""
    def __init__(self):
        self.vertices=[]
        self.faces=[]
        self.labels=[]
        self.rounded=[]

    def face(self,material,points,smooth=False):
        self.faces.append(tuple(points))
        self.labels.append(material)
        self.rounded.append(smooth)

    def loft(self,material,sections,smooth=False):
        n=len(sections[0])
        base=len(self.vertices)
        for i,row in enumerate(sections):
            assert len(row)==n
            self.vertices.extend(row)
            if not i:continue
            for j in range(n):
                u=base+(i-1)*n+j
                v=base+(i-1)*n+(j+1)%n
                label=material(i,j) if callable(material) else material
                self.face(label,(u,v,v+n,u+n),smooth and i>1 and i<len(sections)-1)
        label=material(0,0) if callable(material) else material
        self.face(label,range(base+n-1,base-1,-1))
        self.face(label,range(len(self.vertices)-n,len(self.vertices)))

    def block(self,material,x,y,z,dx,dy,dz):
        self.loft(material,[[(x+i*dx*.5,y+j*dy*.5,z+k*dz*.5) for i,k in [(-1,-1),(1,-1),(1,1),(-1,1)]] for j in (-1,1)])

    def rail(self,material,start,end,rad):
        a,bv=Vector(start),Vector(end)
        direction=(bv-a).normalized()
        up=direction.cross(Vector((1,0,0))).normalized()*rad
        side=direction.cross(up)
        self.loft(material,[[tuple(p+u*up+v*side) for u,v in [(-1,-1),(1,-1),(1,1),(-1,1)]] for p in (a,bv)])

    def object(self,label,origin=(0,0,0)):
        mesh=b.data.meshes.new(label)
        mesh.from_pydata(self.vertices,[],self.faces)
        assert not mesh.validate(verbose=True),label
        slots=list(dict.fromkeys(self.labels))
        for slot in slots:mesh.materials.append(mats[slot])
        for p,key,smooth in zip(mesh.polygons,self.labels,self.rounded):
            p.material_index=slots.index(key)
            p.use_smooth=smooth
        bm=bmesh.new()
        bm.from_mesh(mesh)
        bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:])
        bmesh.ops.triangulate(bm,faces=bm.faces[:])
        bm.to_mesh(mesh)
        bm.free()
        mesh.update()
        obj=b.data.objects.new(label,mesh)
        b.context.collection.objects.link(obj)
        obj.location=origin
        return obj

def civil_wheel(side,spokes):
    wheel=TrafficMesh()
    # Rounded tyre shoulder, dark recess, painted rim and individual spokes.
    section=[(-.099,.314),(-.068,.34),(.076,.34),(.101,.298),(.099,.217),(.108,.187)]
    wheel.loft(lambda i,j:'Rim' if i==5 else 'Rubber',
               [[(side*x,r*cos(k*pi/8),r*sin(k*pi/8)) for k in range(16)] for x,r in section],True)
    for j in range(spokes):
        t=2*pi*j/spokes
        k=len(wheel.vertices)
        wheel.vertices.extend([(side*.111,r*cos(t)-d*sin(t),r*sin(t)+d*cos(t)) for r,d in [(0,-.027),(.193,-.018),(.193,.018),(0,.027)]])
        wheel.face('Rim',(k,k+1,k+2,k+3) if side>0 else (k+3,k+2,k+1,k))
    return wheel

def civil_body(name,spec):
    a,w,ax,h,roof,front,lead,rear,end=spec
    van=name in ('Delivery','Shuttle')
    tall=name in ('Trail','Pickup') or van
    car=TrafficMesh()
    # Longitudinal sections place vertices around arches and shorten the bumper returns.
    arch=[ax+.389*cos(k*pi/8) for k in range(9)]
    stations=[0.,(ax-.407)*.52,ax-.412,*reversed(arch),ax+.412,a-.125,a-.049,a]
    rings=[]
    for y in sorted(set(stations+[-y for y in stations])):
        q=y/a
        u=abs(q)
        width=w*(1-(.044 if tall else .089)*u**12)
        belt=h+.029*q-(.053 if tall else .093)*max(-q,0)**5-.04*u**10
        gap=abs(abs(y)-ax)
        floor=.192 if tall else .147
        if gap<=.39:floor=.327+math.sqrt(max(0,.389**2-gap**2))
        shoulder=max(floor+.041,belt-.135)
        row=[(.681*w,.147),(.683*w,floor),(.963*width,floor),
             (.984*width,floor+.029),(width,shoulder+.032),
             (.975*width,belt-.034),(.91*width,belt),(.25*width,belt+.016)]
        rings.append([(x,y,z) for x,z in row]+[(-x,y,z) for x,z in reversed(row)])
    car.loft('Body',rings,True)
    # Belt to roof profile. Dark A/B pillars separate the panes and a sloped, body
    # coloured header closes both ends of the greenhouse.
    cab=[]
    narrow=.058 if van else .18 if name=='Coupe' else .134
    glass_base=h+.041
    def profile(t):
        return w*(.942-narrow*t),glass_base+(roof-glass_base)*t
    center=lead+(rear-lead)*.44
    rows=[(front,0),(front+.055,.068),(lead-.027,.91),(lead,1)]
    bars=[center]
    if name in ('Estate','Trail','Shuttle','Compact'):bars+=[rear-.37]
    if name=='Delivery':bars=[-.47]
    if name in ('Pickup','Coupe'):bars=[]
    for y in bars:rows.extend([(y-.047,1),(y+.047,1)])
    rows.extend([(rear,1),(rear+.027,.91),(end-.033,.068),(end,0)])
    for y,t in rows:
        r,z=profile(t)
        row=[(.923*w,h-.071),(.948*w,glass_base), (r+.008,z-.057),
             (r-.038,z-.011),(r-.118,z+.002),(.32*w,z+.028)]
        cab.append([(x,y,k) for x,k in row]+[(-x,y,k) for x,k in reversed(row)])
    def glazing(i,j):
        if i==0:return 'Body'
        y=(rows[i][0]+rows[i-1][0])*.5
        if name=='Delivery' and y>-.47:return 'Body'
        if i in (2,len(rows)-2) and 3<=j<=7:return 'Glass'
        if 2<=i<=len(rows)-2 and j in (1,9):
            if any(abs(y-k)<.01 for k in bars):return 'Rubber'
            return 'Glass'
        return 'Body'
    car.loft(glazing,cab)
    B=car.block
    for sign in (-1,1):
        def point(y,t):
            x,z=profile(t)
            return (sign*(x+.008),y,z-.02)
        car.rail('Body',point(front,.018),point(lead,.96),.035)
        car.rail('Body',point(rear,.96),point(end,.018),.049)
        car.rail('Rubber',point(front,.0),point(end,.0),.014)
        B('Rubber',sign*w*.984,0,.198 if tall else .166,.049,ax*2-.846,.086)
        # Mirror foot, painted cap, rear-facing mirror.
        my=front+.287
        B('Rubber',sign*w,my,h+.109,.155,.077,.047)
        B('Body',sign*(w+.089),my,h+.155,.179,.134,.094)
        B('Glass',sign*(w+.089),my+.07,h+.149,.14,.015,.058)
        door_split=(lead+rear)*.5 if not bars else bars[0]
        for pos in ([door_split-.153] if name in ('Pickup','Coupe','Delivery') else [door_split-.166,min(ax-.454,door_split+.673)]):
            B('Plate',sign*w,pos,h-.118,.018,.147,.019)
        if name in ('Estate','Trail','Shuttle'):
            B('Rubber',sign*w*.72,(lead+rear)/2,roof+.05,.046,rear-lead,.047)
            for y in (lead+.1,rear-.1):B('Rubber',sign*w*.72,y,roof+.016,.045,.08,.05)
        if name=='Pickup':
            # Open box liner, load bed and hand rails, clear of the wheel wells.
            B('Body',sign*w*.95,(end+a)/2,h+.076,.083,a-end,.179)
            B('Rubber',sign*w*.95,(end+a)/2,h+.179,.096,a-end,.024)
        if name=='Trail':
            B('Rubber',sign*w,0,.226,.098,ax*2-.858,.078)
            for f in (-1,1):
                path=[(sign*w,f*ax+.397*cos(k*pi/9),.327+.397*sin(k*pi/9)) for k in range(10)]
                for v1,v2 in zip(path,path[1:]):car.rail('Rubber',v1,v2,.021)
        if name=='Delivery':
            B('Rubber',sign*w,1.035,.683,.022,2.608,.068)
            B('Rubber',sign*w*.89,2.32,1.37,.045,.023,.434)
        if name=='Taxi':
            for i in range(12):
                B('Rubber',sign*w, (i-5.5)*.135, h-.237+.062*(i%2),.024,.131,.059)
        # Different lamp shapes for panel vans, crossovers, compact hatchbacks and saloons.
        if name in ('Metro','Trail','Shuttle','Delivery'):
            B('Tail',sign*w*.762,a+.004,h-.187,.151,.054,.268)
            B('Plate',sign*w*.762,a+.039,h-.166,.146,.018,.045)
        elif name=='Coupe':
            B('Tail',sign*w*.415,a+.013,h-.12,w*.815,.064,.062)
        else:
            B('Tail',sign*w*.634,a+.014,h-.118,w*.427,.062,.099)
            B('Tail',sign*w*.779,a+.014,h-.191,w*.131,.059,.085)
        lampz=h-.246
        B('Rubber',sign*w*.664,-a-.014,lampz,.359,.067,.162)
        B('Lamp',sign*w*.664,-a-.055,lampz+.02,.293,.018,.083 if tall else .055)
        B('Lamp',sign*w*.791,-a-.055,lampz-.022,.047,.018,.067)
        B('Rubber',0,sign*(a+.007),.267 if not tall else .312,w*1.74,.088,.142)
        B('Plate',0,sign*(a+.061),.418 if not tall else .451,.427,.016,.109)
    B('Rubber',0,-a-.018,h-.289,w*.89,.068,.216 if tall else .164)
    for k in range(3):B('Plate',0,-a-.055,h-.318+.04*k,w*.77,.012,.009)
    B('Rubber',0,-a-.01,.373,w*1.31,.064,.113)
    B('Tail',0,end-.044,h+.146,.371,.028,.022)
    if name=='Delivery':
        B('Rubber',0,a-.038,1.492,.021,.065,1.249)
        B('Rubber',-.123,a-.008,1.211,.174,.032,.048)
    if name=='Pickup':
        B('Rubber',0,(a+end)*.5,h+.058,1.79*w,a-end-.062,.048)
        for n in range(-5,6):B('Rubber',n*.147,(a+end)*.5,h+.097,.034,a-end-.103,.026)
        B('Body',0,a-.034,h+.053,w*1.867,.076,.18)
        B('Rubber',0,a+.022,h+.069,.252,.032,.045)
    if name=='Taxi':
        B('Rubber',0,.156,roof+.046,.661,.291,.056)
        B('Brake',0,.156,roof+.128,.603,.245,.122)
        for s in (-1,1):
            for i in range(-3,4):B('Rubber',i*.078,.156+s*.126,roof+.119,.039,.016,.059)
    if name in ('Compact','Metro'):
        B('Body',0,rear+.08,roof+.027,w*1.57,.201,.045)
    return car

def verify_civil(name,spec):
    a,w,ax,*_=spec
    parts={o.name:o for o in b.context.scene.objects if o.type=='MESH'}
    assert set(parts)=={'WheelFL','WheelFR','WheelRL','WheelRR','Shell'},(name,set(parts))
    shell=parts['Shell']
    # FBX bakes Y-up into vertices. Report extents in the Blender world frame.
    corners=[shell.matrix_world@Vector(corner) for corner in shell.bound_box]
    size=[max(p[i] for p in corners)-min(p[i] for p in corners) for i in range(3)]
    assert abs(size[1]-2*a)<.17 and abs(size[0]-2*w)<.37
    assert shell.location.length<.002
    assert {'Body','Glass','Lamp','Tail','Rubber','Plate'}.issubset({m.name for m in shell.data.materials})
    for k,o in parts.items():
        if k=='Shell':continue
        pivot=Vector(((w-.115)*(-1 if k[-1]=='L' else 1),ax*(-1 if k[5]=='F' else 1),.34))
        assert (o.location-pivot).length<.002,(name,k,tuple(o.location),pivot)
        assert abs(o.dimensions.z-.68)<.002 and abs(o.location.z-o.dimensions.z*.5)<.001
    tris=sum(len(o.data.polygons) for o in parts.values())
    assert tris<3200,(name,tris)
    return tris

for idx,(name,spec) in enumerate(civil_specs.items()):
    if '--race-only' in sys.argv:break
    b.ops.wm.read_factory_settings(use_empty=True)
    mats={}
    for key,color in civil_colors.items():
        m=b.data.materials.new(key)
        m.diffuse_color=(*color,1)
        mats[key]=m
    a,w,ax,*_=spec
    civil_body(name,spec).object('Shell')
    for sign in (-1,1):
        for f in (-1,1):
            wheel=civil_wheel(sign,5+idx%3)
            wheel.object('Wheel'+('F' if f<0 else 'R')+('L' if sign<0 else 'R'),(sign*(w-.115),f*ax,.34))
    b.context.view_layer.update()
    triangles=verify_civil(name,spec)
    b.context.preferences.filepaths.save_version=0
    b.ops.wm.save_as_mainfile(filepath=str(root/'Tools'/(name+'.blend')))
    b.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),axis_forward='-Z',axis_up='Y',bake_space_transform=True,bake_anim=False,object_types={'MESH'})
    print('CIVIL',name,triangles,'triangles')
if '--verify-traffic' in sys.argv:
    for name,spec in civil_specs.items():
        b.ops.wm.read_factory_settings(use_empty=True)
        b.ops.wm.fbx_import(filepath=str(out/(name+'.fbx')))
        b.context.view_layer.update()
        print('CHECK_CIVIL_FBX',name,verify_civil(name,spec))

