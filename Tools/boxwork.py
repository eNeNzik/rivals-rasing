"""Officina 07. Blender 5.2, metres. Run paddock.py first for printed signs.
+Z up. The FBX importer mirrors X. The team shop uses one indexed draw per
wall with a second UV set for soft occlusion and light from the roof panels.
"""
import sys, pathlib, array, random, time
sys.path.insert(0,str(pathlib.Path(__file__).resolve().parent))
from cars import Part, X, Y, Z, V, Q, b, root, out, tau, pi, sin, cos, sqrt, radians, srgb
from mathutils.bvhtree import BVHTree
from mathutils import Matrix
b.ops.wm.read_factory_settings(use_empty=True)
b.context.preferences.filepaths.save_version=0
rng=random.Random(4061)
palette=[
 ('Anthracite','18202A'),('Pillar','34414B'),('Powder','464D54'),('Steel','989DA4'),
 ('Polish','D6DBDF'),('Enamel','CC3020'),('Ember','FF581E'),('Stripe','F7AE27'),
 ('Glacier','EAFAFF'),('Warm','FFDFB8'),('Signal','F9552A'),('Blue glass','3B5062'),
 ('Timber','B37643'),('Rubber','252428'),('Wire','111519'),('Leather','924E34'),
 ('Chalk','E8E3DA'),('Wall','787E7D'),('Brick','A45135'),('Roof','333E4B'),
 ('Ocean','14617D'),('Turquoise','54D6DA'),('Trophy','DCAF57'),('Bottle','C93324'),
 ('Mural','FEFEFE'),('Pit 07','FEFEFE'),('Control','FEFEFE'),('Engine','FEFEFE'),
 ('Championship','FEFEFE'),('Alpi','FEFEFE'),('Tyre department','FEFEFE'),('Lubricants','FEFEFE')]
parts=[]
def part(name,side=0,origin=(0,0,0)):
    global m,rot
    rot=Q(Z,-side*pi/2)
    m=Part(name,rot@V(origin))
    parts.append(m)
def tr(p):return rot@V(p)
def B(c,x,y,z,w,d,h,r=0,q=None):
    m.box(c,tr((x,y,z)),(w,d,h),r,rot@q if q else rot)
def rod(c,a,z,r,n=8,closed=True):
    m.sweep(c,[tr(a),tr(z)],r,n,cap=closed)
def beam(c,p1,p2,w,d):
    a,end=V(p1),V(p2)
    v=end-a
    m.box(c,tr((a+end)*.5),(w,d,v.length),0,rot@v.to_track_quat('Z','Y'))
def hose(c,path,w,n=7,closed=False):
    m.sweep(c,[tr(p) for p in path],w,n,closed=closed,cap=not closed)
def spin(c,p,axis,shape,n=16,flat=False,cap=True):
    m.spindle(c,tr(p),tr(axis),shape,n,flat=flat,close=cap)
def banner(k,x,y,z,w,h):
    # UV for prints faces the viewer from the negative Y half-space.
    a=[]
    for i,j in [(0,0),(1,0),(1,1),(0,1)]:
        v=m.vertex(tr((x+w*(i-.5),y,z+h*(j-.5))))
        m.codes[v]=(i,j)
        a.append(v)
    m.face(24+k,tuple(a),True)
def framed(k,x,y,z,w,h):
    B(0,x,y,z,w+.119,.082,h+.119,.025)
    B(3,x,y-.051,z,w+.066,.025,h+.066,.008)
    banner(k,x,y-.073,z,w,h)
def loose_rim(x,y,z):
    spin(13,(x,y,z),Y,[(-.153,.257),(-.152,.322),(-.128,.342),(-.104,.352),(.098,.352),(.14,.325),(.146,.258),(-.153,.257)],36,cap=False)
    spin(4,(x,y,z),Y,[(-.154,.222),(-.158,.245),(-.144,.264),(-.076,.24),(-.081,.223),(-.154,.222)],32,cap=False)
    for i in range(8):
        a=i*tau/8
        B(3,x+.134*cos(a),y-.12,z+.134*sin(a),.19,.046,.032,.006,Q(Y,-a))
    rod(1,(x,y-.082,z),(x,y-.154,z),.067,12)
    rod(4,(x,y-.155,z),(x,y-.168,z),.043,8)
