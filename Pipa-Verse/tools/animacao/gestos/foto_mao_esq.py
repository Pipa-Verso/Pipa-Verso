import bpy
from mathutils import Vector
arm = bpy.data.objects['Genies']; P = arm.pose.bones; sc = bpy.context.scene
arm.animation_data.action = bpy.data.actions['gesto_cruzar']
area = next(a for w in bpy.context.window_manager.windows for a in w.screen.areas if a.type == 'VIEW_3D'); reg = next(r for r in area.regions if r.type == 'WINDOW'); rv = area.spaces.active.region_3d
for q, nome, d in ((74, 'e74_frente', Vector((0.3, -1, 0.1))), (74, 'e74_lado', Vector((1, -0.3, 0.1))), (74, 'e74_baixo', Vector((0.5, -0.6, -0.8))), (0, 'e0_lado', Vector((1, -0.3, 0.1)))):
    sc.frame_set(q); bpy.context.view_layer.update()
    rv.view_location = arm.matrix_world @ P['LeftHand'].head; rv.view_distance = 0.3
    rv.view_rotation = (-d.normalized()).to_track_quat('-Z', 'Y')
    with bpy.context.temp_override(window=bpy.context.window_manager.windows[0], area=area, region=reg):
        sc.render.filepath = r"D:/Pipa Verse/Pipa-Verse/tools/animacao/gestos/fotos/" + nome + ".png"
        bpy.ops.render.opengl(write_still=True, view_context=True)
print("ok")
