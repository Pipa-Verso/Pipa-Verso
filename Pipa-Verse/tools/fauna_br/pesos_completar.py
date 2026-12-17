# Depois dos pesos de calor: ponto com soma de pesos < 1 recebe o que falta no osso de TRONCO mais próximo
# (senão a normalização transforma 0,06 de coxa em 100% coxa e o ponto salta com a perna).
import bpy
OBJ = globals().get("OBJ", "Gamba"); g = bpy.data.objects[OBJ]; arm = bpy.data.objects[OBJ + "_rig"]; B = arm.data.bones
TRONCO = [n for n in ("pelve", "lombar", "torax", "pescoco", "cabeca") if n in B]
def dseg(p, a, b): ab = b - a; t = max(0, min(1, (p - a).dot(ab) / ab.length_squared)); return (a + ab * t - p).length
vg = {x.name: x for x in g.vertex_groups}; n = 0; hist = [0] * 5
for v in g.data.vertices:
    s = sum(x.weight for x in v.groups)
    if s >= 0.98: continue
    hist[min(4, int(s * 5))] += 1
    alvo = min(TRONCO, key=lambda b: dseg(v.co, B[b].head_local, B[b].tail_local))
    ZP = globals().get("Z_PERNA", None)
    if ZP is not None and v.co.z < ZP and v.groups:   # parte baixa da perna: completa no próprio osso dominante
        alvo = g.vertex_groups[max(v.groups, key=lambda x: x.weight).group].name
    atual = next((x.weight for x in v.groups if g.vertex_groups[x.group].name == alvo), 0.0)
    vg[alvo].add([v.index], atual + (1.0 - s), 'REPLACE'); n += 1
print("pontos completados:", n, "| soma original em faixas 0–0,2/0,2–0,4/…:", hist); bpy.ops.wm.save_mainfile()
