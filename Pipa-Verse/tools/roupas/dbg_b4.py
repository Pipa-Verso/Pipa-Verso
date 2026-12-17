import bpy, sys, importlib, numpy as np; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
o = bpy.data.objects['Blusa_teste']; me = o.data
lay = me.attributes.get('peca')
# barra: vértices de borda abaixo de 0.80 fora da média
import bmesh
bm = bmesh.new(); bm.from_mesh(me)
b = [v for v in bm.verts if v.is_boundary and v.co.z < 0.80]
zs = np.array([v.co.z for v in b]); print('borda baixa', len(b), 'z min/max', zs.min().round(4), zs.max().round(4))
for v in b:
    if abs(v.co.z - np.median(zs)) > 0.004: print('fora', tuple(round(c, 4) for c in v.co))
# faces quase degeneradas / dobradas perto da barra
bm.normal_update()
for f in bm.faces:
    c = f.calc_center_median()
    if 0.74 < c.z < 0.79 and 0.04 < abs(c.x) < 0.10 and c.y < 0:
        if f.normal.y > 0.3: print('face virada', tuple(round(x, 4) for x in c), tuple(round(x, 2) for x in f.normal))
bm.free()