def tyre(x,y,z):
    a=z+.131
    spin(13,(x,y,a),Z,[(-.131,.23),(-.134,.317),(-.117,.345),(-.09,.36),(.09,.36),(.12,.346),(.134,.318),(.134,.23),(-.131,.23)],24,cap=False)
    for dz in (-.067,.0,.057):
        spin(14,(x,y,a+dz),Z,[(-.005,.361),(.005,.361)],24,cap=False)
def drawer(x,y,w,h,n,c):
    B(0,x,y,h/2+.11,w,.874,h,.032)
    B(4,x,y,h+.14,w+.018,.894,.078,.018)
    for j in range(n):
        z=.125+(h-.05)*(j+.5)/n
        B(c,x,y-.437,z,w-.085,.102,(h-.05)/n-.022,.013)
        B(3,x,y-.498,z+.044,w*.8,.033,.028,.004)
        if j==2 or j==4:B(16,x+w*.33,y-.492,z-.022,.14,.012,.038)
    for i in (-1,1):
        rod(13,(x+i*w*.398,y-.37,.092),(x+i*w*.398,y-.275,.092),.092,10)
def fluids(x,y,z,k):
    spin(5 if k%3==0 else 16 if k%3==1 else 20,(x,y,z),Z,[(0,.093),(.22,.093),(.242,.083),(.277,.04)],10)
    rod(0,(x,y,z+.266),(x,y,z+.317),.047,10)
    B(16 if k%3!=1 else 1,x,y-.091,z+.129,.12,.013,.103)
    B(7,x,y-.1,z+.146,.085,.008,.037)
def drum(x,y):
    spin(20,(x,y,0),Z,[(.004,.309),(.033,.337),(.086,.331),(.872,.331),(.898,.339),(.923,.32)],24)
    for z in [.108,.383,.643,.846]:
        spin(3,(x,y,z),Z,[(-.022,.332),(-.012,.342),(.015,.342),(.022,.331)],24,cap=False)
    B(2,x,y-.328,.502,.368,.039,.219)
    banner(7,x,y-.351,.502,.344,.185)
    rod(4,(x+.172,y,.921),(x+.172,y,.947),.052,10)
def bench(x,y,width,n):
    B(1,x,y+.023,1.99,width,.097,1.63)
    B(0,x,y-.026,1.98,width-.168,.027,1.403)
    # Satin rails on a perforated back. Each wrench has a distinct open jaw.
    for j in range(n):
        a=x-width*.411+width*.808*j/(n-1)
        z=2.338+.039*sin(.83*j)
        l=.328+.033*(j%9)
        rod(4,(a,y-.127,z),(a,y-.119,z-l),.021,7)
        for i in (-1,1):
            rod(3,(a,y-.116,z-.02),(a+i*.048,y-.114,z+.071),.019,6)
        spin(4,(a,y-.118,z-l),Y,[(-.02,.019),(-.02,.043),(.018,.043),(.018,.02),(-.02,.019)],9,cap=False)
        B(5 if j%3==0 else 7,a,y-.137,z-.1,.066,.051,.068,.008)
    B(1,x,y-.177,2.788,width+.08,.52,.126,.024)
    B(9,x,y-.358,2.728,width-.13,.123,.043)
    B(4,x,y-.217,2.51,width-.164,.036,.028)
def air_reel(x,y):
    for a in (-1,1):rod(0,(x,y-.12*a,.925),(x,y-.128*a,.925),.292,24)
    for i in range(4):spin(6,(x,y+i*.05-.095,.925),Y,[(-.024,.236),(-.015,.252),(.018,.251),(.024,.235)],24,cap=False)
    rod(3,(x,y-.135,.925),(x,y-.163,.925),.081,10)
    for j in (-1,1):beam(1,(x+j*.32,y-.2,.025),(x,y-.162,.925),.056,.086)
    hose(6,[(x-.2,y,.88),(x-.275,y-.26,.61),(x-.386,y-.311,.16),(x-.54,y-.372,.023),(x-.924,y-.49,.021),(x-1.42,y-.395,.021),(x-1.59,y-.24,.021),(x-1.78,y-.206,.05)],.02)
