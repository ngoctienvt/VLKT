import bpy as b, os, sys, random
from math import *
from mathutils import Vector as V
random.seed(17)
b.ops.wm.read_factory_settings(use_empty=True)
sc=b.context.scene
name='truong-vo-ky'
def rgb(h):
 return tuple((u/255)**2.2 for u in bytes.fromhex(h))
def mix(a,c,t):
 return tuple(x+(y-x)*t for x,y in zip(a,c))
def mul(c,f):return tuple(v*f for v in c)
def clamp(t):return max(0,min(1,t))
def smooth(t):
 t=clamp(t);return t*t*(3-2*t)
def g(x,w):return exp(-(x/w)**2)
def spline(pts,t):
 t=clamp(t)*(len(pts)-1);i=min(int(t),len(pts)-2);u=t-i
 return tuple(q+.5*u*(r-p+u*(2*p-5*q+4*r-s+u*(3*(q-r)-p+s))) for p,q,r,s in zip(pts[max(0,i-1)],pts[i],pts[i+1],pts[min(len(pts)-1,i+2)]))
def steps(n):return [i/n for i in range(n+1)]
skin=rgb('d69875');blush=rgb('ca705b');hair=rgb('17151c');sheen=rgb('302b32')
char=rgb('201a1e');ash=rgb('8d1e1b');steel=rgb('422728');ivory=rgb('f3ead5');silver=rgb('c08a45');gold=rgb('edb961');cord=rgb('83332f');jade=rgb('af2513')
mats={}
for key,rough,metal in [('Skin',.59,0),('Silk',.58,0),('Hair',.49,0),('Eyes',.41,0),('Metal',.38,.78),('Jade',.19,.12),('Leather',.46,0)]:
 m=b.data.materials.new(key);m.use_nodes=True
 tree=m.node_tree;bs=tree.nodes.get('Principled BSDF')
 attr=tree.nodes.new('ShaderNodeVertexColor');attr.layer_name='Tint';attr.location=(-450,200)
 tree.links.new(attr.outputs[0],bs.inputs['Base Color'])
 bs.inputs['Roughness'].default_value=rough;bs.inputs['Metallic'].default_value=metal
 if key=='Eyes':bs.inputs['Specular IOR Level'].default_value=.13
 if key=='Skin':
  bs.inputs['Subsurface Weight'].default_value=.055;bs.inputs['Subsurface Scale'].default_value=.007
 if key=='Silk':
  bs.inputs['Sheen Weight'].default_value=.075
 mats[key]=m
objects=[];layouts={};patches=[]
def start(label,weight,material='Silk'):
 global vs,cs,fs,ms,ws,part,binding,mat
 vs=[];cs=[];fs=[];ms=[];ws=[];part=label;binding=weight;mat=material
def finish():
 mesh=b.data.meshes.new(part)
 mesh.from_pydata(vs,[],fs);mesh.update()
 ob=b.data.objects.new(part,mesh);sc.collection.objects.link(ob);objects.append(ob);layouts[ob]=patches.copy();patches.clear()
 for k in dict.fromkeys(ms):mesh.materials.append(mats[k])
 ids={k:i for i,k in enumerate(dict.fromkeys(ms))}
 mesh.polygons.foreach_set('material_index',[ids[k] for k in ms])
 mesh.polygons.foreach_set('use_smooth',[True]*len(fs))
 col=mesh.color_attributes.new(name='Tint',type='FLOAT_COLOR',domain='POINT')
 col.data.foreach_set('color',[v for c in cs for v in (*c,1.)])
 groups={}
 for i,w in enumerate(ws):
  for bone,power in w.items():
   if power<=0:continue
   if bone not in groups:groups[bone]=ob.vertex_groups.new(name=bone)
   groups[bone].add([i],power,'REPLACE')
 print(part,len(vs),flush=True)
def grid(n,m,fn,loop=True,rev=False,material=None):
 patches.append((len(vs),n,m,loop,rev,len(fs)))
 base=len(vs);w=n if loop else n+1
 for j in range(m+1):
  for i in range(w):
   p,c=fn(i/n,j/m);vs.append(tuple(x*.01 for x in p));cs.append(mul(c,1+.033*cos(tau*i/w)*sin(pi*j/m)))
   ws.append({binding:1} if isinstance(binding,str) else binding(*p))
   if j and i<n:
    k=base+j*w+i;l=base+j*w+(i+1)%w
    f=(k-w,l-w,l,k)
    fs.append(f[::-1] if rev else f);ms.append(material or mat)
def oval(x,y,z,a,d,h,c,material=None,n=16,m=10):
 def fn(u,t):
  r=pi*(t-.5)*.999
  return (x+a*cos(r)*sin(tau*u),y-d*cos(r)*cos(tau*u),z+h*sin(r)),c
 grid(n,m,fn,material=material)
def line(points,r,c,material=None,n=6,sub=3):
 count=(len(points)-1)*sub
 path=[V(spline(points,t)) for t in steps(count)]
 axes=[];side=V((0,-1,0))
 for i,p in enumerate(path):
  d=(path[min(count,i+1)]-path[max(0,i-1)]).normalized()
  if abs(d.dot(side))>.98:side=V((1,0,0)) if abs(d.x)<.95 else V((0,0,1))
  side=(side-d*side.dot(d)).normalized();axes.append((side,d.cross(side)))
 def fn(u,t):
  i=round(t*count);a,h=axes[i];size=r(t) if callable(r) else r
  da,dh=size if isinstance(size,tuple) else (size,size)
  return path[i]+a*(da*cos(tau*u))+h*(dh*sin(tau*u)),c(t) if callable(c) else c
 grid(n,count,fn,material=material)
def loft(rows,c,n=48,sub=3,material=None):
 def fn(u,t):
  z,x,y,a,d=spline(rows,t)
  return (x+a*sin(tau*u),y-d*cos(tau*u),z),c(t,u) if callable(c) else c
 grid(n,(len(rows)-1)*sub,fn,material=material)
def blend(a,b,t):return {a:1-clamp(t),b:clamp(t)}
