"""Book cloth, cream paper, gutter, and cartographic ground for the world-space menu."""
from pathlib import Path
import struct
import zlib
import numpy as np

scale=2
w,h=980*scale,584*scale
y,x=np.mgrid[0:h,0:w].astype(np.float32)/scale
x-=490
y=292-y
rng=np.random.default_rng(907)
noise=rng.normal(0,1,(h,w)).astype(np.float32)
def rounded(cx,cy,width,height,radius):
    a=np.abs(x-cx)-width/2+radius
    b=np.abs(y-cy)-height/2+radius
    return np.hypot(np.maximum(a,0),np.maximum(b,0))+np.minimum(np.maximum(a,b),0)-radius
cover=rounded(0,0,978,567,13)
weave=2*np.sin(x*5)+1.4*np.sin(y*5.6)+noise*1.6
rgb=np.array([40,65,58])+weave[:,:,None]
def tint(mask,color):
    global rgb
    rgb+=np.clip(mask,0,1)[:,:,None]*(np.asarray(color)-rgb)
stitch=rounded(0,0,966,555,10)
tint((abs(stitch)<.7)*((np.floor((x+y)/3.2)%2)==0)*.62,[155,150,119])
for i in range(3):
    edge=rounded(0,-3+i*1.65,945-i*2.7,536,7)
    tint(-edge*2,np.array([151,137,110])+i*11+noise[:,:,None]*1.3)
page=rounded(0,3,936,532,5)
shade=9*np.exp(-((abs(x)-19)/16)**2)-31*np.exp(-(x/9)**2)-5*np.exp(-((abs(x)-454)/10)**2)
fibres=noise*1.3+.6*np.sin(x*.078+y*.034)+.55*np.cos(y*.13-x*.011)
tint(-page*2,np.array([230,218,191])+(shade+fibres)[:,:,None])
# Survey contours under the printed route, clipped to the map frame.
map_area=(x>=-437)&(x<=-39)&(y>=-150)&(y<=158)
field=(39*np.sin(x*.019+y*.011)+26*np.cos(y*.025-x*.008)+13*np.cos(x*.033-y*.027)+y*.22)
levels=abs((field+3.1)%6.2-3.1)
tint(map_area*(levels<.44)*.35,[126,137,108])
grid=(abs((x+437)%43)<.6)|(abs((y+150)%43)<.6)
tint(map_area*grid*.37,[128,145,129])
# Two woven page tabs with shallow fishtail cuts.
for center,color in [(281,[66,93,76]),(392,[143,62,47])]:
    ribbon=(abs(x-center)<50)&(y<274)&(y>234+7*(1-abs(x-center)/50))
    tint(ribbon,np.array(color)+(noise+1.6*np.cos(x*3))[:,:,None])
alpha=np.clip(.5-cover,0,1)*255
rgba=np.ascontiguousarray(np.dstack((rgb,alpha)).clip(0,255).astype('uint8'))
def chunk(name,data):
    return struct.pack('>I',len(data))+name+data+struct.pack('>I',zlib.crc32(name+data)&0xffffffff)
data=b''.join(b'\0'+row.tobytes() for row in rgba)
png=b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>2I5B',w,h,8,6,0,0,0))+chunk(b'IDAT',zlib.compress(data,7))+chunk(b'IEND',b'')
target=Path(__file__).resolve().parents[1]/'LastDeliveryBoris/Assets/Resources/UI/ShiftLedger.png'
target.write_bytes(png)
