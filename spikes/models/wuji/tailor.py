import bpy as b, mathutils as m, os,sys
from math import *
sys.path.insert(0,os.getcwd())
from source import g,ps,blob,json,struct
V=m.Vector
b.ops.wm.read_factory_settings(use_empty=True)
verts=[];colors=[];faces=[];joints=[];weights=[]
def vertex(x,y,z,col,bone):
 t=max(0,min(1,(z-2.03)*5)) if bone==13 else 0
 joints.append((bone,14,0,0));weights.append((1-t,t,0,0))
 verts.append((x,y,z));colors.append(tuple((u/255)**2.2 for u in col)+(1,))
def grid(rows,wrap=False):
 start=len(verts)
 for j,row in enumerate(rows):
  n=len(row)
  for i,args in enumerate(row):
   a=start+j*n+i; h=start+j*n+(i+1)%n
   vertex(*args)
   if j and (i<n-1 or wrap):
    faces.extend([(a-n,h-n,a),(a,h-n,h)])
ink=(26,32,45);silver=(194,195,184);gold=(202,155,86);red=(128,32,35)
def bun(rings):
 rows=[]
 for z,r,c in rings:
  row=[]
  for i in range(32):
   u=tau*i/32
   row.append((-.103+r*cos(u),r*sin(u),z,[v*(.76+.24*(i%2)) for v in c],17))
  rows.append(row)
 grid(rows,True)
bun([(2.803,.045,ink),(2.87,.067,ink),(2.875,.069,gold),(2.885,.069,gold),(2.888,.068,red),(2.914,.072,red),(2.917,.073,gold),(2.927,.073,gold),(2.931,.079,ink),(2.968,.093,(38,43,57)),(3.009,.075,(47,54,64)),(3.031,.039,ink),(3.032,.001,ink)])
# Crossed robe panels and contrasting piping.
for sign in (1,-1):
 rows=[]
 for z,x,y,width in [(1.757,.174,-.137,.07),(1.88,.211,-.08,(.015 if sign==1 else .084)),(2.02,.237,-.004,(.04 if sign==1 else .09)),(2.16,.212,.075,.088),(2.30,.183,.144,.081),(2.418,.106,.15,.066),(2.461,.016,.117,.055),(2.452,-.128,.104,.052)]:
  if sign==1 and z<2.02:continue
  row=[]
  for f,c in [(-1,silver),(-.73,(233,226,205)),(-.71,ink),(-.61,ink),(-.58,gold),(-.53,gold),(-.48,(59,72,82)),(.57,(74,87,92)),(.94,(32,41,55)),(1,silver)]:
   row.append((x+.011*(1-f*f)+(.021 if sign<0 else -.013)-f*.021,sign*(y+width*f),z,c,13))
  rows.append(row[::sign])
 grid(rows)
# Woven silk cuffs.
for sign in (-1,1):
 def sleeve(t,u,r):
  return (-.061+.031*t+r*cos(u),sign*(.54+.084*t)+r*sin(u),1.854-.254*t+sign*r*.32*sin(u))
 rows=[]
 for t,c in [(1,ink),(.94,silver),(.9,ink),(.8,(50,61,72)),(.25,(63,73,82)),(.1,ink),(.065,silver),(0,ink)]:
  rows.append([(*sleeve(t,tau*i/32,.121-.028*t),c,4 if sign<0 else 9) for i in range(32)])
 grid(rows,True)
 for slope in (-1,1):
  for i in range(12):
   grid([[(*sleeve(t,tau*(i+slope*(t-.5)*1.52+q)/12,.1235-.028*t),silver,4 if sign<0 else 9) for q in [-.043,.043]] for t in [.84,.72,.6,.48,.36,.24,.14]])
mesh=b.data.meshes.new('Wuji')
mesh.from_pydata(verts,[],faces)
mesh.update()
def view(buf):
 blob.extend(bytes(-len(blob)%4))
 g['bufferViews'].append(dict(buffer=0,byteOffset=len(blob),byteLength=len(buf)))
 blob.extend(buf)
 return len(g['bufferViews'])-1
def acc(values,fmt,size,typ,box=False):
 buf=b''.join(struct.pack('<'+fmt,*row) for row in values)
 a=dict(bufferView=view(buf),componentType=typ,type=size,count=len(values))
 if box:a.update(min=list(map(min,zip(*values))),max=list(map(max,zip(*values))))
 g['accessors'].append(a)
 return len(g['accessors'])-1
