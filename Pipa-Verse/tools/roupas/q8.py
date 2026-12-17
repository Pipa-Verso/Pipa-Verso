# refaz só a Q4 (logo menor) e a Q5 (vivo do ombro traçado por raio em cima do tecido)
import bpy, sys, importlib, time; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import texturas as tx, foto, numpy as np; importlib.reload(tx); importlib.reload(foto)
from mathutils import Vector
from mathutils.bvhtree import BVHTree
col = bpy.data.collections['QS']; base = bpy.data.objects['Camiseta_basica_base']
me = base.data; bvh = BVHTree.FromPolygons([v.co.copy() for v in me.vertices], [tuple(p.vertices) for p in me.polygons])
def linha(y, x0=0.062, x1=0.215, n=10, sobe=0.0006):
    pts = []
    for x in np.linspace(x0, x1, n):
        h = bvh.ray_cast(Vector((x, y, 1.40)), Vector((0, 0, -1)), 1.0)
        if h[0] is not None: pts.append(tuple(h[0] + h[1] * sobe))
    return pts
P1, P2 = linha(0.030), linha(0.043)
print('VIVO', len(P1), P1[0], P1[-1])
tx.QS[5]['vivos'] = [(P1, 0.0028, tx.lin('#B4232C')), (P2, 0.0019, tx.lin('#E5E6E6'))]
for n in (4, 5):
    nome = f'Camiseta_Q{n}'; old = bpy.data.objects.get(nome)
    if old: bpy.data.objects.remove(old)
    o = base.copy(); o.data = base.data.copy(); o.name = nome; col.objects.link(o)
    t0 = time.time(); tx.fazer(nome, tx.QS[n]); print('QSX', nome, round(time.time() - t0, 1))
foto.hdri()
for n in (4, 5):
    for o in col.objects: o.hide_viewport = o.hide_render = (o.name != f'Camiseta_Q{n}')
    foto.ver(f'q7_Q{n}_frente', ['Corpo_F', 'QS'], 'frente', perto=((0, 0, 0.90), 1.45))
    foto.ver(f'q7_Q{n}_perto', ['Corpo_F', 'QS'], 'frente', perto=((0, -0.03, 1.02), 0.55))
foto.ver('q8_Q5_ombro', ['Corpo_F', 'QS'], '34', perto=((0.12, 0.0, 1.14), 0.30))
for o in col.objects: o.hide_viewport = o.hide_render = o.name.endswith('_base')
bpy.ops.wm.save_mainfile()
