# Rasterize parametric patches with padded borders into an embedded color atlas.
import numpy as np
rng=np.random.default_rng(17)
size=4096
pixels=np.zeros((size,size,4),np.float32);pixels[:,:,3]=1
x=y=height=0
uvs={}
for ob,patches in layouts.items():
 cols=np.empty(len(ob.data.vertices)*4,np.float32)
 ob.data.color_attributes['Tint'].data.foreach_get('color',cols)
 cols=cols.reshape(-1,4)
 uv=np.zeros((len(ob.data.loops),2),np.float32)
 for base,n,m,loop,rev,start in patches:
  w=n+int(not loop)
  p=cols[base:base+w*(m+1)].reshape(m+1,w,4)
  if loop:p=np.concatenate([p,p[:,0:1]],axis=1)
  scale=5 if ob==objects[0] else 3
  # Bilinear interpolation, one sample at each original vertex.
  def expand(arr):
   a=arr[:-1,None];d=arr[1:,None]-a
   r=a+d*np.arange(scale,dtype=np.float32)[None,:,None,None]/scale
   return np.concatenate((r.reshape(-1,*arr.shape[1:]),arr[-1:]))
  p=expand(expand(p).transpose(1,0,2)).transpose(1,0,2)
  if n>=40 and m>=12:
   yy,xx=np.indices(p.shape[:2])
   grain=rng.normal(0,.043,p.shape[:2])
   if ob!=objects[0]:
    grain+=.052*np.cos(2.58*xx+.42*np.sin(yy))+.037*np.sin(2.4*yy)
   p[:,:,:3]*=(1+grain[:,:,None])
  pad=6
  p=np.pad(p,((pad,pad),(pad,pad),(0,0)),mode='edge')
  h1,w1=p.shape[:2]
  if x+w1>size:x=0;y+=height;height=0
  assert y+h1<size,(x,y,h1)
  height=max(height,h1)
  pixels[y:y+h1,x:x+w1]=p
  a,bottom=np.meshgrid(np.arange(n),np.arange(m))
  pattern=np.array([[0,0],[1,0],[1,1],[0,1]])
  q=np.stack([a,bottom],-1).reshape(-1,1,2)+(pattern[::-1] if rev else pattern)
  uv[start*4:(start+n*m)*4]=(q.reshape(-1,2)*scale+np.array([x+pad+.5,y+pad+.5]))/size
  x+=w1
 layer=ob.data.uv_layers.new(name='Fabric')
 layer.data.foreach_set('uv',uv.ravel())
print('Atlas height',y+height)
im=b.data.images.new('Wuji color',width=size,height=size,alpha=False)
v=pixels[:,:,:3]
v[:]=np.where(v<=.0031308,12.92*v,1.055*np.power(np.maximum(0,v),1/2.4)-.055)
im.pixels.foreach_set(pixels.ravel());im.update();im.pack()
for m in mats.values():
 tree=m.node_tree
 tex=tree.nodes.new('ShaderNodeTexImage');tex.image=im;tex.location=(-420,290)
 tree.links.new(tex.outputs['Color'],tree.nodes['Principled BSDF'].inputs['Base Color'])
