import bpy, sys, importlib
from mathutils import Vector
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import foto, conjuntos as CJ; importlib.reload(foto); importlib.reload(CJ)
CJ.mostrar(3); G = ['Digo_genies', 'Digo_cabeca', 'Digo_roupas', 'Digo_conj3']
foto.ver('dbg_bone', G, '34', perto=((0.0, 0.0, 1.40), 0.5))
sc = bpy.context.scene; cam = sc.camera; W, H = sc.render.resolution_x, sc.render.resolution_y
fr = cam.data.view_frame(scene=sc); mw = cam.matrix_world
tr, br, bl, tl = [mw @ v for v in fr]; o = mw.translation
dg = bpy.context.evaluated_depsgraph_get()
for px, py in ((515, 300), (845, 325), (512, 296)):
    p = tl + (tr - tl) * (px / W) + (bl - tl) * (py / H); d = (p - o).normalized(); q = o.copy(); hits = []
    for _ in range(4):
        ok, loc, nor, idx, ob, M = sc.ray_cast(dg, q, d)
        if not ok: break
        hits.append((ob.name, idx, [round(x, 3) for x in loc])); q = loc + d * 1e-4
    print((px, py), hits)
CJ.mostrar(0)
