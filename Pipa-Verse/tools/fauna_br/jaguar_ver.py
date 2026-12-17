import bpy, math
from mathutils import Vector as V, Euler
col = bpy.data.collections["Jaguar"]; sc = bpy.context.scene
arm = [o for o in col.all_objects if o.type == 'ARMATURE'][0]; ms = [o for o in col.all_objects if o.type == 'MESH' and o.data.vertices and len(o.data.vertices) > 100]
print("malhas", [(o.name, len(o.data.vertices), o.hide_get()) for o in col.all_objects if o.type == 'MESH'])
for o in col.all_objects:
    if o.type == 'MESH' and len(o.data.vertices) < 100: o.hide_set(True)
def caixa():
    dg = bpy.context.evaluated_depsgraph_get(); ws = []
    for o in ms:
        me = o.evaluated_get(dg).to_mesh(); ws += [o.matrix_world @ v.co for v in me.vertices]; o.evaluated_get(dg).to_mesh_clear()
    return [min(w[i] for w in ws) for i in range(3)], [max(w[i] for w in ws) for i in range(3)]
win = bpy.context.window_manager.windows[0]; area = max((a for a in win.screen.areas if a.type == 'VIEW_3D'), key=lambda a: a.width * a.height); reg = [r for r in area.regions if r.type == 'WINDOW'][0]; sp = area.spaces[0]; r3 = sp.region_3d
sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = True; arm.hide_set(True)
sc.frame_set(0); bpy.context.view_layer.update(); mn, mx = caixa(); print("q0 caixa", [round(x, 3) for x in mn], [round(x, 3) for x in mx])
c = V([(a + b) / 2 for a, b in zip(mn, mx)]); L = max(b - a for a, b in zip(mn, mx))
for q in range(0, 353, 16):
    sc.frame_set(q); bpy.context.view_layer.update(); mn, mx = caixa()
    print(f"q{q:3d} centro", tuple(round((a + b) / 2, 3) for a, b in zip(mn, mx)), "alt", round(mx[2] - mn[2], 3))
    r3.view_perspective = 'PERSP'; r3.view_location = c; r3.view_distance = L * 2.2; r3.view_rotation = Euler((math.radians(85), 0, math.radians(-90))).to_quaternion()
    sc.render.resolution_x = 480; sc.render.resolution_y = 320; sc.render.filepath = rf"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\fotos\jg_{q:03d}.png"
    with bpy.context.temp_override(window=win, area=area, region=reg): bpy.ops.render.opengl(write_still=True, view_context=True)
