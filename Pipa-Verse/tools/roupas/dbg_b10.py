import bpy, sys, importlib, numpy as np; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, blusa; from camisa import C_PESCOCO
from mathutils import Vector
o = bpy.data.objects['Blusa_teste']; me = o.data
tag = np.zeros(len(me.polygons), int); me.attributes['peca'].data.foreach_get('value', tag)
vt = set(i for p, t in zip(me.polygons, tag) if t == 0 for i in p.vertices)
vb = set(i for p, t in zip(me.polygons, tag) if t == 9 for i in p.vertices)
P = blusa.BABY
for adeg in (0, 20, 40, 60, 80, 90, 100, 120, 140, 160, 180):
    a = np.radians(adeg); d = np.array([np.cos(a), np.sin(a)])
    def setor(ids):
        out = []
        for i in ids:
            c = me.vertices[i].co; r = np.array([c.x, c.y - C_PESCOCO.y])
            if np.linalg.norm(r) < 1e-6: continue
            if np.dot(r / np.linalg.norm(r), d) > 0.995 and c.z > 1.1: out.append((c.z, np.linalg.norm(r)))
        return out
    t = setor(vt); b = setor(vb)
    print(adeg, 'z_base', round(camisa.z_base(P, a), 4), 'tecido zmax', round(max(z for z, r in t), 4) if t else '-', 'r', round(min(r for z, r in t), 4) if t else '-',
          '| tira z', (round(min(z for z, r in b), 4), round(max(z for z, r in b), 4)) if b else '-')