def cage(x,y,z,w,h):
    B(0,x,y,z,w,.22,h)
    for s in (-1,1):
        B(2,x+s*w*.5,y-.146,z,.058,.086,h+.154)
        B(2,x,y-.146,z+s*h*.5,w,.086,.077)
    for i in range(4):
        B(11,x+w*((i+.5)/4-.5),y-.114,z,w/4-.039,.039,h)
def walls():
    for side in range(4):
        part(['Officina','Galeria','Ingresso','Tecnica'][side],side)
        # Subdivide plaster for vertex baked light from the studio luminaires.
        m.grid(18 if side in (1,2) else 17,[[tr((-13.5+.5*i,13.5,j*.375)) for i in range(55)] for j in range(25)],normal=tr((0,-1,0)))
        B(1,0,13.459,.736,27,.107,1.49)
        B(6,0,13.366,1.501,27,.109,.086)
        B(0,0,13.36,.08,27,.102,.16)
        B(2,0,13.33,4.826,27,.166,.086)
        for i in range(-3,4):
            x=4.393*i
            B(0,x,13.136,4.3,.286,.486,8.6)
            for j in (-1,1):B(2,x,13.136+j*.241,4.3,.49,.045,8.6)
            B(1,x,13.12,.144,.552,.62,.284,.023)
            B(7,x,12.864,.518,.47,.074,.38)
            for j in range(3):B(0,x,12.817,.381+j*.127,.453,.034,.044)
            if i==3:continue
            h=x+2.1965
            cage(h,13.32,6.354,3.87,2.42)
            B(0,h,13.178,6.354,3.87,.072,.084)
            B(0,h,13.121,5.106,3.97,.227,.12)
            B(2,h,13.22,7.795,3.986,.33,.326)
            if side%2==0:
                B(0,h,13.039,4.08,3.58,.301,.166)
                B(9,h,12.847,4.045,3.36,.075,.096)
        for j in range(3):rod([2,5,1][j],(-13,12.748,7.59+j*.207),(13,12.748,7.59+j*.207),.079)
        for j in range(6):
            x=-11+j*4.4
            B(2,x,12.89,7.83,.048,.566,.837)
        if side==0:
            for j in range(5):
                x=-2.46+j*1.23
                drawer(x,12.22,1.222,1,5,5)
            B(3,0,12.09,1.19,6.21,1.262,.094,.023)
            bench(-1.898,12.891,2.4,12);bench(1.898,12.891,2.4,12)
            for i in range(7):fluids(1.34+.244*i,11.83,1.239,i)
            framed(2,0,12.537,2.114,1.266,.766)
            for s in (-1,1):
                for j in range(2):
                    x=s*(3.787+j*1.516)
                    B(1,x,12.736,2.271,1.31,.443,1.651,.03)
                    for k in range(2):
                        B(5,x+(k-.5)*.653,12.486,2.271,.627,.124,1.58,.021)
                        B(4,x+(k-.5)*.213,12.397,2.121,.046,.048,.377,.007)
            B(0,-.188,12.76,3.791,7.77,.153,1.7)
            framed(0,0,12.61,3.781,4.434,1.589)
            for j in (-1,1):
                for k in range(3):
                    B(6 if k<2 else 16,j*3.066+k*.293-.293,12.601,3.79,.176,.065,1.033,0,Q(Y,.31))
            # Air tools, press, brake cleaner and a cord reel.
            for s in (-1,1):B(5,-7+s*.621,12.4,1.265,.145,.529,2.438,.026)
            for z in (.363,1.01,2.489): B(1,-7,12.4,z,1.42,.611,.194,.021)
            for j in (-1,1):
                for k in range(5):rod(0,(-7+j*.621,12.143,1.081+k*.174),(-7+j*.621,12.083,1.081+k*.174),.027)
            rod(3,(-7,12.411,2.387),(-7,12.411,1.83),.161,20)
            rod(4,(-7,12.411,1.84),(-7,12.411,1.59),.071)
            for i in range(3):drum(6.63+i*.768,12.43)
            air_reel(6.49,11.2)
            for j in range(3):tyre(-8-j*.299,11.1,j*.002)
            framed(7,7.279,12.169,2.639,2.259,1.323)
        elif side==1:
            # Raised observation office, return stairs and handrail.
            B(0,2.63,12.231,3.134,15.022,2.55,.216)
            B(3,2.63,10.969,3.173,15.046,.068,.148)
            B(6,2.63,10.933,3.082,15.046,.043,.045)
            for j in range(12):
                x=-4.793+j*1.349
                rod(2,(x,10.994,3.166),(x,10.994,4.21),.034)
            for z in (3.455,3.775,4.176):rod(4,(-4.864,10.994,z),(10.11,10.994,z),.023 if z<4 else .046)
            for j in range(15):
                B(2,-4.983-j*.328,11.774,3.12-j*.208,.356,1.361,.112,.017)
                B(7,-5.166-j*.328,11.779,3.154-j*.208,.029,1.327,.042)
                if j%2==0:rod(2,(-4.94-j*.328,11.106,3.12-j*.208),(-4.94-j*.328,11.106,4.108-j*.208),.032)
            for y in (11.151,12.429):
                beam(0,(-4.867,y,3.066),(-9.665,y,.023),.111,.186)
                rod(4,(-4.80,y,4.196),(-9.65,y,1.118),.043)
            for j in range(3):
                x=-2.676+4.426*j
                B(0,x-2.04,11.89,1.527,.204,1.46,3.087)
                cage(x,12.667,1.868,3.895,2.042)
                B(9,x,12.401,2.897,3.714,.109,.05)
                B(2,x,12.667,.352,4.21,1.066,.693)
                B(12,x,12.075,.736,4.21,1.14,.092,.014)
                if j==1:framed(3,x,12.34,1.817,1.85,1.084)
                elif j==0:
                    for i in range(3):cup(x-.836+i*.829,12.173,.786,.75+.28*(i==1))
                else:
                    for i in range(4):B(12,x-1.47+i*.923,12.21,1.17,.84,.8,.77,.01)
            for j in range(16):
                B(12,8.05+j*.134,12.411,1.481,.072,.301,2.97)
            framed(4,8.989,12.174,1.76,1.73,1.221)
            framed(5,-7.431,13.117,3.963,3.46,1.648)
            armchair(-2.921,11.065);armchair(-1.538,11.065)
            B(1,-.19,11.124,.29,.997,.653,.508,.06)
            B(12,-.19,11.124,.578,1.062,.713,.084,.025)
        elif side==2:
            B(0,0,12.843,2.36,9.637,.379,4.82)
            for j in range(11):
                z=.241+.414*j
                B(2,0,12.574,z,8.21,.169,.393,.02)
                if j==5 or j==6:
                    for k in range(6):
                        x=-3.377+k*1.354
                        B(14,x,12.481,z,1.179,.043,.321,.011)
                        B(11,x,12.436,z,1.098,.052,.266)
                else:
                    for i in (-1,1):B(3,0,12.475,z+.092*i,8.116,.028,.024)
            for s in (-1,1):
                B(0,4.204*s,12.405,2.38,.187,.227,4.73)
                B(8,4.402*s,12.396,2.38,.111,.147,4.568)
                B(6,4.686*s,12.431,2.38,.117,.121,4.681)
                B(0,5.491*s,12.683,1.81,.277,.38,3.67)
                B(1,5.491*s,12.501,1.16,.391,.362,.556,.024)
                for i,c in enumerate((21,10)):rod(c,(5.491*s,12.323,1.06+i*.203),(5.491*s,12.266,1.06+i*.203),.068)
                for i in range(2):bollard((4.669+.808*i)*s,11.018)
            framed(1,0,12.394,3.651,3.061,1.327)
            framed(4,7.336,13.114,3.126,2.63,1.581)
            for j in range(3):drawer(6.59+1.388*j,12.311,1.37,.9,4,20)
            for i in range(3):loose_rim(6.54+i*1.221,12.275,1.461)
            for i in range(4):tyre(-6.911,11.87,.264*i)
            for i in range(4):tyre(-7.76,12.217,.264*i)
            for i in range(8):B(1,-9.213+i*.386,12.465,2.57,.331,1.312,1.773,.016)
            for i in (0,1):drum(-9.155+i*.756,11.129)
        else:
            # Tyre racks, rolled shutters and hydraulic lift.
            for a in range(2):
                x=(-5.894,6.16)[a]
                for hx in (-2.41,0,2.41):
                    for y in [11.981,12.87]:
                        B(1,x+hx,y,1.923,.137,.126,3.792)
                        B(3,x+hx,y,.103,.294,.218,.209)
                for k in range(4):
                    z=.2+1.014*k
                    for y in (12.211,12.662):B(5,x,y,z,4.819,.169,.119)
                    if k==3:continue
                    for i in range(5):
                        g=x+(-1.94,-1.197,-.461,.599,1.526)[i]
                        if k==1 and a==0:loose_rim(g,12.44,z+.346)
                        else:
                            spin(13,(g,12.447,z+.374),X,[(-.226,.268),(-.204,.34),(-.169,.369),(.167,.369),(.206,.341),(.224,.266),(-.226,.268)],28,cap=False)
                            for d in (-.088,.075):
                                spin(14,(g+d,12.447,z+.374),X,[(-.016,.37),(.016,.37)],28,cap=False)
                framed(6 if a==0 else 0,x,12.668,3.94,3.626,1.18)
            for h in (-1,1):
                x=h*1.91
                B(5,x,11.862,1.872,.326,.454,3.744,.023)
                B(0,x,11.643,1.758,.184,.148,3.327)
                B(2,x,11.607,.1,.766,.965,.2,.016)
                rod(3,(x,11.496,.182),(x,11.496,3.414),.055)
                B(7,x,11.481,.819,.42,.426,.663,.024)
                B(7,x*.663,11.243,.536,1.648,.29,.186,.023,Q(Z,h*.17))
                rod(13,(x*.241,11.121,.615),(x*.241,11.121,.749),.128)
            B(5,0,11.837,3.786,4.216,.51,.265,.02)
            B(8,0,11.547,3.782,3.6,.079,.096)
            B(0,0,12.011,.147,3.38,.926,.268,.028)
            B(7,0,12.011,.274,3.02,.122,.043)
            drawer(8.671,11.246,1.34,.82,4,5)
            air_reel(-4.16,11.276)
