import bpy, math
from mathutils import Vector
arm = bpy.data.objects['Genies']; P = arm.pose.bones; sc = bpy.context.scene; ob = bpy.data.objects['Lata']
arm.animation_data.action = bpy.data.actions['gesto_beber']
for o in bpy.context.selected_objects: o.select_set(False)
area = next(a for w in bpy.context.window_manager.windows for a in w.screen.areas if a.type == 'VIEW_3D'); reg = next(r for r in area.regions if r.type == 'WINDOW'); rv = area.spaces.active.region_3d
up = Vector((0, 0, 1))
for q, nome, dirv, dist in ((0, 'seg_frente', Vector((0, -1, 0.2)), 0.3), (0, 'seg_lado', Vector((-1, 0, 0.2)), 0.3), (0, 'seg_tras', Vector((1, 0.3, 0.2)), 0.3), (50, 'subindo', Vector((-1, -0.3, 0.1)), 0.4), (75, 'gole_lado', Vector((-1, 0, 0.1)), 0.45), (75, 'gole_frente', Vector((0.4, -1, 0.1)), 0.45), (100, 'gole2', Vector((-0.6, -1, 0.1)), 0.45), (125, 'descendo', Vector((-1, -0.5, 0.1)), 0.4)):
    sc.frame_set(q); bpy.context.view_layer.update()
    rv.view_location = ob.matrix_world.translation; rv.view_distance = dist
    rv.view_rotation = (-dirv.normalized()).to_track_quat('-Z', 'Y')
    with bpy.context.temp_override(window=bpy.context.window_manager.windows[0], area=area, region=reg):
        sc.render.filepath = r"D:/Pipa Verse/Pipa-Verse/tools/animacao/gestos/fotos/lata_" + nome + ".png"
        bpy.ops.render.opengl(write_still=True, view_context=True)
print("ok")
