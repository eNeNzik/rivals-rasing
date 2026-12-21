"""Original single-colour HUD symbols. Each 128 px cell uses a 32-unit grid."""
from PIL import Image,ImageDraw
from pathlib import Path
from math import *
out=Path(__file__).resolve().parents[1]/"Assets"/"Resources"/"Symbols.png"
atlas=Image.new("RGBA",(1024,1024),(255,255,255,0))
def glyph(i,fn):
    global d
    mask=Image.new('L',(512,512));d=ImageDraw.Draw(mask)
    fn()
    tile=Image.new("RGBA",(128,128),"white")
    tile.putalpha(mask.resize((128,128),Image.Resampling.LANCZOS))
    atlas.paste(tile,(128*(i%8),128*(i//8)))
def p(coords):return tuple(round(x*16) for x in coords)
def line(points,w=2.4,c=255):
    d.line(p(points),fill=c,width=round(w*16),joint="curve")
def poly(points,c=255):d.polygon(p(points),fill=c)
def box(x,y,X,Y,c=255,r=0):d.rounded_rectangle(p((x,y,X,Y)),r*16,fill=c)
def disk(x,y,r,c=255):d.ellipse(p((x-r,y-r,x+r,y+r)),fill=c)
def ring(x,y,r,w):disk(x,y,r);disk(x,y,r-w,0)
def flag():
    line((5,29,5,4),2.8)
    box(5,4,28,20,r=.6)
    for a in range(4):
        for b in range(3):
            if (a+b)%2:box(7+a*4.8,5.5+b*4.3,11.8+a*4.8,9.8+b*4.3,0)
def timer():
    ring(16,18,11.7,2.6);box(11.6,1,20.5,4,r=.7);box(14.5,3,17.5,8)
    line((24,10,27.5,6.5),2.7);line((16,18,21,11),2.5);disk(16,18,2.3)
def house():
    poly((2,11,16,3,30,11,30,28,25,28,25,13,7,13,7,28,2,28))
    for i in range(3):box(9,15+4.8*i,23,18+4.8*i)
def gear():
    for i in range(8):
        a=i*pi/4
        line((16+cos(a)*9,16+sin(a)*9,16+cos(a)*14,16+sin(a)*14),4.7)
    ring(16,16,11.5,5.6)
def car():
    poly((3,14,6,13,9,6,23,6,26,13,29,14,29,25,3,25))
    poly((9,13,11,8,21,8,23,13),0)
    for x in (4,23):box(x,23,x+5,28,r=1);box(x+1,17,x+5,20,0,.5)
    box(11,20,21,23,0,1)
def volume():
    poly((3,12,8,12,15,6,15,26,8,20,3,20))
    for r in (8,13):d.arc(p((15-r,16-r,15+r,16+r)),302,418,255,40)
def road():
    poly((9,4,23,4,30,28,2,28));line((16,4,16,10),2,0);line((16,14,16,20),2.4,0);line((16,24,16,28),2.8,0)
def globe():
    ring(16,16,13,2.3);line((4,16,28,16),2.2);d.ellipse(p((10,4,22,28)),outline=255,width=34)
def pin():
    disk(16,13,10.75);poly((6.5,18,16,30,25.5,18));disk(16,13,4,0)
def artwork():
    for i in range(3):poly((1+7*i,24,10+7*i,8,15+7*i,8,6+7*i,24))
def mapicon():
    line((3,7,12,4,20,7,29,4,29,24,20,28,12,25,3,28,3,6),2.6)
    line((12,4,12,25),2);line((20,7,20,27),2)
def gauge():
    d.arc(p((2,4,30,32)),150,390,255,51);line((14,21,23,11),3);disk(14,21,3)
def driver():
    disk(16,10,6);d.pieslice(p((4,17,28,37)),180,360,255)
def mountain():
    line((2,25,11,10,15,16,21,6,30,25,2,25),2.3)
def grid():
    for x in (4,18):
        for y in (4,18):box(x,y,x+10,y+10,r=1.5)
def arrows(): 
    for x in (3,15):poly((x,5,x+6,5,x+14,16,x+6,27,x,27,x+8,16))
icons=[flag,arrows,timer,house,lambda:(ring(16,12,8,3.6),box(5,12,27,29,r=2),box(14.6,18,17.4,24,0)),lambda:line((4,16,12,24,28,7),4.5),lambda:poly((16,1,29,30,16,24,3,30)),pin,
 gear,car,volume,globe,road,driver,mountain,mapicon,
 lambda:line((20,6,10,16,20,26),3.3),lambda:line((12,6,22,16,12,26),3.3),lambda:(line((5,5,27,27),3),line((27,5,5,27),3)),lambda:(line((3,16,28,16),3),line((18,6,28,16,18,26),3)),
 lambda:(line((6,16,26,16),3),line((16,6,16,26),3)),lambda:line((6,16,26,16),3),lambda:(line((16,2,16,15),3),d.arc(p((4,4,28,28)),298,602,255,45)),lambda:poly((7,4,28,16,7,28)),
 lambda:(d.arc(p((5,5,27,27)),214,529,255,45),poly((3,4,3,16,14,13))),lambda:poly((16,2,3,18,13,18,13,30,19,30,19,18,29,18)),lambda:poly((17,1,5,18,14,18,11,31,27,12,18,12,22,1)),gauge,artwork,grid,lambda:ring(16,16,15,1.5),lambda:disk(16,16,15.6),
 lambda:(box(5,8,27,24,r=2),box(8,11,24,21,0,1),disk(16,16,4)),lambda:(ring(16,16,12,2),disk(16,16,4),line((16,1,16,8),2),line((16,24,16,31),2),line((1,16,8,16),2),line((24,16,31,16),2)),
 lambda:(ring(16,16,12,3),line((5,15,27,15),3),line((16,15,16,27),3),disk(16,16,4)),lambda:(line((28,16,5,16),3),line((14,6,4,16,14,26),3)),lambda:(poly((2,28,2,4,30,4,30,28,26,28,26,9,6,9,6,28)),line((13,18,16,21,23,14),2.7)),
 lambda:(line((11,4,11,28),5),line((21,4,21,28),5)),lambda:(ring(16,16,12,2.6),box(14,8,18,18),disk(16,23,1.9)),lambda:(disk(16,16,14),disk(16,16,11,0),disk(16,16,6))]
for i,fn in enumerate(icons):glyph(i,fn)
atlas.save(out)
