sc.render.engine='CYCLES';sc.cycles.samples=24;sc.cycles.use_denoising=True
sc.world=b.data.worlds.new('Mist');sc.world.use_nodes=True
bg=sc.world.node_tree.nodes['Background'];bg.inputs[0].default_value=(.105,.135,.18,1);bg.inputs[1].default_value=.48
sc.view_settings.view_transform='AgX'
sc.view_settings.look='AgX - Medium High Contrast'
def aim(o,p):o.rotation_euler=(V(p)-o.location).to_track_quat('-Z','Y').to_euler()
for p,power,size,color in [((-1.6,-2.3,3.21),128,1.22,(1,.86,.74)),((2,-1.45,1.94),31,1.73,(.7,.82,1)),((.4,1.4,2.66),130,1.96,(.85,.94,1))]:
 b.ops.object.light_add(type='AREA',location=p);o=b.context.object;o.data.energy=power;o.data.shape='DISK';o.data.size=size;o.data.color=color;aim(o,(0,0,1.27))
b.ops.object.camera_add()
cam=b.context.object;sc.camera=cam
def render(file,z,dist,angle,w,h,pitch=0,lens=72):
 cam.data.lens=lens;cam.location=(dist*sin(angle),-dist*cos(angle),z+pitch);aim(cam,(0,0,z))
 sc.render.resolution_x=w;sc.render.resolution_y=h
 sc.render.filepath=os.path.abspath(file+'.png')
 b.ops.render.render(write_still=True)
render('portrait',1.559,1.24,.32,720,840,.026)