def bollard(x,y):
    rod(1,(x,y,0),(x,y,.925),.124,14)
    for z in [.346,.623]:rod(7,(x,y,z),(x,y,z+.153),.13,14)
    rod(2,(x,y,.921),(x,y,.954),.138,14)
    rod(2,(x,y,.001),(x,y,.047),.2,14)
def armchair(x,y):
    for s in (-1,1):
        B(0,x+.36*s,y,.229,.128,.666,.458,.048)
        B(15,x+.482*s,y,.431,.173,.797,.423,.069)
    B(15,x,y-.072,.397,.822,.729,.243,.074)
    B(15,x,y+.343,.71,.931,.257,.8,.081,Q(X,-.13))
    B(12,x,y-.092,.287,.946,.669,.106,.027)
    for i in range(6):B(15,x-.353+i*.14,y+.191,.761,.128,.113,.668,.039,Q(X,-.13))
def cup(x,y,z,v):
    B(14,x,y,z+.107,.375,.348,.211,.018)
    B(22,x,y-.184,z+.108,.277,.021,.103)
    spin(22,(x,y,z+.207),Z,[(a*v,r*v) for a,r in [(0,.16),(.05,.16),(.09,.09),(.21,.04),(.27,.076),(.34,.164),(.414,.202),(.657,.223),(.68,.236),(.682,.203),(.44,.185)]],24)
    for s in (-1,1):
        hose(22,[(x+s*(.202+.123*sin(pi*i/9))*v,y,z+.205+(.616-.282*i/9)*v) for i in range(10)],.019)
