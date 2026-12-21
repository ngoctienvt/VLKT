# Build the playable variant with the same geometry and bind pose as the portrait.
from mathutils import Quaternion
exec(open('create.py').read().split("exec(open('rig.py')")[0])
start('10 Crescent dao','Hand.R','Metal')
def grip(t):
 return (-33.5,-10.8-t,73.5+.14*t)
line([grip(-14),grip(13)],1.26,char,'Leather')
for i in range(10):
 line([grip(i*2.4-12),grip(i*2.4-11.45)],1.34,silver)
oval(*grip(-14),2,2,2,gold)
oval(*grip(12),3,1.4,7,gold)
oval(*grip(12),3.2,1.6,3,steel)
def blade(u,t):
 a=tau*u
 x,y,z=grip(13+76*t)
 w=(2.65+.94*t)*sqrt(1-t**14)
 return (x+.56*sin(a),y,z+cos(a)*w+6*t**5),mix(rgb('55606a'),rgb('e7e4dc'),abs(cos(a))**5)
grid(12,32,blade)
finish()
exec(open('rig.py').read().split('b.ops.export_scene')[0])
sc.render.fps=30
rig.animation_data_create()
for clip,length in [('Stand',90),('Walk',22),('Attack',19),('Spell',24),('Death',36)]:
 action=b.data.actions.new(clip)
 rig.animation_data.action=action
 for frame in range(length+1):
  t=frame/length
  wave=sin(t*tau)
  stride=wave if clip=='Walk' else 0
  swing=sin(pi*t)**2 if clip in ('Attack','Spell') else 0
  fall=smooth((t-.1)/.82) if clip=='Death' else 0
  twist=swing*cos(pi*t)*2
  for bone in rig.pose.bones:
   key=bone.name.split('.')[0]
   side=1 if bone.name.endswith('.L') else -1
   x=y=z=0
   if key=='Root':
    bone.location=(0,-.041*stride**2-.011*swing,0)
    bone.keyframe_insert('location',frame=frame)
   elif key=='Hips':
    x=-1.52*fall
    bone.location=(0,-.81*fall,-.24*fall)
    bone.keyframe_insert('location',frame=frame)
   elif key=='Chest':
    x=.026*wave if clip=='Stand' else .15*abs(stride)**2+.19*swing
    z=.15*stride+1.23*twist
   elif key=='Head':z=-.12*stride-.58*twist
   elif key=='Arm':
    x=side*.45*stride-.13+(.025*wave if clip=='Stand' else 0)
    y=-side*(.09+.42*fall)
    if side<0:
     x-=swing*(1.46 if clip=='Spell' else .81)+.65*twist
     y+=.82*swing
    else:x-=.87*swing
   elif key=='Forearm':x=-.18-.28*stride**2-.37*swing
   elif key=='Thigh':x=-side*.6*stride
   elif key=='Shin':x=.69*max(0,-side*cos(t*tau)) if clip=='Walk' else 0
   elif key=='Hem':x=.32*stride**2+.13*swing
   basis=bone.bone.matrix_local.to_quaternion()
   bone.rotation_quaternion=basis.inverted() @ Quaternion((0,0,1),z) @ Quaternion((0,1,0),y) @ Quaternion((1,0,0),x) @ basis
   bone.keyframe_insert('rotation_quaternion',frame=frame)
 action.use_fake_user=True
rig.animation_data.action=None
sc.frame_set(0)
dest=os.path.abspath('../../../data/raw/models/truong-vo-ky.glb')
b.ops.export_scene.gltf(filepath=dest,use_selection=True,export_format='GLB',export_animations=True,export_animation_mode='ACTIONS',export_yup=True,export_skins=True,export_vertex_color='NONE')
print('Playable:',dest)
