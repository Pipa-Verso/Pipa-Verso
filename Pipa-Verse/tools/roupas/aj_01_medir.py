import bpy, sys, numpy as np; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
from mathutils import Vector
import camisa
from calca import PERNA
corpo = camisa.corpo_bvh()
for z in (0.80, 0.75, 0.70, 0.65, 0.60, 0.55, 0.50, 0.45, 0.40, 0.35, 0.30, 0.25, 0.20, 0.15, 0.10, 0.07, 0.05):
    rs = []
    for k in range(16):
        a = 2*np.pi*k/16; d = Vector((np.cos(a), np.sin(a), 0)); c = Vector((PERNA[1][0], PERNA[1][1], z))
        h = corpo.ray_cast(c + d*0.12, -d, 0.13)
        rs.append(round((h[0]-c).dot(d)*1000) if h[0] is not None else None)
    # largura total do corpo nessa altura
    xs = [v for v in [corpo.ray_cast(Vector((s*0.4, 0.03, z)), Vector((-s,0,0)), 0.5)[0] for s in (1,-1)]]
    print(z, 'raios perna(mm)', rs, 'larg', [round(p.x,3) if p else None for p in xs])
o = bpy.data.objects['Corpo_F_3_pele']; print('dims', o.dimensions[:])
