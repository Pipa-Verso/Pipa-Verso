# 28/10/2026: o grupo mao.E/mao.D (metacarpo, 1,6–4,5 cm do chão) tinha peso em vértices do peito e do antebraço (6–14 cm):
# a pele do peito virava "lasca" presa na pata. Acima do punho o peso da mão passa ao antebraço do mesmo lado (se o vértice
# está na perna) ou ao tórax (peito/barriga); peso da mão do lado oposto passa ao tórax. Transição de 6 a 7,5 cm.
import bpy
g = bpy.data.objects["Gato"]; VG = {v.name: v for v in g.vertex_groups}
XL = {"E": 0.032, "D": -0.032}
mudou = 0
for v in g.data.vertices:
    co = g.matrix_world @ v.co
    for l in "ED":
        gm = VG[f"mao.{l}"]
        try: w = gm.weight(v.index)
        except RuntimeError: continue
        if w <= 0: continue
        lado_certo = (co.x > 0) == (l == "E")
        na_perna = lado_certo and abs(co.x - XL[l]) < 0.028 and -0.19 < co.y < -0.08
        t = 1.0 if not lado_certo and co.z > 0.05 else max(0.0, min(1.0, (co.z - 0.06) / 0.015))
        if t <= 0: continue
        passa = w * t
        gm.add([v.index], w - passa, 'REPLACE')
        destino = VG[f"antebraco.{l}"] if na_perna else VG["torax"]
        try: wd = destino.weight(v.index)
        except RuntimeError: wd = 0.0
        destino.add([v.index], wd + passa, 'REPLACE'); mudou += 1
print("vértices corrigidos:", mudou)
bpy.ops.object.mode_set(mode='OBJECT')
