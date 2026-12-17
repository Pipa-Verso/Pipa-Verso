import bpy
from mathutils import Vector
arm = bpy.data.objects['Genies']; P = arm.pose.bones; sc = bpy.context.scene
arm.animation_data.action = bpy.data.actions['gesto_cruzar']; sc.frame_set(globals().get('Q', 0))
for o in bpy.context.selected_objects: o.select_set(False)
area = next(a for w in bpy.context.window_manager.windows for a in w.screen.areas if a.type == 'VIEW_3D'); reg = next(r for r in area.regions if r.type == 'WINDOW'); rv = area.spaces.active.region_3d
for nome, d, dist in (('c_frente', Vector((0, -1, 0.1)), 0.9), ('c_cima', Vector((0, -0.3, 1)), 0.9), ('c_lado', Vector((1, -0.2, 0.1)), 0.9), ('c_perto', Vector((0.4, -1, 0.5)), 0.45)):
    rv.view_location = arm.matrix_world @ P['Spine1'].head; rv.view_distance = dist
    rv.view_rotation = (-d.normalized()).to_track_quat('-Z', 'Y')
    with bpy.context.temp_override(window=bpy.context.window_manager.windows[0], area=area, region=reg):
        sc.render.filepath = r"D:/Pipa Verse/Pipa-Verse/tools/animacao/gestos/fotos/" + nome + ".png"
        bpy.ops.render.opengl(write_still=True, view_context=True)
print("ok")
