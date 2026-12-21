start('01 Portrait','Head','Skin')
# Cross sections from chin to crown.
profile=[(157.07,.65,6.7,1),(157.5,2.85,8.42,2.6),(158.8,4.48,9.0,4.55),(160.4,5.61,9.16,6.62),(162.4,6.52,9.02,8.3),(164.4,7.15,9.14,9.45),(166.4,7.46,9.35,10.23),(168.4,7.35,9.3,10.6),(170.4,7.44,9.45,10.6),(172.4,7.49,9.24,10.18),(174.4,7.22,8.66,9.45),(176.4,6.41,7.4,8.15),(178.4,4.48,5.1,5.9),(179.6,2.3,2.6,3.6),(180,.1,.1,.5)]
def section(z):
 i=next((i for i in range(len(profile)-1) if profile[i+1][0]>=z),len(profile)-2)
 return spline(profile,(i+(z-profile[i][0])/(profile[i+1][0]-profile[i][0]))/(len(profile)-1))[1:]
def features(x,z):
 a=abs(x)
 return (-.95*g(a-3.28,1.91)*g(z-167.65,1.25)+.42*g(a-3.1,2.36)*g(z-169.42,.86)
 -.25*g(a-5.15,1.6)*g(z-162.5,1.6)+.62*g(a-4.08,2.33)*g(z-165.53,1.47)+.42*g(x,2.65)*g(z-161.61,1.36)
 +1.17*g(x,.87)*g(z-165.96,3.06)+1.62*g(x,1)*g(z-164.21,.88)
 +.86*g(a-1.04,.6)*g(z-163.87,.59)+.57*g(x,1.9)*g(z-158.68,1)
 -.18*g(x,1.8)*g(z-160.12,.39)+-.162*g(a-2.38-.47*(163.8-z),.5)*g(z-162.42,1.32)+.19*g(a-1.79,.67)*g(z-162.85,1.19)
 +.24*g(a-3.33,1.28)*g(z-166.63,.45)-.09*g(a-3.33,1.5)*g(z-166.25,.23)+.17*g(a-.37,.23)*g(z-162.58,.66))
def front(x,z):
 w,f,d=section(z)
 return -f*max(0,1-(x/w)**2)**.414-features(x,z)
def face(u,t):
 z=157.07+22.93*t;x=section(z)[0]*sin(tau*u);q=cos(tau*u)
 y=front(x,z) if q>=0 else -q*section(z)[2]
 a=abs(x);c=mix(skin,blush,.32*g(a-4.25,1.85)*g(z-165,1.38)+.32*g(x,1.58)*g(z-164,.9))
 c=mix(c,rgb('874535'),.63*g(a-3.23,2.04)*g(z-167.89,.92)+.24*g(x,1.73)*g(z-163.47,.34))
 weight=smooth((q-.32)/.42)*smooth((z-157.86)/1.93)*smooth((173-z)/1.63)
 c=mix(c,tone(x,z),weight*(.56-.33*g(z-169,1.11)-.22*g(z-161.4,.67)))
 shadow=g(z-159.6,2.4)*(.42+.58*g(a-4,2))+g(z-162.5,.52)*g(x,2.2)
 c=mix(c,rgb('574540'),.19*shadow+.15*g(a-3,1.8)*g(z-166.6,.52))
 c=mix(c,blush,.16*g(a-4,2.3)*g(z-165,1.2))
 return (x,y,z),mul(c,1+.028*sin(x*12+cos(z*8))*sin(z*14))
grid(192,158,face)
for s in [-1,1]:
 oval(s*7.29,-.02,165.72,1.22,1.05,2.27,skin)
 oval(s*7.69,-.88,165.93,.65,.26,1.37,blush)
 line([(s*x,-1.08,z) for x,z in [(7.5,165),(7.96,166),(7.86,166.75),(7.42,166.61)]],.145,skin)
 def trace(pts,r,c,off=.08,material=None):
  line([(s*x,front(x,z)-off,z) for x,z in pts],r,c,material,8,4)
 trace([(.53,163.72),(.81,163.7),(1.08,163.77),(1.28,163.68)],lambda t:.017+.082*sin(pi*t),rgb('582d27'),.045)
 def eye(u,v):
  a=1.52+3.11*u;h=sin(pi*u)**.77
  z=167.4+.24*u+h*(-.33+.84*v)
  return (s*a,front(a,z)-.042-.29*h*(1-.52*(2*v-1)**2),z)
 grid(32,10,lambda u,v:(eye(u,v),mix(rgb('c5b6a6'),rgb('966352'),.64*abs(2*u-1)**4+.32*v**5)),False,s<0,'Eyes')
 for v in [0,1]:
  p=[eye(u,v) for u in steps(16)]
  line(p,lambda t:.017+(.048 if v else .016)*sin(pi*t)**.56,rgb('482821') if v else rgb('844a3d'),'Skin',7,1)
  def lid(u,t):
   (x,y,z)=eye(u,v);z+=(1 if v else -1)*t*(.23+.44*sin(pi*u))
   return (x,y*(1-t)+t*(front(x,z)-.012),z),mix(rgb('995745'),skin,t)
  grid(32,5,lid,False,(s<0)==bool(v))
 trace([(1.66,167.99),(2.64,168.41),(3.86,168.54),(5.01,168.11),(5.63,167.88)],lambda t:.005+.025*sin(pi*t),rgb('874633'),.09)
 def iris(u,t):
  ang=tau*u;r=.619*(.01+.99*t);x=3.08+r*sin(ang);z=167.59+r*cos(ang)
  f=(x-1.52)/3.11;h=sin(pi*f)**.77
  v=clamp(((z-167.4-.24*f)/h+.33)/.84)
  p=eye(f,v)
  col=rgb('130c09') if t<.53 or t>.88 else mix(rgb('69462b'),rgb('2a1718'),.5+.5*cos(ang))
  return (p[0],p[1]-.048,p[2]),col
 grid(32,9,iris,True,s<0,'Eyes')
 oval(s*3.08-.19,eye(.45 if s==1 else .51,.66)[1]-.112,167.88,.074,.059,.074,ivory,'Eyes',10,6)
 def brow(u,v):
  x=.99+5.06*u;z=168.94+1.24*u-.87*u**4+(.046+.49*sin(pi*u)**.62)*(v-.5)*(1-u**6)
  return (s*x,front(x,z)-.075-.042*sin(pi*v),z),mix(rgb('533828'),rgb('986748'),.53*(1-u)**6+.3*v**4)
 grid(28,5,brow,False,s<0,'Hair')
 for i in range(62):
  u=i/70; h=random.uniform(.68,1.19)
  line([V(brow(u+k,v*h)[0])+V((0,-.055,0)) for k,v in [(0,-.1),(.041,.63),(.109,.96)]],lambda t:.004+.019*sin(pi*t)**.5,rgb('32221e'),'Hair',4,2)
def mouth(x):return 161.48+.052*g(x,.42)-.064*g(abs(x)-1.28,.72)+.13*(x/2.4)**4
for s in [-1,1]:
 def lips(u,t):
  x=(u-.5)*4.77;h=sin(pi*u)**.69
  z=mouth(x)+s*h*t*((.41+.13*g(abs(x)-.55,.32)) if s>0 else .55)
  return (x,front(x,z)-.016-h*(.094+.096*sin(pi*t))*(1-t**3),z),mix(rgb('693325'),rgb('9c5749') if s>0 else rgb('bc7361'),smooth(t*1.62))
 grid(40,8,lips,False,s<0)
finish()
