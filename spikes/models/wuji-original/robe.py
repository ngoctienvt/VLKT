def torso(x,y,z):
 if z>147:return blend('Chest','Neck',(z-147)/8)
 return blend('Hips','Chest',(z-103)/23)
start('03 Neck and inner robe',torso,'Skin')
loft([(141,0,.8,9,8),(147,0,.7,6.3,6.5),(152,0,.69,5.06,5.95),(158,0,.51,4.86,5.2),(162,0,.65,5.41,5.7)],skin)
finish()
start('04 Sacred Flame robe',torso)
upper=[(97,0,0,15,10.35),(104,0,0,14,10.6),(111,0,0,14.65,11.35),(120,0,0,16.4,11.8),(131,0,0,19,12.55),(137,0,.1,20.23,12.3),(141,0,.65,21,10.45),(144,0,.74,19.25,8.65),(146.8,0,.63,12,7.7),(148.33,0,.56,5.68,5.7)]
def torso_surface(u,t):
 z,x,y,w,d=spline(upper,t);a=tau*u
 f=(sin(a*13+5*t)+.56*sin(a*23-4*t)+.4*sin(7*a+6*t))*(.46-.23*t)
 f+=.64*sin(62*t+6*sin(a))*g(z-111,6)
 return ((w+f)*sin(a),y-(d+f)*cos(a),z-5.9*smooth((z-138)/10)*max(0,cos(a))**6),mul(ash,.94+.21*f+.11*cos(a*3))
grid(84,48,torso_surface)
def inner(u,t):
 a=tau*u;v=cos(a)
 z=135.4+t*(16.1-6.74*max(0,v)**4)
 return ((12-5.91*t)*sin(a),-(13.68-6.75*t)*v-4.94*t*max(0,v)**4,z),mul(ivory,.81+.08*sin(a*13+t))
grid(68,10,inner)
line([inner(u,1)[0] for u in steps(68)],.2,ivory,sub=1)
# Pleated lower garment, outer wrap and inner skirt.
def skirt(x,y,z):
 return blend('Hips','Hem',(96-z)/55)
binding=skirt
def drape(u,t,outer):
 a=(.49+u*(tau-.76)-.69*t+.08*sin(4*t)) if outer else u*tau
 f=sin(12*a+1.42*t)+.39*cos(23*a-1.78*t)+.5*cos(6*a+t)
 w=16+13*(1-t)**1.43;d=11+10*(1-t)**1.56
 h=13 if not outer else 26+4.2*cos(a)+8*cos(a-.2)**9
 z=h+(105-h)*t+(1-t)**3*(1.07*f-4*sin(a))
 r=((1.69-1.14*t)*f+(1.85 if outer else -1.48))-2.86*smooth((t-.91)/.09)
 return ((w+r)*sin(a)-2.8*(1-t)**2,3.6*(1-t)**2-(d+r)*cos(a),z),mul(ash if outer else char,.8+.18*f+.17*t+.08*sin(4*a))
for outer in [False,True]:
 grid(112,32,lambda u,t:drape(u,t,outer),not outer)
 def stripe(u,t):
  p,c=drape(u,.004+.077*t,outer)
  return (p[0]*1.013,p[1]*1.015,p[2]),mul(char if outer else steel,.78+c[0]*1.6)
 grid(112,4,stripe,not outer)
 for v in [.012,.067]:
  line([stripe(t,v/.077)[0] for t in steps(112)],.105 if outer else .077,silver if outer else steel,n=5,sub=1)
for u in [0,1]:
 def edge(t,v):
  p,c=drape(u+(.025*v if u==0 else -.025*v),t,True)
  return (p[0]*1.016,p[1]*1.022,p[2]),char
 grid(5,36,lambda u,t:edge(t,u),False,u==1)
 for v in [.03,.87]:
  line([edge(t,v)[0] for t in steps(40)],.11,silver if v<.2 else steel,n=6,sub=1)
# Embroidered fire along the wrap, following the folds and skirt weights.
def flame(surface,width,height):
 for k in (-1,0,1):
  def stitch(v,t):
   w=sin(pi*t)**.72
   dx=(.25 if k==0 else .174)*w*(2*v-1)
   x=k*(.14+.47*sin(2*t))+.16*sin(t*6)+dx
   y=t*(1-.35*abs(k))
   pos=surface(x*width,y*height)
   return pos,mix(rgb('983310'),gold,.34+.5*sin(pi*v)+.15*t)
  grid(6,21,stitch,False)
for i in range(20):
 def hem(x,y):
  (px,py,pz),_=drape((i+.5)/20+x,.081+y,True)
  return (px*1.014,py*1.018,pz)
 flame(hem,.021,.167 if i%2==0 else .107)
binding=torso
def insignia(x,y):
 (px,py,pz),_=torso_surface(.097+x,.342+y)
 return (px*1.023,py*1.036,pz)
flame(insignia,.049,.196)
# Crossover collar, ivory underlayer, brocade facing.
for s in [-1,1]:
 rows=[(104,-9,-5.6,4.6),(112,-8.8,-10.26,5.6),(123,-3.1,-13.55,6.6),(132,2.02,-13.11,6.74),(140,6.57,-10.88,6.72),(145,8.14,-8.09,6.41),(149,8.4,-4.44,6.03),(153,6.61,.47,5.17),(153,5.39,5.1,5.25),(153,.01,6.43,4.59)]
 if s==1:rows=[(124,.26,-12.87,1.5)]+rows[3:]
 def collar(v,t):
  z,x,y,w=spline(rows,t)
  f=(v-.5)*w
  a=1.57*smooth((z-142)/9)*smooth((y+8)/8)+1.37*smooth(y/6.4)
  h=1.33*sin(pi*v)
  px=x+f*cos(a)+h*sin(a)
  py=y+f*sin(a)-h*cos(a)+.31*f*(1-smooth((z-143)/7))
  return (s*px,py-(.68 if s<0 else 0),z-f*(.18+.71*smooth((z-138)/12))),mul(ivory if v<.27 else (char if v<.39 or v>.92 else rgb("541414")),.7+.31*sin(pi*v))
 grid(24,48,collar,False,s<0)
 for v,r,c in [(.01,.13,ivory),(.265,.12,ivory),(.35,.069,gold),(.89,.086,silver),(1,.14,char)]:
  line([collar(v,t)[0] for t in steps(47)],r,c,sub=1)
finish()
