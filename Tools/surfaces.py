from pathlib import Path
import numpy as np
from PIL import Image
dst=Path(__file__).resolve().parents[1]/'Assets'/'Resources'
rng=np.random.default_rng(158)
N=1024
y,x=np.mgrid[:N,:N]/N
def noise(w,h=None):
    h=h or w
    a=rng.normal(size=(h,w))
    X=x*w;Y=y*h
    i=X.astype(int);j=Y.astype(int)
    u=X-i;v=Y-j
    u*=u*(3-2*u);v*=v*(3-2*v)
    return (1-v)*((1-u)*a[j,i]+u*a[j,(i+1)%w])+v*((1-u)*a[(j+1)%h,i]+u*a[(j+1)%h,(i+1)%w])
def save(name,data):
    arr=np.uint8(np.clip(data,0,255))
    Image.fromarray(arr).save(dst/(name+'.png'))
    print(name,arr.mean(),arr.std())
fine=noise(N)
cloud=noise(4)+.5*noise(9)+.35*noise(20)
grain=fine*22+noise(390)*14+noise(118)*7
fracture=np.abs(noise(6)+noise(28)*.22+noise(100)*.07)
lines=np.exp(-fracture*80)*np.clip(cloud,0,1)
tracks=sum(np.exp(-((x-i-.004*noise(1,4))/.035)**2) for i in [.16,.31,.69,.84])
save('Road',193+grain+cloud*9+noise(64,4)*4-45*lines-tracks*(27+noise(96,7)*10))
save('Grass',183+grain*1.2+cloud*23+noise(320,89)*20+noise(34)*13)
save('Stone',170+grain*.65+noise(47,26)*13+noise(17,8)*18+cloud*22-72*lines-60*(np.abs(noise(4,16)+.32*noise(11,40))<.095))
save('Water',180+noise(14,100)*34+noise(45,180)*22+noise(4,22)*23+fine*6)
save('Concrete',202+grain*.42+cloud*9+noise(34)*7-45*lines-92*((x<.004)|(y<.004))-47*((x<.008)|(y<.008)))
save('Tread',180+grain*.4-70*(np.cos((x+y*.35)*np.pi*48)>.55)-50*(np.cos(y*np.pi*12)>.7))
