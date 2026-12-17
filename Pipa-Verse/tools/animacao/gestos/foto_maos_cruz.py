import bpy
from mathutils import Vector
arm = bpy.data.objects['Genies']; P = arm.pose.bones; sc = bpy.context.scene
arm.animation_data.action = bpy.data.actions['gesto_cruzar']; sc.frame_set(0); bpy.context.view_layer.update()
area = next(a for w in bpy.context.window_manager.windows for a in w.screen.areas if a.type == 'VIEW_3D'); reg = next(r for r in area.regions if r.type == 'WINDOW'); rv = area.spaces.active.region_3d
for osso, nome, d in (('RightHand', 'md_frente', Vector((-0.4, -1, 0.2))), ('RightHand', 'md_cima', Vector((-0.3, -0.4, 1))), ('RightHand', 'md_fora', Vector((-1, -0.2, 0.2))),
                      ('LeftHand', 'me_frente', Vector((0.4, -1, 0.1))), ('LeftHand', 'me_fora', Vector((1, -0.3, 0.1))), ('LeftHand', 'me_baixo', Vector((0.3, -0.5, -1)))):
    rv.view_location = arm.matrix_world @ ((P[osso].head + P[osso.replace('Hand', 'HandMiddle2')].head) / 2); rv.view_distance = 0.24
    rv.view_rotation = (-d.normalized()).to_track_quat('-Z', 'Y')
    with bpy.context.temp_override(window=bpy.context.window_manager.windows[0], area=area, region=reg):
        sc.render.filepath = r"D:/Pipa Verse/Pipa-Verse/tools/animacao/gestos/fotos/" + nome + ".png"
        bpy.ops.render.opengl(write_still=True, view_context=True)
print("ok")