def roof():
    part('Tralicci')
    B(19,0,0,8.462,27.008,27.008,.174)
    for j in range(7):
        y=(j-3)*4.27
        B(0,0,y,7.2,26.72,.16,.151)
        B(0,0,y,8.222,26.72,.16,.151)
        for i in range(26):
            z=7.265+(.873 if i%2 else 0)
            beam(1,(-13+i,y,z),(-12+i,y,15.4-z),.096,.079)
    for x in [-10.69,10.69]:
        rod(3,(x,-13.318,6.67),(x,13.318,6.67),.347,20)
        for j in range(23):
            y=-12.379+j*1.121
            rod(1,(x,y-.027,6.67),(x,y+.027,6.67),.37,20)
            if j%2==1:
                rod(1,(x,y,6.68),(x,y,8.319),.037)
                rod(2,(x,y,6.512),(x,y,6.193),.217,12)
    for i in (-1,0,1):
        for j in (-1,0,1):
            x=i*6.617;y=j*6.362
            for s in (-1,1):
                for p in (-1,1):
                    rod(1,(x+s*2.66,y+p*2.55,5.603),(x+s*2.66,y+p*2.55,8.367),.016)
                B(2,x+s*2.66,y,5.679,.423,5.53,.151,.023)
                B(8,x+s*2.66,y,5.599,.317,5.472,.037)
                B(2,x,y+s*2.547,5.655,5.133,.409,.144,.013)
                B(8 if j!=1 else 9,x,y+s*2.547,5.571,4.992,.266,.039)
    for s in (-1,1):
        B(1,s*4.75,0,7.14,.326,26.6,.477)
        for j in range(4):
            rod(2,(s*4.75,6.21*j-10.03,6.71),(s*4.75,6.21*j-10.03,7.16),.244)
            rod(9,(s*4.75,6.21*j-10.03,6.664),(s*4.75,6.21*j-10.03,6.731),.251)
    # Separate pivots permit slow, balanced motion when the player orbits.
    for i in range(2):
        x=7.52 if i else -7.52
        rod(0,(x,0,7.87),(x,0,5.298),.037)
        spin(1,(x,0,5.288),Z,[(-.209,.2),(-.131,.234),(.069,.221),(.29,.12)],26)
    for i in range(2):
        x=7.52 if i else -7.52
        part('Vent'+str(i),0,(x,0,5.036))
        spin(1,(x,0,5.036),Z,[(-.12,.11),(-.09,.192),(.072,.193),(.092,.149)],16)
        for j in range(5):
            q=Q(Z,j*tau/5)
            p=V((x,0,5.036))+q@V((1.13,0,0))
            m.box(2,p,(2.093,.377,.067),.018,q@Q(X,.104))
            p+=q@V((.861,0,0))
            m.box(6,p,(.092,.382,.072),0,q@Q(X,.104))