def axis(v):return (v[0],v[2],-v[1])
from source import data
for k in [8]:
 p=ps[k];a=g['accessors'][p['indices']]
 fmt='H' if a['componentType']==5123 else 'I'
 idx=struct.unpack_from('<'+str(a['count'])+fmt,blob,g['bufferViews'][a['bufferView']]['byteOffset']+a.get('byteOffset',0))
 vs=data(k,'POSITION','fff');uv=data(k,'TEXCOORD_0','ff')
 keep={}
 for i in range(0,len(idx),3):
  tri=idx[i:i+3]
  if max(tri)>=575:continue
  tri=tri[::-1]
  if k==8 and all(uv[t][0]>.469 and uv[t][1]>.68 for t in tri):continue
  pos=tuple(sorted(vs[t] for t in tri))
  if len(set(pos))<3:continue
  keep.setdefault(pos,tri)
 p['indices']=acc([(i,) for f in keep.values() for i in f],'H','SCALAR',5123)
 print(k,len(idx)//3,len(keep))
a=g['accessors'][ps[8]['attributes']['NORMAL']]
offset=g['bufferViews'][a['bufferView']]['byteOffset']
for i,(x,y,z) in enumerate(data(8,'NORMAL','fff')):
 struct.pack_into('<fff',blob,offset+i*12,-x,-y,-z)
import copy
g['materials'].append(copy.deepcopy(g['materials'][1]))
g['materials'][-1].update(doubleSided=True,name='Face')
ps[8]['material']=len(g['materials'])-1

attrs=dict(POSITION=acc([axis(v.co) for v in mesh.vertices],'3f','VEC3',5126,True),NORMAL=acc([axis(v.normal) for v in mesh.vertices],'3f','VEC3',5126),COLOR_0=acc(colors,'4f','VEC4',5126),JOINTS_0=acc(joints,'4H','VEC4',5123),WEIGHTS_0=acc(weights,'4f','VEC4',5126))
g['materials'].append(dict(name='Silk',doubleSided=True,pbrMetallicRoughness=dict(metallicFactor=0,roughnessFactor=.75)))
ps[:]=ps[:12]+[dict(material=len(g['materials'])-1,attributes=attrs,indices=acc([(i,) for face in faces for i in face],'H','SCALAR',5123))]
g['images'][0].update(name='Wuji',mimeType='image/png',bufferView=view(open('ink.png','rb').read()))
blob.extend(bytes(-len(blob)%4));g['buffers'][0]['byteLength']=len(blob)
g['asset']['extras']={'source':'VLKT hero_minhgiaothanhchien2 / user reference. Blender adaptation for local review. Rights to source assets unverified.'}
js=json.dumps(g).encode();js+=b' '*(-len(js)%4)
name='truong-vo-ky'
with open(name+'.glb','wb') as out:
 out.write(struct.pack('<4s4I',b'glTF',2,28+len(js)+len(blob),len(js),0x4e4f534a)+js+struct.pack('<I4s',len(blob),b'BIN\0')+blob)
b.ops.import_scene.gltf(filepath=os.path.abspath(name+'.glb'))
s=b.context.scene
arm=next(o for o in s.objects if o.type=='ARMATURE')
arm.data.pose_position='REST'
b.ops.file.pack_all()

def preview(name,angle=0,z=1.42,scale=3.15):
 s.render.engine='CYCLES'
 s.cycles.samples=5
 s.cycles.use_denoising=True
 s.world=b.data.worlds.new('Soft')
 s.world.use_nodes=True
 s.world.node_tree.nodes['Background'].inputs[0].default_value=(.64,.68,.75,1)
 s.world.node_tree.nodes['Background'].inputs[1].default_value=1.35
 s.view_settings.view_transform='Standard'
 b.ops.object.camera_add()
 c=b.context.object;s.camera=c;c.data.type='ORTHO';c.data.ortho_scale=scale
 d=V((cos(angle),sin(angle),.04))
 c.location=V((0,0,z))+d*9;c.rotation_euler=(-d).to_track_quat('-Z','Y').to_euler()
 s.render.resolution_x=640;s.render.resolution_y=720
 s.render.filepath=os.path.abspath(name+'.png')
 b.ops.render.render(write_still=True)

for mat in b.data.materials:
 if mat.use_nodes:
  for node in mat.node_tree.nodes:
   if node.type=='BSDF_PRINCIPLED':node.inputs['Specular IOR Level'].default_value=.13
preview('full',.24,1.51,3.32)
arm.data.pose_position='POSE'
b.context.preferences.filepaths.save_version=0
b.ops.wm.save_as_mainfile(filepath=os.path.abspath(name+'.blend'))
arm.data.pose_position='REST'
preview('face',-.12,2.53,1.16)
