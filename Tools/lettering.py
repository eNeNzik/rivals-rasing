"""Hand drawn commercial lettering, road boards and business identities.
Usage: python Tools/lettering.py Assets/Resources/Shopfront.png
"""
from PIL import Image,ImageDraw
from math import sin,cos,pi
import sys
F={
'A': '0C 40 8C / 28 68',
'B': '00 60 81 85 66 06 / 66 87 8A 6C 0C 00',
'C': '82 70 20 02 0A 2C 6C 8A',
'D': '00 50 81 83 89 8B 6C 0C 00',
'E': '80 00 0C 8C / 06 66',
'F': '80 00 0C / 06 66',
'G': '82 60 20 02 0A 2C 6C 8A 86 56',
'H': '00 0C / 80 8C / 06 86',
'I': '40 4C','J': '80 8A 6C 2C 0A 08',
'K': '00 0C / 80 07 / 35 8C',
'L': '00 0C 8C','M': '0C 00 47 80 8C','N': '0C 00 8C 80',
'O': '20 60 82 8A 6C 2C 0A 02 20',
'P': '0C 00 60 82 85 67 07',
'Q': '20 60 82 89 6C 2C 0A 02 20 / 59 8C',
'R': '0C 00 60 82 84 66 06 / 46 8C',
'S': '82 60 20 02 04 26 66 88 8A 6C 2C 0A',
'T': '00 80 / 40 4C','U': '00 0A 2C 6C 8A 80',
'V': '00 4C 80','W': '00 2C 45 6C 80','X': '00 8C / 80 0C',
'Y': '00 46 80 / 46 4C','Z': '00 80 0C 8C',
'0': '20 60 82 8A 6C 2C 0A 02 20 / 0A 82','1': '13 40 4C / 1C 7C',
'2': '03 01 20 60 82 84 0C 8C','3':'00 80 36 66 88 8A 6C 2C 0A',
'4':'60 07 87 / 60 6C','5':'80 00 06 66 88 8A 6C 2C 0A',
'6':'72 50 20 02 0A 2C 6C 8A 88 66 06','7':'00 80 2C',
'8':'20 60 82 84 66 26 04 02 20 / 26 08 0A 2C 6C 8A 88 66',
'9':'86 26 04 02 20 60 82 8A 6C 2C 0A','+':'06 86 / 42 4A',
'.':'4B 4C','-':'16 76','/':'80 0C'
}
signs=[
 ('PANIFICIO','LUCE','284E4C','F0E1B9'),('CAFFE','ROSA','BD4C34','FFF5E2'),
 ('RIVA','CUCINA DI MARE','142D43','FBEAD3'),('VERDE','FIORI','336346','FFEBC1'),
 ('MODA','MILANO','26242D','F4D291'),('FARMACIA','SAN MARCO','186E60','F1F3DF'),
 ('ALTO','OROLOGI','3D3031','DFC29B'),('NOVE','STUDIO','F3EFE0','302B30'),
 ('EMPORIO','CENTRALE','C74236','FFF8E8'),('ALIMENTARI','DA VITO','D8BE88','412216'),
 ('MERCATO','FRESCO','206149','FCDB64'),('BORGO','PIZZERIA','643239','FFDB97'),
 ('DELTA','UTENSILI','275983','F0F4FA'),('CINEMA','VALDORIA','842433','FFCE7F'),
 ('CAPO','ATELIER','DFDCCF','222E3A'),('V7','MOTORI','192731','FF5A29'),
 ('LAGO','HOTEL  SPA','193A47','F1D8B6'),('AURORA','HOTEL','34273C','FFDFA9'),
 ('FIUME','BANCA','F1EEE2','214571'),('NORD','LOGISTICA','0F3C4B','78D9D9'),
 ('ALPI','INDUSTRIE','5E3028','F6B646'),('ARGENTO','OFFICINE','294051','CCDBEB'),
 ('COSTA','RESORT','0C6B83','FFFFFF'),('PORTO','BELVEDERE','F8EEE6','B09B60'),
 ('AEROPORTO','VALDORIA','24364A','FFFFFF'),('ARRIVI','ARRIVALS','172C40','FFFFFF'),
 ('LIDO','CLUB','F7C460','702D2B'),('MARE','GELATO','F6DEB1','8D363B'),
 ('SERRA','AGRICOLA','3D5031','EDDE88'),('LATTE','FATTORIA','316796','FFFFFF'),
 ('CAVA','PIETRA','424449','FFBE5C'),('P','PARCHEGGIO','1559A4','FFFFFF'),
 ('PORTO','A1','215C82','F3F5ED'),('CENTRO','A1','215C82','F3F5ED'),
 ('BELLARIA','NORD','176647','F4F6E9'),('MONTELAGO','SUD','176647','F4F6E9'),
 ('VETRA','EST','176647','F4F6E9'),('AURELIA','A7','176647','F4F6E9'),
 ('FERROVIA','A5','176647','F4F6E9'),('FONTANA','NORD','176647','F4F6E9'),
 ('SAN TEO','SUD','176647','F4F6E9'),('MARINA','OVEST','215C82','F4F6E9'),
 ('VALLE','A3','215C82','F4F6E9'),('ARGENTO','T3','215C82','F4F6E9'),
 ('VALDORIA','AUTOSTRADA','176647','F4F6E9'),('SOSTA','AREA DI SERVIZIO','176647','F4F6E9'),
 ('TUNNEL','LUCI ACCESE','204674','F4F6E9'),('LAVORI','50','FFCC44','252A2C')]