def deck_light(scene,rays):
    size=384
    light=bytearray()
    # Inverse of the FBX import mapping. Light at ground level is stored
    # in road coordinates and is independent from the car above the floor.
    for row in range(size):
        y=13.5-27*(row+.5)/size
        for col in range(size):
            x=13.5-27*(col+.5)/size
            if max(abs(x),abs(y))<8.31:
                light.append(255)
                continue
            p=V((x,y,.048))
            t=0
            for d in rays:
                hit=scene.ray_cast(p,d,4.61)[3]
                t+=1 if hit is None else min(1,hit/4.61)
            a=0
            for panel in [(0,0),(3.0,3.0),(-3,3),(-3,-3),(3,-3),(0,4),(0,-5)]:
                f=V((x*.56+panel[0],y*.56+panel[1],5.416))-p
                a+=scene.ray_cast(p,f,f.length)[0] is None
            light.append(int(255*(.496*t/len(rays)+.504*a/7)))
    (out/'PlinthLight.bytes').write_bytes(light)
def equipment():
    for side in range(4):
        part('Utilities'+str(side),side)
        for k in range(4):
            rod(0,(-12.93,12.811,4.588+.088*k),(12.93,12.811,4.588+.088*k),.031,7)
        for k in range(10):
            B(3,-11.712+2.598*k,12.72,4.721,.046,.281,.422,.009)
        for x in (-11.88,11.88):
            B(1,x,13.117,1.95,.98,.319,2.54,.035)
            B(2,x,12.93,2.12,.85,.051,2.014,.024)
            for k in range(6):
                B(0,x,12.896,1.372+k*.045,.69,.035,.021)
            for k in range(3):
                B([7,10,21][k],x-.14+.137*k,12.879,2.75,.061,.028,.055,.009)
            for d in (-.3,-.213,.204,.29):
                rod(3,(x+d,13.124,3.15),(x+d,13.124,4.711),.029,8)
        if side==1:
            for x in (-7.5,0,7.46):
                for k in range(3):rod(1,(x,12.891,3.42+k*.216),(x+.324,12.891,3.42+k*.216),.076)
            for s in (-1,1):
                B(1,s*9.46,10.966,2.176,.159,.193,4.077,.019)
        # Extinguishers and wall brackets beside each service position.
        x=[-5.98,9.947,5.936,-9.046][side]
        y=12.651 if side!=1 else 11.384
        if side!=1:
            rod(2,(x,y+.131,.025),(x,y+.131,1.548),.029)
            B(0,x,y+.132,1.389,.342,.05,.35,.013)
            B(5,x,y+.095,1.389,.301,.043,.306)
            B(16,x,y+.067,1.36,.094,.023,.154)
            B(16,x+.034,y+.067,1.471,.14,.021,.043)
            spin(5,(x,y,.014),Z,[(0,.123),(.036,.133),(.633,.133),(.712,.117),(.76,.056)],24)
            rod(4,(x,y,.753),(x,y,.814),.037)
            B(7,x,y-.134,.429,.16,.018,.284,.007)
            B(0,x+.057,y,.825,.168,.074,.047,.008)
            hose(0,[(x-.022,y,.789),(x-.128,y,.785),(x-.198,y,.729),(x-.175,y,.394)],.015)
        if side==0:
            for x in (-4.557,4.557):
                B(1,x,12.359,.639,2.781,.877,1.175,.024)
                B(4,x,12.246,1.265,2.834,1.09,.072,.016)
                for j in range(4):
                    a=x+(j-1.5)*.667
                    B(2,a,11.896,.651,.639,.066,1.059,.026)
                    B(4,a-.231,11.849,.839,.039,.034,.341,.006)
            for x in (-3.81,3.796):loose_rim(x,12.114,1.649)
            for k in range(4):
                fluids(4.631+.256*k,12.161,1.304,k)
            for k in range(2):B(0,-5.01,12.107,1.406+k*.214,1.013,.557,.197,.042)
            for k in range(3):B(3,-5.312+k*.331,11.82,1.512,.131,.03,.263,.006)
            for x in (6.62,7.93):rod(1,(x,13.39,2.61),(x,12.236,2.61),.063)
            B(1,9.241,12.472,1.643,1.531,.801,3.24,.032)
            for k in (-1,1):
                B(20,9.241+k*.361,12.039,1.634,.687,.089,3.156,.024)
                B(3,9.241+k*.109,11.97,1.63,.067,.069,.27,.022)
                for j in range(4):B(0,9.241+k*.361,11.988,2.667+j*.081,.475,.038,.037)
        if side==2:
            B(1,-7.931,12.281,1.671,3.297,1.318,.104)
            for x in (-9.541,-6.323):
                B(1,x,12.601,.823,.096,.821,1.646)
            for j in range(3):
                for s in (-1,1):
                    x=6.54+j*1.221+s*.184
                    B(0,x,12.44,1.162,.075,.524,.169,.02)
        if side==3:
            framed(5,0,13.07,2.369,2.55,1.274)
            for k in (-1,1):
                B(2,k*1.74,12.91,2.413,.164,.294,1.937)
                B(9,k*1.74,12.748,2.42,.06,.026,1.821)
            for x in [5.07,5.9,6.73]:tyre(x,11.686,.023)
