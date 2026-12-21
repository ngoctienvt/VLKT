start('02 Swept hair','Head','Hair')
def cap(u,t):
 a=u*tau;q=cos(a);x=abs(sin(a))
 z0=165.5+7.55*q-1.62*x**4-.55*g(x,.155)+.29*sin(3*a)
 z=z0+(179.97-z0)*sin(t*pi/2)
 w,f,d=section(z);r=.19+.57*sin(t*pi*.89)+.042*sin(54*a+6*t)
 return ((w+r)*sin(a),-(f+r)*q**.828 if q>0 else -(d+r)*q,z+1.08*t),mix(hair,sheen,.2+.11*sin(a*47+3*t))
grid(112,36,cap)
for s in (-1,1):
 for j in range(16):
  k=j/15
  pts=[(5.25,-6.9,175),(6.25,-6.75,172),(6.62,-5.2,169),(6.97,-4.61,165),(6.44,-4.45,161),(6.86,-3.47,157)]
  line([(s*(x+.69*k+.16*sin(i+k*7)),y+.68*k,z+k*i*.92) for i,(x,y,z) in enumerate(pts)],lambda t:.009+.116*(1-t)**.76,mix(hair,sheen,random.random()*.68),n=5)
for i in range(130):
 u=(i+random.random()*.65)/130
 offset=random.uniform(-.043,.033)
 pts=[cap(u+.017*sin(t*pi),max(0,t+offset*(1-t)))[0] for t in steps(10)]
 line(pts,lambda t:.006+.042*sin(pi*t),mix(hair,sheen,random.uniform(.02,.35)),n=5,sub=2)
for i in range(98):
 u=random.uniform(-.237,.237)
 p=V(cap(u,0)[0]);p.z-=random.uniform(.05,.53);p.y-=.05
 line([p,cap(u+.004,.045)[0],cap(u+.013,.14)[0]],lambda t:.004+.032*t,mix(hair,sheen,random.random()),n=4,sub=2)
for s in [-1,1]:
 for j in range(4):
  line([(s*(6.75+j*.14),-3.9+j*.38,171),(s*(7.02+.1*j),-3.25+j*.49,168.6),(s*(7.18+j*.09),-2.49+j*.36,166.85),(s*(7.01+.11*j),-2.25+j*.16,164.57+j*.45)],lambda t:.023+.354*(1-t),hair)
loft([(179.6,0,3,2.2,2),(181.6,0,3,3.02,2.91),(183,0,3,3.21,3.15),(183.15,0,3,2.7,2.67)],char)
for z in [181.4,182.8]:
 line([(3.22*sin(tau*t),3-3.12*cos(tau*t),z) for t in steps(25)],.125,gold,'Metal',6,1)
oval(0,3.65,184.75,3.74,3.87,2.95,hair,n=32,m=16)
for i in range(22):
 a=i*tau/22
 line([(3.75*cos(v)*sin(a),3.65-3.9*cos(v)*cos(a),184.75+2.96*sin(v)) for v in [t*2.2-.74 for t in steps(10)]],.093,mix(hair,sheen,random.random()*.7),sub=1)
line([(-6,3,182.6),(0,3,182.23),(6.5,3,181.76)],lambda t:.06+.18*t,gold,'Metal')
oval(6.5,3,181.76,.65,.56,.59,jade,'Jade')
for j in range(23):
 f=(j-11)/11;wisp=random.uniform(-1.4,1.4)
 line([(f*2,5,181),(f*5,9,175),(f*6,11.5,165),(f*7,12.8,152),(f*8+2.2+wisp,15+wisp,139),(f*6+6+wisp*1.6,16+wisp,123+5*f*f),(f*4+8+wisp*3,14+wisp,109+random.uniform(-8,16))],lambda t:(1-t**4+.015,.95*(1-t**3)+.018),mix(hair,sheen,random.random()*.27),n=8,sub=5)
finish()
