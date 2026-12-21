from PIL import Image, ImageDraw
import numpy as np
a=np.array(Image.open('00.png').convert('RGBA'),dtype=float)
y,x=np.indices(a.shape[:2])
r,g,b=a[:,:,:3].copy().transpose(2,0,1)
v=(r+g+b)/3
def tint(mask,base,slope):
 a[mask,:3]=np.array(base)+v[mask,None]*np.array(slope)
tint((x<512)&(y<512),(3,5,10),(.123,.15,.19))
tint((x>512)&(y<265)&(r>g*1.105)&(g>b*1.09)&(r>55)&(((x<779)&(y>178))|((x>790)&(x<879)&(y<162))|((x<714)&(y<55))),(13,18,25),(.36,.415,.455))
tint((x>=512)&(y<768)&(abs(r-b)<25)&(v<100),(8,14,18),(.82,.96,1.1))
tint((x<258)&(y>515)&(b>r*.92),(8,13,19),(.29,.36,.43))
face=(x>=257)&(x<510)&(y>560)&(y<758)
a[face,:3]=a[face,:3]*[1.07,1.14,1.18]+[15,11,10]
im=Image.fromarray(np.clip(a,0,255).astype('uint8')).resize((2048,2048),Image.Resampling.LANCZOS)
d=ImageDraw.Draw(im)
for side in [-1,1]:
 def pt(i,j):return (768+side*i*2,j*2)
 def poly(coords,c):d.polygon([pt(*p) for p in coords],fill=c)
 def dot(i,j,r,c):
  u,w=pt(i,j);d.ellipse((u-r*2,w-r*2,u+r*2,w+r*2),fill=c)
 poly([(10,605),(27,597),(46,592),(57,594),(43,597),(21,606),(12,608)],'#241e21')
 poly([(16,625),(22,616),(39,611),(55,612),(48,620),(34,626)],'#301d1a')
 poly([(18,624),(26,617),(43,615),(49,616),(40,622),(31,624)],'#ead6bc')
 dot(33,619,5.5,'#43281e');dot(33,618,4,'#18141a');dot(32,617,1.5,'#fffbe8')
 poly([(16,623),(22,615),(39,611),(55,612),(48,615),(32,615),(23,619)],'#201519')
for i in range(2,159,19):
 d.line([(2*i,1386),(2*i+19,1425),(2*i+38,1386),(2*i+19,1347),(2*i,1386)],fill='#c3c6c6',width=3)
im.save('ink.png')
