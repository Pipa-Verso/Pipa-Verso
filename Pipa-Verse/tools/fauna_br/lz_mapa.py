import bpy, math
from mathutils import Vector as V, Euler
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\lzD.py", encoding="utf-8").read())
me = g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); pior = [0.0] * len(g.data.vertices)
for e in g.data.edges:
    a, b = e.vertices; l0 = (g.data.vertices[a].co - g.data.vertices[b].co).length
    if l0 < 1e-6: continue
    r = (me.vertices[a].co - me.vertices[b].co).length / l0; dv = max(0.0, (r - 1.0) / 0.5, (1.0 - r) / 0.4); pior[a] = max(pior[a], dv); pior[b] = max(pior[b], dv)
g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh_clear()
at = g.data.color_attributes.get("Distorcao") or g.data.color_attributes.new("Distorcao", 'FLOAT_COLOR', 'POINT')
for i, d in enumerate(pior): d = min(1.0, d); at.data[i].color = (1.0, 1.0 - d, 1.0 - d, 1.0)
g.data.color_attributes.active_color = at; arm.hide_set(True)
win = bpy.context.window_manager.windows[0]; area = max((a for a in win.screen.areas if a.type == 'VIEW_3D'), key=lambda a: a.width * a.height); reg = [r for r in area.regions if r.type == 'WINDOW'][0]; sp = area.spaces[0]; r3 = sp.region_3d
sp.overlay.show_overlays = False
for modo in ("mapa", "tex"):
    if modo == "mapa": sp.shading.type = 'SOLID'; sp.shading.color_type = 'VERTEX'
    else: sp.shading.type = 'MATERIAL'
    for nome, rot, alvo, d in (("cima", (25, 0, -90), (0, 0, 0.1), 2.3), ("costas", (70, 0, 90), (0.1, 0, 0.15), 2.0), ("barriga", (70, 0, -90), (-0.1, 0, 0.15), 2.0), ("cab", (70, 0, -30), (0, -0.6, 0.3), 1.0)):
        r3.view_location = V(alvo); r3.view_distance = d; r3.view_rotation = Euler([math.radians(a) for a in rot]).to_quaternion()
        sc.render.resolution_x = 700; sc.render.resolution_y = 450; sc.render.filepath = rf"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\fotos\lzm_{modo}_{nome}.png"
        with bpy.context.temp_override(window=win, area=area, region=reg): bpy.ops.render.opengl(write_still=True, view_context=True)
sp.shading.color_type = 'TEXTURE'; sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = True