for i,name in enumerate('VALLONE PEVERE VALBIANCA CORVARA CASTELLO SAN+LUCA PINO BAROLO MONTELLO OASI CALDERA GIRASOLE FILARI PONTILE LUNETTA CIOTTOLI'.split()):
 signs.append((name.replace('+',' '),'','EEEEEA','272D34'))

def line(d,s,h,center,top,room,color,stroke=.151,spacing=4.3,slant=0,serif=False):
 widths=[(8 if c not in 'I. ' else 2 if c!=' ' else 4) for c in s]
 size=sum(widths)+spacing*(len(s)-1)
 sy=h/12;sx=min(sy*1.14,room/size)
 x=center-size*sx*.5
 thick=max(4,int(stroke*h))
 for c,w in zip(s,widths):
  if c!=' ':
   for part in F[c].split('/'):
    pts=[]
    for pair in part.strip().split():
     u,v=int(pair[0],16),int(pair[1],16)
     if c in 'I.':u-=3
     pts.append((x+u*sx+slant*(12-v)*sx,top+v*sy))
    d.line(pts,width=thick,fill=color,joint='curve')
    for a,b in pts:
     r=thick*.496
     d.ellipse((a-r,b-r,a+r,b+r),fill=color)
     if serif and c in 'BETHFILMNPR' and b in (top,top+h):
      d.line((a-1.5*sx,b,a+1.5*sx,b),fill=color,width=int(max(2,thick*.67)))
  x+=(w+spacing)*sx
atlas=Image.new('RGB',(2048,2048))
for i,(name,sub,bg,letter) in enumerate(signs):
 bg='#'+bg;c='#'+letter
 W,H=2048,512
 board=Image.new('RGB',(W,H),bg);pen=ImageDraw.Draw(board)
 if i>=32:
  arrow=i<=45
  pen.rounded_rectangle([50,37,W-50,H-37],radius=31,width=14,outline=c)
  if arrow:
   pen.line([(256,385),(256,123)],width=52,fill=c)
   pen.line([(157,207),(256,106),(354,207)],width=42,fill=c,joint='curve')
  if sub:
   line(pen,name,177,1148,103,1455,c,.143)
   line(pen,sub,83,1148,319,1232,c,.12)
  else:line(pen,name,203,1024,151,1635,c,.146)
 else:
  classic=i in (0,2,6,8,11,16,17,28)
  ribbon=i in (1,8,13,19,22,23,24,25,29)
  symbol=i%3==1 or i in (5,15,31)
  mid=1184 if symbol else 1024
  if classic:pen.rectangle([35,32,W-35,H-32],outline=c,width=8)
  if ribbon:
   for y in [33,462]:
    pen.line((66,y,W-66,y),width=11,fill=c)
  if symbol:
   x,y=270,258
   if i==5:
    pen.rectangle((x-142,y-46,x+142,y+46),fill=c)
    pen.rectangle((x-46,y-142,x+46,y+142),fill=c)
   elif i%4==0 or i==15:
    for k in [-1,0,1]:
     pen.line((x+k*102-60,y+132,x+k*102+60,y-132),width=61,fill=c)
   else:
    sides=5+i%5
    for j in range(sides):
     a=j*2*pi/sides
     pen.line((x+76*cos(a+.57),y+76*sin(a+.57),x+166*cos(a),y+166*sin(a)),fill=c,width=36)
     pen.ellipse((x-47,y-47,x+47,y+47),fill=c)
  line(pen,name,188 if classic else 214,mid,79,1384 if symbol else 1674,c,.105 if classic else .13+.023*(i%3),5.6 if classic else 4.3,.174 if i in (1,15,19,26) else 0,classic)
  line(pen,sub,62,mid,352,1343,c,.13,8.65)
 tile=board.resize((512,128),Image.Resampling.LANCZOS)
 atlas.paste(tile,(i%4*512,i//4*128))
atlas.save(sys.argv[1])
