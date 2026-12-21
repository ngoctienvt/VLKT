import bpy as b,mathutils as m, os
from math import *
V=m.Vector
s=b.context.scene
b.ops.wm.read_factory_settings(use_empty=True)
s=b.context.scene
b.ops.import_scene.gltf(filepath=os.path.abspath('../../../data/raw/models/war3mapImported/hero_minhgiaothanhchien2.glb'))
obj=next(o for o in s.objects if o.type=='MESH')
arm=next(o for o in s.objects if o.type=='ARMATURE')
arm.data.pose_position='REST'
print('INFO',obj.matrix_world,arm.matrix_world,[x.name for x in obj.data.materials])
import collections
for i in range(0,len(obj.data.vertices),1):
 if i not in [0,576,2291,2377,2593,2814,2931,3941,4069,5194,5290,5661,6997,7777,8711,8827]:continue
 vs=list(obj.data.vertices)[i:([576,2291,2377,2593,2814,2931,3941,4069,5194,5290,5661,6997,7777,8711,8827,9952][[0,576,2291,2377,2593,2814,2931,3941,4069,5194,5290,5661,6997,7777,8711,8827].index(i)])]
 print('INFO',i,[tuple(round(f(v.co[j] for v in vs),3) for j in range(3)) for f in (min,max)],collections.Counter(obj.vertex_groups[max(v.groups,key=lambda g:g.weight).group].name for v in vs if v.groups).most_common(2))
def preview(name,angle=0,z=1.42,scale=3.15):
 s.render.engine='CYCLES'
 s.cycles.samples=2
 s.cycles.use_denoising=False
 s.world=b.data.worlds.new('Soft')
 s.world.use_nodes=True
 s.world.node_tree.nodes['Background'].inputs[0].default_value=(.64,.7,.79,1)
 s.world.node_tree.nodes['Background'].inputs[1].default_value=1.35
 s.view_settings.view_transform='Standard'
 b.ops.object.camera_add()
 c=b.context.object;s.camera=c;c.data.type='ORTHO';c.data.ortho_scale=scale
 d=V((cos(angle),sin(angle),.04))
 c.location=V((0,0,z))+d*9;c.rotation_euler=(-d).to_track_quat('-Z','Y').to_euler()
 s.render.resolution_x=640;s.render.resolution_y=720
 s.render.filepath=os.path.abspath(name+'.png')
 b.ops.render.render(write_still=True)
preview('front')
preview('side',1.57)
