"""Original geometric lettering for shops, route banners and the workshop."""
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
