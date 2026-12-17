# Pesos dos DEDOS do Digo: a malha veio com a mão inteira no osso da mão (digo2 não tem dedos no esqueleto).
# Cada vértice da mão vai para o osso de dedo do Genies mais perto (falange 3 prolongada até a ponta da malha),
# com transição suave na junta da palma e entre falanges. Só mexe nos grupos da mão e dos dedos.
import bpy
from mathutils import Vector
from mathutils.geometry import intersect_point_line

N = bpy.data.objects["Digo_genies"]; C = bpy.data.objects["Digo_corpo"]
N.data.pose_position = 'REST'; bpy.context.view_layer.update()
DEDOS = ("Thumb", "Index", "Middle", "Ring", "Pinky")
TRANS = 0.008        # largura da transição palma→dedo (m)

def seg_dist(p, a, b):
    t = max(0.0, min(1.0, intersect_point_line(p, a, b)[1])); return (p - (a + (b - a) * t)).length

mw = C.matrix_world; inv = N.matrix_world
resumo = {}
for L in ("Left", "Right"):
    bones = N.data.bones
    def hd(n): return inv @ bones[n].head_local
    def tl(n): return inv @ bones[n].tail_local
    mao = C.vertex_groups[f"{L}Hand"]
    # falanges (a 3ª prolongada 3x para cobrir a ponta do dedo da malha)
    SEGS = {}
    for d in DEDOS:
        for i in (1, 2, 3):
            n = f"{L}Hand{d}{i}"; a, b = hd(n), tl(n)
            if i == 3: b = a + (b - a) * 3.0
            SEGS[n] = (a, b)
    palma = [(hd(f"{L}Hand"), hd(f"{L}Hand{d}1")) for d in ("Index", "Middle", "Ring", "Pinky")]
    grupos = {n: (C.vertex_groups.get(n) or C.vertex_groups.new(name=n)) for n in SEGS}
    cont = 0
    for v in C.data.vertices:
        wh = next((g.weight for g in v.groups if g.group == mao.index), 0.0)
        if wh <= 0.0: continue
        p = mw @ v.co
        dp = min(seg_dist(p, a, b) for a, b in palma)
        ds = sorted((seg_dist(p, a, b), n) for n, (a, b) in SEGS.items())
        d1, n1 = ds[0]
        f = max(0.0, min(1.0, (dp - d1) / TRANS + 0.5))   # quanto é dedo (0 = palma)
        if f <= 0.0: continue
        # entre falanges do mesmo dedo: divide pela distância
        d2, n2 = next(((d, n) for d, n in ds[1:] if n[:-1] == n1[:-1]), (None, None))
        if d2 is not None and d2 < d1 + 0.006:
            k = (d2 - d1) / 0.012 + 0.5; k = max(0.5, min(1.0, k))
            pesos = {n1: f * k, n2: f * (1 - k)}
        else:
            pesos = {n1: f}
        for n, w in pesos.items():
            for gg in grupos.values(): pass
            grupos[n].add([v.index], wh * w, 'REPLACE')
        mao.add([v.index], wh * (1.0 - f), 'REPLACE')
        cont += 1
    resumo[L] = cont
N.data.pose_position = 'POSE'; bpy.context.view_layer.update()
print("vértices de dedo reatribuídos:", resumo)
