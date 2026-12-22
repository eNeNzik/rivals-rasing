"""Rural cutouts for rows of wheat, vines, grain stubble and sunflowers."""
from pathlib import Path
from math import cos,sin,radians,pi
from random import Random
from PIL import Image,ImageDraw
import sys
r=Random(41089)
page=Image.new('RGBA',(2048,1024))
for k in range(4):
    p=Image.new('RGBA',(2048,1024));d=ImageDraw.Draw(p)
    rand=r.uniform
    shade=r.choice
    def leaf(x,y,a,length,width,c):
        ca=cos(a);sa=sin(a)
        def at(f,s): return (x+ca*length*f-sa*s*width,y+sa*length*f+ca*s*width)
        d.polygon([at(0,0),at(.24,-.74),at(.48,-1),at(.74,-.55),at(1,0),at(.62,.74),at(.42,.98),at(.17,.55)],fill=c)
        if width>12:
            d.line([at(0,0),at(.67,0)],width=2,fill='#B5BA69')
    if k==0 or k==2:
        gold=['#E4BD66','#B18442','#F0CC76','#C39E48','#D7B868','#CCAB66'] if not k else ['#8DAD4E','#6A852C','#49692B','#7E9847','#B9BB5D']
        for i in range(430):
            x=rand(27,2020)
            y=rand(236,581) if i<175 else rand(385,925)
            angle=rand(-.176,.176)
            head=x+sin(angle)*(990-y)
            stem=shade(gold)
            d.line((x,1023,.43*x+.57*head, .45*1023+.55*y,head,y),width=r.randint(4,8),fill=stem)
            for j in range(4):
                z=rand(.18,.97);a=shade([-1,1])
                leaf(x*(1-z)+z*head,1023*(1-z)+y*z,-1.51+rand(.16,1.02)*a,rand(54,193),rand(2,9),stem)
            if i>310 or (k==2 and i%4):continue
            c=shade(gold)
            for j in range(14):
                b=j*8.2;f=shade([1,-1]) if k else (1 if j%2==1 else -1)
                t=rand(12,23)
                leaf(head+b*sin(angle),y-b,-1.57+angle+.31*f,t*1.7,6.52,c)
                d.line((head+b*sin(angle),y-b,head+b*sin(angle)+f*11+angle*35,y-b-t*2.61),fill=c,width=2)
    if k==1:
        # Espalier, grapes and shoots.
        for x in (98,431,798,1132,1471,1878):
            d.line([(x,1024),(x-33,788),(x-63,646),(x-9,480),(x-8,364)],width=31,fill='#65462B')
            for j in range(24):
                a=-1.57+rand(-1.458,1.458)
                y=rand(389,761);len0=rand(50,206)
                end=(x+len0*cos(a),y+len0*sin(a))
                d.line((x-52,y+1)+end,width=9,fill='#5F4C24')
                for t in range(20):
                    leaf(end[0]+rand(-56,56),end[1]+rand(-99,70),rand(-3,3),rand(22,72),rand(8,31),shade(['#355123','#3A622B','#46752D','#768C36','#7F9E3F','#466929']))
            for i in range(13):
                a=rand(-134,134)+x;b=rand(412,702)
                for j in range(15):
                    cx=a+rand(-27,27)*(1-j/16);cy=b+j*4
                    d.ellipse((cx-9,cy-9,cx+9,cy+9),fill=shade(['#3C3145','#4B3959','#685470','#523B47']))
    if k==3:
        for j in range(15):
            x=rand(14,186)+j*136
            y=rand(156,509)
            X=x+rand(-41,41)
            d.line((x,1024,X,y),width=16,fill='#58702F')
            for t in range(12):
                f=rand(.07,.87)
                leaf(x+(X-x)*f,1024+(y-1024)*f,-1.571+shade([-1,1])*rand(.89,1.99),rand(93,216),rand(26,59),shade(['#3D622C','#48702F','#789035','#516D22','#738535']))
            rad=rand(66,122)
            for t in range(27):
                angle=t*2*pi/27
                leaf(X,y,angle,rad*rand(.89,1.16),rad*.125,shade(['#DA8B24','#F2AC32','#E49D23','#EFC93B','#FDD53C']))
            R=rad*.493
            d.ellipse((X-R,y-R,X+R,y+R),fill='#6B421F')
            for t in range(98):
                angle=t*2.42;dist=R*(t/98)**.5
                u=X+dist*cos(angle);v=y+dist*sin(angle)
                d.ellipse((u-3,v-4,u+3,v+4),fill=shade(['#744820','#986221','#41291C']))
    page.paste(p.resize((1024,512),Image.Resampling.LANCZOS),((k%2)*1024,(k//2)*512))
page.save(Path(sys.argv[1]))
