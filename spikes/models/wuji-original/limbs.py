for s,side in [(1,'.L'),(-1,'.R')]:
 def arm_weights(x,y,z):
  if z>100:return blend('Forearm'+side,'Arm'+side,(z-105)/10)
  return blend('Hand'+side,'Forearm'+side,(z-82)/6)
 start('05 Cloud sleeve'+side,arm_weights)
 sleeve=[(96,31,-4.35,5.71,5.47),(100,30.33,-3.55,6.46,6.64),(101,29.73,-3.51,7.92,8),(105,29.2,-2.48,8.51,9.15),(108,28.47,-1.77,7.81,8.62),(112,27.53,-.56,8.6,9.67),(118,26.32,.06,8.19,9.45),(127,24,.11,8.56,9.45),(136,21.51,.41,8.4,9.38),(141,19,.34,7.64,8.42),(144,17,.39,5.45,6.91),(145.1,15,.43,.24,.25)]
 def arm(u,t):
  z,x,y,w,d=spline(sleeve,t);a=tau*u
  f=.55*sin(9*a+3*t)+.38*cos(14*a+7*t)+.83*sin(38*t+4.77*cos(a+.27*s)+2.51*sin(2*a+9*t))*g(z-111,12)+.44*sin(57*t+2*sin(a*3+t*6))*g(z-107,10)
  f*=smooth((146-z)/6)*smooth((z-96)/5)
  return (s*(x+sin(a)*(w+f)),y-cos(a)*(d+f),z+1.13*sin(a)*sin(pi*t)),mul(ash,.99+.19*f+.11*sin(17*t+3*a))
 grid(44,46,arm,True,s<0)
 def cuff(u,t):
  a=tau*u;r=4.39+3.18*t+.24*sin(pi*t)
  return (s*(34-3.8*t+r*sin(a)),-8+4.7*t-r*cos(a),83.22+t*17+1.17*sin(a)),mul(char,.94+.17*sin(7*a))
 grid(40,12,cuff,True,s<0,'Leather')
 for t,r,c in [(0,.39,steel),(.062,.145,silver),(.18,.135,silver),(.72,.12,silver),(.92,.17,silver),(1,.44,char)]:
  line([cuff(u,t)[0] for u in steps(40)],r,c,sub=1)
 for j in range(9):
  for a in [-1,1]:
   line([cuff((j+a*t)/9,.18+.54*t)[0] for t in steps(8)],.126,silver,sub=1)
 exec(open('pauldron.py').read())
 finish()
 start('06 Hand'+side,arm_weights,'Skin')
 loft([(73.5,s*35,-10.11,1.56,2.93),(75.5,s*35,-9.85,2.09,4.04),(79.44,s*34.83,-9.24,2.05,3.73),(83,s*34,-8.23,2.47,3.05),(87,s*33.2,-6.86,3,3.48)],skin,24)
 for j in range(4):
  y=-13.06+1.91*j;h=[6.64,7.25,6.72,5.36][j]
  line([(s*35,y,75.43),(s*35.16,y-.39,73.66),(s*34.5,y-.96,75-h*.57),(s*(33-.25*j),y-1,75-h*.9),(s*(32.28-.25*j),y-.81,75-h)],lambda t:(.98-.31*t)*(.04+.96*smooth((1-t)*8)),lambda t:mix(skin,blush,t*.19),n=10)
 line([(s*34,-10.7,80.3),(s*33.45,-12,78.49),(s*32.52,-13.88,76.64),(s*32.28,-14.76,73.95),(s*32.65,-14.87,73.18)],lambda t:(1.65-.8*t)*(.03+.97*smooth((1-t)*6)),skin,n=12)
 finish()
 def leg(x,y,z):
  if z>24:return blend('Shin'+side,'Thigh'+side,(z-47)/11)
  return blend('Foot'+side,'Shin'+side,(z-8)/6)
 start('07 Leg'+side,leg)
 loft([(30,s*12,-.73,6,5),(40,s*11.88,-1.14,7.36,6.88),(51,s*11.7,-2,7.05,7.76),(63,s*10.57,-1.6,8.25,8.13),(81,s*8.44,0,8.9,9.82),(97,s*7.43,.24,8.5,10.03)],char,28)
 mat='Leather'
 loft([(4,s*12,0,4.78,6.33),(11,s*12,.08,4.39,5.49),(16,s*12,-.27,4.84,5.1),(21,s*12,-.38,5.12,5.21),(29,s*12,-.67,6,5.89),(37,s*12,-.77,7.65,7.55)],rgb('241f23'),28)
 for z,c in [(15,char),(16.5,steel),(33,steel),(35,char)]:
  w=4.92 if z<20 else 7.24
  line([(s*12+w*sin(tau*u),-.38-w*cos(tau*u),z+1.03*sin(tau*u)) for u in steps(28)],.4,c,sub=1)
 for sole in [False,True]:
  rows=[(0,5.14,12.23,-6.07),(1.09,5.49,12.74,-6.13),(2.01,5.27,12.66,-6.17)] if sole else [(1.78,5.25,12.67,-6.19),(4.52,5.35,12.66,-6.33),(6.96,4.96,11.73,-6.44),(8.61,4.53,8.47,-3.14),(11,4.38,5.46,-.28),(13,4.01,4.9,-.07)]
  def shoe(u,t):
   z,w,d,y=spline(rows,t);a=tau*u;dy=y-d*cos(a)
   return (s*12+w*sin(a)-s*.18*dy,dy,z+.84*g(dy+18,2.25)),(rgb('514038') if sole else rgb('26232a'))
  grid(36,len(rows)*3,shoe)
  if sole:oval(s*13.12,-6.03,.71,5.01,11.92,.71,rgb('241f23'))
  else:line([shoe(u,.19)[0] for u in steps(36)],.15,steel,sub=1)
 finish()
