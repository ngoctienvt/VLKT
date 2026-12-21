# Three overlapping lamellae, attached to the same arm as the sleeve.
for j in range(3):
 def plate(u,t):
  a=(u-.5)*4.55
  z=138.5-4.42*j+6.64*t+1.55*cos(a)-1.28*g(a,.42)*(1-t)
  r=11.86-.24*j-1.19*t-4.5*t*t*(j==0)
  x=19.4+1.58*j-1.6*t
  return (s*(x+r*cos(a)),.22+r*sin(a),z),mul(rgb('322123') if j==0 else char,.77+.18*cos(a*8)+.22*t)
 if j==0:
  def dome(u,v):
   x,y,z=plate(u,1)[0]
   return (x*(1-v)+s*15*v,y*(1-v),z*(1-v)+146*v+.72*sin(pi*v)),rgb('342226')
  grid(44,9,lambda u,v:dome(u,.999*v),False,s<0,'Leather')
 grid(44,9,plate,False,s<0,'Leather')
 for t,r,c in [(0,.32,silver),(.155,.09,gold),(.95,.21,steel)]:
  line([plate(u,t)[0] for u in steps(44)],r,c,'Metal',6,1)
 for k in range(9):
  oval(*plate(.06+.11*k,.39)[0],.33,.33,.33,gold,'Metal',8,5)
# Hammered flame on the front of the shoulder.
for k in [-1,0,1]:
 def tongue(t):
  u=.152+.038*k*(.35+sin(t*2.3))+.017*sin(6*t)
  p=V(plate(u,.22+t*(.7-.2*abs(k)))[0])
  return p+V((0,-.2,0))
 line([tongue(t) for t in steps(12)],lambda t:.018+.39*sin(pi*t)**.7,gold,'Metal',6,1)