def visibility(objs):
    # Bake a low-frequency ambient term and soft roof-light visibility.
    # BVH is built before vertex splitting for the FBX exporter.
    vs=[];fs=[]
    for o in objs:
        if o.name.startswith('Vent'):continue
        mesh=o.data
        off=len(vs)
        fs.extend([tuple(i+off for i in p.vertices) for p in mesh.polygons])
        vs.extend([v.co+o.location for v in mesh.vertices])
    scene=BVHTree.FromPolygons(vs,fs)
    rays=[V((sin(i*2.399963)*sqrt((i+.5)/16),cos(i*2.399963)*sqrt((i+.5)/16),sqrt(1-(i+.5)/16))) for i in range(16)]
    panels=[V((x,y,5.54)) for x in (-9.3,-4.1,0,4.1,9.3) for y in (-8.9,-3.84,0,3.84,8.9)]
    deck_light(scene,rays)
    for o in objs:
        mesh=o.data
        stream=array.array('f')
        seen={}
        for loop in mesh.loops:
            co=mesh.vertices[loop.vertex_index].co+o.location
            normal=mesh.corner_normals[loop.index].vector
            index=tuple(round(v*325) for v in co)+tuple(round(v*35) for v in normal)
            if index not in seen:
                at=co+normal*.0082
                rot=normal.to_track_quat('Z','Y') if normal.length>.01 else Q()
                openness=sky=1
                if o.name!='Tralicci' and not o.name.startswith('Vent'):
                    for v in rays:
                        d=scene.ray_cast(at,rot@v,1.98)[3]
                        if d is not None:openness-=.0625*(1-d/1.98)
                    sky=0
                    for panel in sorted(panels,key=lambda p:(p-co).length_squared)[:6]:
                        direction=panel-at
                        if direction.dot(normal)<0:continue
                        if scene.ray_cast(at,direction,direction.length)[0] is None:
                            sky+=max(0,normal.dot(direction.normalized()))/6
                seen[index]=(max(.02,openness),sky)
            stream.extend(seen[index])
        uv=mesh.uv_layers.new(name='Illuminance')
        uv.data.foreach_set('uv',stream)
        print('LIGHT',o.name,len(seen),flush=True)
