for file in ['core','shade','face','hair','robe','limbs','belt']:
 exec(compile(open(file+'.py').read(),file+'.py','exec'))
for ob in objects[:2]:
 for v in ob.data.vertices:
  v.co.x*=1.055;v.co.z-=.045
exec(open('rig.py').read())
exec(open('studio.py').read())
render('full',.915,4.12,.31,880,1364,.22)
b.context.preferences.filepaths.save_version=0
for screen in b.data.screens:
 for area in screen.areas:
  if area.type=='VIEW_3D':
   sp=area.spaces.active;sp.region_3d.view_location=(0,0,.95);sp.region_3d.view_distance=3.02
   sp.region_3d.view_rotation=cam.rotation_euler.to_quaternion()
   sp.shading.color_type='VERTEX';sp.overlay.show_overlays=False
sc.cycles.samples=36
b.ops.wm.save_as_mainfile(filepath=os.path.abspath(name+'.blend'))
sc.cycles.samples=12
render('back',.91,4.21,2.66,448,700,.22)
