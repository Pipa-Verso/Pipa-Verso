import bpy, math
from mathutils import Vector as V, Euler
col = bpy.data.collections["Onca"]
for c in bpy.data.collections: c.hide_viewport = (c.name != "Onca")
arm = bpy.data.objects["GLTF_created_0"]; g = bpy.data.objects["mesh_0"]; o43 = bpy.data.objects["Object_43"]; sc = bpy.context.scene
ac = arm.animation_data.action
from collections import Counter
print("canais:", Counter(fc.data_path.split(".")[-1] for fc in (ac.fcurves if hasattr(ac, "fcurves") else [])))
try:
    lay = ac.layers[0].strips[0].channelbags[0]; print("canais (camadas):", Counter(fc.data_path.split(".")[-1] for fc in lay.fcurves))
    locs = [fc for fc in lay.fcurves if fc.data_path.endswith("location")]
    for fc in locs[:6]:
        vs = [k.co[1] for k in fc.keyframe_points]; print("  ", fc.data_path, fc.array_index, "faixa", round(min(vs), 4), round(max(vs), 4))
except Exception as e: print("camadas:", e)
dg = bpy.context.evaluated_depsgraph_get(); m = o43.evaluated_get(dg).to_mesh(); ws = [o43.matrix_world @ v.co for v in m.vertices]
print("Object_43 caixa", [ (round(min(w[i] for w in ws),3), round(max(w[i] for w in ws),3)) for i in range(3)], "pai", o43.parent.name, "avô", o43.parent.parent.name if o43.parent.parent else None, "parent_bone", o43.parent.parent_bone if o43.parent else None)
o43.evaluated_get(dg).to_mesh_clear()
# distorção do parado original (todos os quadros, de 2 em 2)
E = [(e.vertices[0], e.vertices[1], (g.data.vertices[e.vertices[0]].co - g.data.vertices[e.vertices[1]].co).length) for e in g.data.edges]
pior = (0, 0, 0)
for f in range(0, 243, 3):
    sc.frame_set(f); bpy.context.view_layer.update(); me = g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
    rs = [(me.vertices[a].co - me.vertices[b].co).length / l0 for a, b, l0 in E if l0 > 1e-7]; n = sum(1 for r in rs if r > 1.5 or r < 0.6)
    if n > pior[0]: pior = (n, f, round(max(rs), 2))
    g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh_clear()
print("parado original: pior quadro", pior, "de", len(E), "arestas")
sc.frame_set(0)
win = bpy.context.window_manager.windows[0]; area = max((a for a in win.screen.areas if a.type == 'VIEW_3D'), key=lambda a: a.width * a.height); reg = [r for r in area.regions if r.type == 'WINDOW'][0]; sp = area.spaces[0]; r3 = sp.region_3d
sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False; sp.clip_start = 0.0005
for nome, rot, alvo, d in (("onc_lado", (90, 0, 90), (0, 0, 0.12), 0.75), ("onc_rosto", (85, 0, -25), (0, -0.2, 0.16), 0.25), ("onc_o43", (70, 0, 40), (0.035, -0.196, 0.072), 0.12)):
    r3.view_location = V(alvo); r3.view_distance = d; r3.view_rotation = Euler([math.radians(a) for a in rot]).to_quaternion()
    sc.render.resolution_x = 800; sc.render.resolution_y = 580; sc.render.filepath = rf"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\fotos\{nome}.png"
    with bpy.context.temp_override(window=win, area=area, region=reg): bpy.ops.render.opengl(write_still=True, view_context=True)
sp.overlay.show_overlays = True