def export():
    walls();equipment();roof()
    materials=[]
    for i,(name,c) in enumerate(palette):
        mat=b.data.materials.new(name)
        mat.diffuse_color=srgb(c);mat.use_nodes=True
        bs=mat.node_tree.nodes.get('Principled BSDF')
        bs.inputs['Base Color'].default_value=mat.diffuse_color
        if i in [3,4,22]:
            bs.inputs['Metallic'].default_value=.77
            bs.inputs['Roughness'].default_value=.26
        if i in [8,9,10,21]:
            bs.inputs['Emission Color'].default_value=mat.diffuse_color
            bs.inputs['Emission Strength'].default_value=2
        materials.append(mat)
    group=[m.object(materials) for m in parts]
    b.context.view_layer.update()
    visibility(group)
    print('ATELIER',len(parts),'objects',sum(sum(len(q)-2 for q in m.f) for m in parts),'triangles',flush=True)
    b.ops.wm.save_as_mainfile(filepath=str(root/'Tools'/'Officina.blend'),compress=True)
    opaque=b.data.materials.new('Officina')
    for o in group:
        o.data.materials.clear()
        o.data.materials.append(opaque)
        o.data.update()
    b.ops.export_scene.fbx(filepath=str(out/'Officina.fbx'),axis_forward='-Z',axis_up='Y',bake_space_transform=True,bake_anim=False,object_types={'MESH'},use_mesh_modifiers=True,add_leaf_bones=False,use_custom_props=False)
    colors=', '.join('0x'+c for name,c in palette)
    (root/'Assets'/'OfficinaPaint.cs').write_text('''// Regenerated by Tools/boxwork.py
public partial class Rivals {
 static readonly int[] bayColors={'''+colors+'''};
}
''',encoding='utf8',newline='\n')
if __name__=='__main__':export()
