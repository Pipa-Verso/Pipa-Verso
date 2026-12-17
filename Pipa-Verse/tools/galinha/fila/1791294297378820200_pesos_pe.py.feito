# Sola/dedos rígidos: vértices do pé abaixo da articulação da bola (z<0,016 no repouso, perto da perna) = 100% dedos.
# Transição suave 0,016–0,026 entre dedos e canela, para não dobrar a pele em quina.
import bpy
g = bpy.data.objects["Galinha"]
def ss(a, b, x): t = max(0, min(1, (x - a) / (b - a))); return t * t * (3 - 2 * t)
n = 0
for l, sx in (("E", 1), ("D", -1)):
    gd = g.vertex_groups[f"dedos.{l}"]; gc = g.vertex_groups[f"canela.{l}"]
    for v in g.data.vertices:
        if v.co.x * sx < 0.002 or v.co.z > 0.026: continue
        nomes = {g.vertex_groups[x.group].name: x.weight for x in v.groups}
        if not any(k in nomes for k in (f"dedos.{l}", f"canela.{l}", f"perna.{l}")): continue
        wd = 1 - ss(0.016, 0.026, v.co.z)
        for x in list(v.groups):
            g.vertex_groups[x.group].remove([v.index])
        gd.add([v.index], wd, 'REPLACE')
        if wd < 1: gc.add([v.index], 1 - wd, 'REPLACE')
        n += 1
print("vértices do pé ajustados", n)
bpy.ops.wm.save_mainfile()
