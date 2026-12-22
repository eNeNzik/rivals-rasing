"""Team lettering and instrument panels. Run once using Pillow, before export."""
from pathlib import Path
from math import sin,cos,pi
from PIL import Image,ImageDraw
from monoline import line
root=Path(__file__).resolve().parents[1]
atlas=Image.new('RGB',(2048,2048))
white='#F5F4E6';orange='#FF5123';navy='#101B27';gold='#FFCB60';sky='#58D7E8';steel='#63788F'
for k in range(8):
    board=Image.new('RGB',(2048,1024),navy)
    p=ImageDraw.Draw(board)
    def letters(text,size,x,y,w,ink=white,stroke=.147,skew=0,space=4.3):
        line(p,text,size,x,y,w,ink,stroke,space,skew)
    def bars(x,y,w,h):
        for i in range(3):
            u=x+i*w*.38
            p.polygon([(u+w*.22,y),(u+w*.46,y),(u+w*.24,y+h),(u,y+h)],fill=orange if i<2 else white)
    if k==0:
        for i in range(19):
            x=-90+127*i
            p.line((x,0,x-360,1024),fill='#172433',width=8)
        bars(116,143,413,286)
        letters('VALDORIA',184,1316,189,1183,white,.19,.22)
        p.line((136,535,1911,535),fill=orange,width=9)
        letters('MOTORSPORT',128,1024,686,1810,white,.106,0,9)
    elif k==1:
        p.rectangle((0,0,2048,1024),fill=orange)
        letters('OFFICINA',138,534,212,737,white,.163)
        letters('BOX',241,528,507,705,navy,.223,.14)
        p.line((1009,154,1009,874),fill=white,width=8)
        letters('07',557,1511,225,711,white,.16,.11)
    elif k==2 or k==3:
        for j in range(6):
            p.line((65,220+j*137,1961,220+j*137),fill='#305069',width=3)
        for i in range(20):
            p.line((79+97*i,220,79+97*i,900),fill='#254259',width=2)
        letters('V07    /    RACE CONTROL' if k==2 else 'V07    /    MOTOR LAB',57,639,68,1141,white,.121,.06)
        p.ellipse((1570,84,1610,124),fill=sky)
        letters('LIVE',47,1790,80,221,sky)
        if k==2:
            for i in range(3):
                path=[(78+j*4,322+213*i+64*sin(.068*j+i)+19*sin(.21*j+i)-28*sin(.14*j+i)) for j in range(473)]
                p.line(path,fill=(sky,gold,orange)[i],width=9,joint='curve')
        else:
            for i in range(3):
                x=416+i*601;y=531
                p.ellipse((x-247,y-247,x+247,y+247),fill=navy,outline=steel,width=8)
                p.arc((x-222,y-222,x+222,y+222),start=131,end=294+i*43,width=26,fill=[orange,sky,gold][i])
                letters(['82','104','91'][i],113,x,y-71,289)
                letters(['TURBO','TORQUE','TEMP'][i],38,x,832,441)
    elif k==4:
        p.rectangle((0,0,2048,1024),fill='#F3EBDD')
        p.rectangle((101,93,1970,184),fill=navy)
        for x in range(10):
            for y in range(5):
                p.rectangle((116+59*x,235+59*y,175+59*x,294+59*y),fill=navy if (x+y)%2==0 else white)
        letters('CAMPIONATO',112,1366,280,1045,navy,.163,.12)
        letters('VALDORIA',71,1366,519,981,navy,.12,0,10)
        p.rectangle((103,702,1960,928),fill=orange)
        letters('GRAN TURISMO',105,1024,757,1721,white,.171,0,8)
    elif k==5:
        p.rectangle((0,0,2048,1024),fill='#8AAAB2')
        p.ellipse((759,116,1301,658),fill='#F7BE5C')
        for j,c in enumerate(('#71959B','#406F7C','#1C4450')):
            p.polygon([(t,359+76*j+109*sin(t*.006+j)+21*cos(t*.016+3*j)) for t in range(0,2050,10)]+[(2048,1024),(0,1024)],fill=c)
        p.polygon([(534,1024),(1020,629),(1490,1024)],fill=navy)
        for j in range(4):
            w=7+j*3;z=671+85*j
            p.rectangle((1020-w,z,1020+w,z+42),fill=gold)
        letters('GIRO DEL MONTE',79,1024,57,1760,navy,.16,.11,9)
    elif k==6:
        p.rectangle((0,0,2048,1024),fill='#2B3D4E')
        letters('PNEUMATICI',174,1024,165,1713,white,.141,.142)
        p.rectangle((124,508,1897,842),fill=gold)
        letters('CORSA',184,1024,573,1095,navy,.199,.186)
    elif k==7:
        p.rectangle((0,0,2048,1024),fill='#E3E4DD')
        letters('VALDORIA',161,1065,147,1795,navy,.16,0,10)
        p.rectangle((106,491,1111,886),fill=orange)
        letters('RACE',192,599,577,832,white,.18,.111)
        letters('OIL',187,1516,594,595,navy,.19)
    atlas.paste(board.resize((1024,512),Image.Resampling.LANCZOS),((k%2)*1024,(k//2)*512))
atlas.save(root/'Assets'/'Resources'/'Paddock.png')
