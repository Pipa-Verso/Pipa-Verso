# Exporta o esqueleto Genies (+ malha Default) em pose de repouso para um FBX, para o Unity aplicar os clipes humanoides do Skater XL.
import bpy, json
G = bpy.data.objects['Genies']; C = bpy.data.objects['Default']
antes = G.animation_data.action if G.animation_data else None
if G.animation_data: G.animation_data.action = None
for pb in G.pose.bones: pb.location = (0,0,0); pb.rotation_quaternion = (1,0,0,0); pb.rotation_euler = (0,0,0); pb.scale = (1,1,1)
bpy.context.view_layer.update()
rest = {b.name: list(G.matrix_world @ b.head) for b in G.pose.bones}
json.dump(rest, open(r"C:\re_skate\genies_rest_blender.json", "w"))
for o in bpy.context.selected_objects: o.select_set(False)
G.select_set(True); C.select_set(True); bpy.context.view_layer.objects.active = G
bpy.ops.export_scene.fbx(filepath=r"C:\re_skate\proj_assets\Genies.fbx", use_selection=True, object_types={'ARMATURE','MESH'}, add_leaf_bones=False, bake_anim=False, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y')
if G.animation_data: G.animation_data.action = antes
print("exportado", len(rest), "ossos")
