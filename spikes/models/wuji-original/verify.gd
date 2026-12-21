extends SceneTree
func _initialize():
 var doc = GLTFDocument.new()
 var state = GLTFState.new()
 assert(doc.append_from_file(ProjectSettings.globalize_path("res://truong-vo-ky.glb"),state)==OK)
 var model = doc.generate_scene(state)
 root.add_child(model)
 var sk = model.find_children("*","Skeleton3D",true,false)[0]
 var meshes = model.find_children("*","MeshInstance3D",true,false)
 var count = 0
 var bounds = AABB()
 for m in meshes:
  assert(m.skin != null)
  bounds = bounds.merge(m.mesh.get_aabb())
  for i in m.mesh.get_surface_count():
   var a = m.mesh.surface_get_arrays(i)
   assert(a[Mesh.ARRAY_TEX_UV] != null)
   assert(m.get_active_material(i).albedo_texture.get_width()==4096)
   count += a[Mesh.ARRAY_INDEX].size()/3
 for bone in ["Head","Arm.L","Arm.R","Hem"]:
  var i = sk.find_bone(bone)
  assert(i>=0)
  sk.set_bone_pose_rotation(i,Quaternion(Vector3.RIGHT,0.25))
  assert(sk.get_bone_global_pose(i).is_finite())
 print("PASS ",sk.get_bone_count()," bones / ",meshes.size()," meshes / ",count," triangles / ",bounds)
 model.free()
 quit()
