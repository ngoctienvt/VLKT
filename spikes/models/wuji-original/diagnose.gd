extends SceneTree
func _initialize():
 var doc = GLTFDocument.new()
 var state = GLTFState.new()
 assert(doc.append_from_file(ProjectSettings.globalize_path("res://truong-vo-ky.glb"),state)==OK)
 var model = doc.generate_scene(state)
 root.add_child(model)
 var sk = model.find_children("*","Skeleton3D",true,false)[0]
 var meshes = model.find_children("*","MeshInstance3D",true,false)
 print(sk.get_concatenated_bone_names())
 var count = 0
 var bounds = AABB()
 for m in meshes:
  assert(m.skin != null)
  bounds = bounds.merge(m.mesh.get_aabb())
  for i in m.mesh.get_surface_count():
   var a = m.mesh.surface_get_arrays(i)
   assert(a[Mesh.ARRAY_COLOR] != null)
   print(m.name, " ", m.mesh.surface_get_material(i).resource_name, " ", m.mesh.surface_get_material(i).vertex_color_use_as_albedo, " ", a[Mesh.ARRAY_COLOR][0])
   count += a[Mesh.ARRAY_INDEX].size()/3
 for bone in ["Head","Arm.L","Arm.R","Hem"]:
  var i = sk.find_bone(bone)
  assert(i>=0)
  sk.set_bone_pose_rotation(i,Quaternion(Vector3.RIGHT,0.25))
  assert(sk.get_bone_global_pose(i).is_finite())
 print("PASS ",sk.get_bone_count()," bones / ",meshes.size()," meshes / ",count," triangles / ",bounds)
 model.free()
 quit()
