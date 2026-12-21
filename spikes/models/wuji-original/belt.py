start('08 Belt and fittings','Hips','Leather')
def band(u,t):
 a=tau*u;f=sin(12*a+1.42)+.39*cos(23*a-1.78)+.5*cos(6*a+1)
 r=.15*cos(t*7*pi)+.32*sin(t*5*pi+2*sin(a))+.32*f
 return ((18.94-2.44*t+r)*sin(a),-(14.32-.84*t+r)*cos(a),99.3+t*10.07+.82*sin(a-.37)),mul(rgb('342931'),.88+.42*r)
grid(96,24,band)
for t,r,c in [(0,.37,char),(.072,.13,gold),(.16,.17,cord),(.82,.2,cord),(.925,.13,gold),(1,.34,char)]:
 line([band(u,t)[0] for u in steps(96)],r,c,'Metal' if c==gold else 'Leather',sub=1)
for i in range(12):
 a=i*tau/12
 if i==0:continue
 p=band(i/12,.5)[0]
 oval(*p,1.18,.82,1.24,gold,'Metal')
 q=V(p)+V((sin(a)*.57,-cos(a)*.58,0))
 oval(*q,.68,.52,.79,char,'Metal')
for r,c,d in [(4.28,char,-14.4),(3.98,gold,-14.66),(3.46,char,-14.81),(2.87,gold,-15),(2.54,jade,-15.35)]:
 oval(0,d,104,r,.61,r,c,'Jade' if c==jade else 'Metal',32,12)
for i in range(8):
 a=tau*i/8
 oval(3.24*sin(a),-15.53,104+3.24*cos(a),.23,.23,.23,gold,'Metal')
for s in [-1,1]:
 line([(s*x,-16.01,z) for x,z in [(0,102.42),(1.11,103.55),(1.3,104.59),(.63,104.05),(.03,105.76),(.08,103.32)]],.087,gold,'Metal')
finish()
start('09 Jade pendant','Hips','Silk')
for s in [-1,1]:
 line([(s*2,-14.4,102),(5+s,-14.84,99),(9+s,-14.3,92),(11+s*.27,-14.88,87)],.19,cord)
for z,r,c in [(87,.93,gold),(85.46,1.1,jade),(84.13,.56,gold),(77,.68,gold),(75.91,.9,cord)]:
 oval(11,-15,z,r,r,r,c,'Jade' if c==jade else 'Metal')
for r,d,c in [(2.56,.74,jade),(3.19,.13,gold),(1.83,.11,gold)]:
 line([(11+r*sin(u*tau),-15,80.62+r*cos(u*tau)) for u in steps(36)],d,c,'Jade' if c==jade else 'Metal',10,1)
for i in range(13):
 u=i*tau/13
 line([(11,-15,76),(11+.61*cos(u),-15+.54*sin(u),74.9),(11.64+cos(u),-15.61+sin(u),70),(13+1.46*cos(u),-17.09+1.4*sin(u),62+random.random()*2)],lambda t:.18+.21*t,mul(cord,.63+random.random()*.6),sub=4)
line([(11+.84*sin(u*tau),-15+.87*cos(u*tau),74.36) for u in steps(18)],.25,gold,'Metal',sub=1)
finish()
