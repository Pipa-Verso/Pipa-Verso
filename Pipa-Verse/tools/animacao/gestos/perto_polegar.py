import bpy
from mathutils import Vector
arm = bpy.data.objects['Genies']; sc = bpy.context.scene; ob = bpy.data.objects['Lata']
arm.animation_data.action = bpy.data.actions['gesto_beber']
for o in bpy.context.selected_objects: o.select_set(False)
area = next(a for w in bpy.context.window_manager.windows for a in w.screen.areas if a.type == 'VIEW_3D'); reg = next(r for r in area.regions if r.type == 'WINDOW'); rv = area.spaces.active.region_3d
for q, nome, d in ((0, 'p_cima', Vector((0.3, 0.2, 1))), (0, 'p_tras', Vector((0.2, 1, 0.4))), (0, 'p_fora', Vector((-1, 0.2, 0.3))), (0, 'p_frente', Vector((0, -1, 0.3))), (75, 'p_gole', Vector((-0.5, -1, 0.2))), (100, 'p_gole2', Vector((-1, 0.4, 0.2)))):
    sc.frame_set(q); bpy.context.view_layer.update()
    rv.view_location = ob.matrix_world.translation; rv.view_distance = 0.2
    rv.view_rotation = (-d.normalized()).to_track_quat('-Z', 'Y')
    with bpy.context.temp_override(window=bpy.context.window_manager.windows[0], area=area, region=reg):
        sc.render.filepath = r"D:/Pipa Verse/Pipa-Verse/tools/animacao/gestos/fotos/" + nome + ".png"
        bpy.ops.render.opengl(write_still=True, view_context=True)
print("ok")
