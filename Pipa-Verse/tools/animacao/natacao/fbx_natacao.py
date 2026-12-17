import bpy
sc = bpy.context.scene; arm = bpy.data.objects["Genies"]
D = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Animacoes\Genies\genies_%s.fbx"
mw = arm.matrix_world.copy(); arm.matrix_world.identity()
sel = [o for o in sc.objects if o.select_get()]; ativo = bpy.context.view_layer.objects.active; ac0 = arm.animation_data.action
fs0 = (sc.frame_start, sc.frame_end)
for o in sc.objects: o.select_set(False)
arm.select_set(True); bpy.context.view_layer.objects.active = arm
for nome in ("boiar", "nadar"):
    a = bpy.data.actions[nome + "_APROVADA"]
    arm.animation_data.action = a; f0, f1 = map(int, a.frame_range); sc.frame_start = f0; sc.frame_end = f1
    bpy.ops.export_scene.fbx(filepath=D % nome, use_selection=True, object_types={'ARMATURE'}, add_leaf_bones=False,
        bake_anim=True, bake_anim_use_all_actions=False, bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True,
        bake_anim_simplify_factor=0.0, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', primary_bone_axis='Y', secondary_bone_axis='X')
    print("FBX", nome, f0, f1)
arm.matrix_world = mw; arm.animation_data.action = ac0; sc.frame_start, sc.frame_end = fs0
