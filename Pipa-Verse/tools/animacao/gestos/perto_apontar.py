import bpy
from mathutils import Vector
arm = bpy.data.objects['Genies']; P = arm.pose.bones; sc = bpy.context.scene
arm.animation_data.action = bpy.data.actions['gesto_apontar']
for o in bpy.context.selected_objects: o.select_set(False)
area = next(a for w in bpy.context.window_manager.windows for a in w.screen.areas if a.type == 'VIEW_3D'); reg = next(r for r in area.regions if r.type == 'WINDOW'); rv = area.spaces.active.region_3d
for q, nome, d, dist, alvo in ((45, 'a_mao_cima', Vector((0.2, 0.3, 1)), 0.22, 'RightHand'), (45, 'a_mao_lado', Vector((1, 0.3, 0.2)), 0.22, 'RightHand'),
                               (45, 'a_mao_tras', Vector((-0.4, 1, 0.3)), 0.22, 'RightHand'), (45, 'a_mao_baixo', Vector((0.3, -0.3, -1)), 0.22, 'RightHand'),
                               (45, 'a_corpo', Vector((0.3, -1, 0.15)), 2.0, 'Spine1'), (70, 'a_corpo2', Vector((-0.4, -1, 0.15)), 2.0, 'Spine1'), (25, 'a_subindo', Vector((0.6, -1, 0.1)), 1.8, 'Spine1'), (95, 'a_descendo', Vector((1, -0.3, 0.1)), 1.8, 'Spine1')):
    sc.frame_set(q); bpy.context.view_layer.update()
    rv.view_location = arm.matrix_world @ ((P[alvo].head + P['RightHandMiddle2'].head) / 2 if alvo == 'RightHand' else P[alvo].head); rv.view_distance = dist
    rv.view_rotation = (-d.normalized()).to_track_quat('-Z', 'Y')
    with bpy.context.temp_override(window=bpy.context.window_manager.windows[0], area=area, region=reg):
        sc.render.filepath = r"D:/Pipa Verse/Pipa-Verse/tools/animacao/gestos/fotos/" + nome + ".png"
        bpy.ops.render.opengl(write_still=True, view_context=True)
print("ok")
