import bpy, sys, importlib
from mathutils import Vector
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import foto; importlib.reload(foto)
G = ['Digo_genies', 'Digo_cabeca', 'Digo_roupas']
foto.ver('w10_r', G, 'costas', perto=((0.25, 0.05, 1.02), 0.45))
sc = bpy.context.scene; cam = sc.camera; W, H = sc.render.resolution_x, sc.render.resolution_y
fr = cam.data.view_frame(scene=sc); mw = cam.matrix_world
tr, br, bl, tl = [mw @ v for v in fr]; o = mw.translation
dg = bpy.context.evaluated_depsgraph_get()
for px, py in ((1180, 280), (1185, 300), (1170, 250)):
    u, v = px / W, py / H
    p = tl + (tr - tl) * u + (bl - tl) * v
    hits = []; q = o.copy(); d = (p - o).normalized()
    for _ in range(4):
        ok, loc, nor, idx, ob, M = sc.ray_cast(dg, q, d)
        if not ok: break
        hits.append((ob.name, idx, [round(x, 3) for x in loc], round(nor.dot(-d), 2))); q = loc + d * 1e-4
    print((px, py), hits)
