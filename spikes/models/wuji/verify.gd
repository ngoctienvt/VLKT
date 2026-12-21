extends SceneTree
func _initialize():
 var doc = GLTFDocument.new()
 var state = GLTFState.new()
 assert(doc.append_from_file(ProjectSettings.globalize_path("res://truong-vo-ky.glb"),state)==OK)
 var model = doc.generate_scene(state)
 root.add_child(model)
 var player = model.find_children("*","AnimationPlayer",true,false)[0]
 var sk = model.find_children("*","Skeleton3D",true,false)[0]
 print("Bones ",sk.get_bone_count()," Clips ", player.get_animation_list())
 for clip in player.get_animation_list():
  player.play(clip)
  player.advance(player.current_animation_length*0.5)
  for i in sk.get_bone_count():
   assert(sk.get_bone_global_pose(i).is_finite())
 print("PASS")
 model.free()
 quit()
