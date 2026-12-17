# 17/10/2026 — Lei do Eduardo: pé que está no shape ENCOSTA no shape (contato na malha ≤ 8 mm; meta ≤ 2 mm). Mede, por quadro,
# a folga entre a sola (vértices do pé) e o topo do shape, para cada pé que está sobre o shape.
import bpy
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/skate_base.py", encoding="utf-8").read())
exec(open('D:/Pipa Verse/Pipa-Verse/tools/animacao/colisao.py', encoding='utf-8').read())
G = bpy.data.objects['Genies']; SK = bpy.data.objects['Skate']; DECK = bpy.data.objects['Skating_Board']; M0 = Matrix(SK['SK_M0'])


def folga_pe():
    """{'Left'/'Right': folga (m) ou None se o pé não está sobre o shape}. Raio do vértice do pé para baixo na normal do shape."""
    nrm = ((SK.matrix_world @ M0.inverted()).to_3x3() @ Vector((0, 0, 1))).normalized()
    vs = _malha(); arv = _bvh_obj(DECK); out = {}
    for l, idx in _PE.items():
        menor = None; sobre = 0
        for i in idx:
            v = vs[i]; h = arv.ray_cast(v + nrm * 0.002, -nrm, 0.25)
            if h[0] is None: continue
            sobre += 1; d = (v - h[0]).dot(nrm)
            if menor is None or d < menor: menor = d
        out[l] = menor if sobre >= 10 else None
    return out


if __name__ == "__fila__" and globals().get("ACOES_MEDIR"):
    for nome in ACOES_MEDIR:
        a = bpy.data.actions.get(nome); b = bpy.data.actions.get(nome + "_skate")
        if not a or not b: print(nome, "não existe"); continue
        G.animation_data.action = a; SK.animation_data.action = b; n = int(a.frame_range[1]) + 1
        ruins = []; pior = 0.0
        for f in range(n):
            sc.frame_set(f); upd()
            for l, g in folga_pe().items():
                if g is not None and g > 0.003: ruins.append((f, l[0], round(g * 1000))); pior = max(pior, g)
        print(f"{nome}: {n} q | pé SOLTO do shape (>3 mm) em {len(ruins)} (q,pé,mm): {ruins[:12]} | pior {round(pior * 1000)} mm")
