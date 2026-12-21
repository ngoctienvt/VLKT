b.ops.object.select_all(action='DESELECT')
sk=b.data.armatures.new('Wuji')
rig=b.data.objects.new('Wuji',sk);sc.collection.objects.link(rig)
b.context.view_layer.objects.active=rig;rig.select_set(True)
b.ops.object.mode_set(mode='EDIT')
def bone(k,a,d,parent=None):
 o=sk.edit_bones.new(k);o.head=V(a)*.01;o.tail=V(d)*.01
 if parent:o.parent=sk.edit_bones[parent]
bone('Root',(0,0,0),(0,0,12))
bone('Hips',(0,0,94),(0,0,106),'Root')
bone('Chest',(0,0,106),(0,0,144),'Hips')
bone('Neck',(0,0,144),(0,0,155),'Chest')
bone('Head',(0,0,155),(0,0,176),'Neck')
bone('Hem',(0,0,98),(0,0,34),'Hips')
for s,t in [(1,'.L'),(-1,'.R')]:
 bone('Arm'+t,(s*19,0,139),(s*28,-1,109),'Chest')
 bone('Forearm'+t,(s*28,-1,109),(s*34,-8,83),'Arm'+t)
 bone('Hand'+t,(s*34,-8,83),(s*35,-10,73),'Forearm'+t)
 bone('Thigh'+t,(s*8,0,95),(s*11,-2,52),'Hips')
 bone('Shin'+t,(s*11,-2,52),(s*12,0,9),'Thigh'+t)
 bone('Foot'+t,(s*12,0,9),(s*15,-16,5),'Shin'+t)
b.ops.object.mode_set(mode='OBJECT')
rig.show_in_front=False;sk.display_type='STICK'
rig['source']='Original geometry, hand-authored procedural Blender model. Facial palette derived from user-provided photo.'
for ob in objects:
 assert all(abs(sum(g.weight for g in v.groups)-1)<.0001 for v in ob.data.vertices)
 assert all(gr.name in sk.bones for gr in ob.vertex_groups)
 ob.parent=rig;ob.modifiers.new('Deform','ARMATURE').object=rig;ob.select_set(True)
exec(open('atlas.py').read())
b.ops.export_scene.gltf(filepath=os.path.abspath(name+'.glb'),use_selection=True,export_format='GLB',export_animations=False,export_yup=True,export_skins=True,export_vertex_color='NONE')
b.ops.object.select_all(action='DESELECT')
