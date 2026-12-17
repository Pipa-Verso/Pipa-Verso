# 18/10/2026 — Casper: o pé da frente segura o nose por baixo e encosta primeiro na QUINA da borda do côncavo (de lado). Contato =
# ponto mais próximo entre a malha do pé e a do shape (qualquer direção). Em cada quadro o pé anda na normal do shape, em passos de
# 0,25 mm, até ficar no limite exato: encostado (≤ 1 mm) e sem nenhum triângulo cruzando. O pé não gira. Grava UpLeg/Leg/Foot.
import bpy
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/colar_pes.py", encoding="utf-8").read().split("\nfor nome in ACOES_PES:")[0])
from mathutils.bvhtree import BVHTree as _B
a = bpy.data.actions['mn_casper']; G.animation_data.action = a; SK.animation_data.action = bpy.data.actions['mn_casper_skate']
FR = 'Left' if 'L' in a.get('pe_por_baixo', ['L']) else 'Right'; N = int(a.frame_range[1]) + 1


def cruza_pe():
    vs_ = _malha(); return sum(1 for ia, ib in _B.FromPolygons(vs_, _POLYS).overlap(_bvh_obj(DECK)) if _DONO[_POLYS[ia][0]].startswith(FR))


def perto():
    vs = _malha(); arv = _bvh_obj(DECK); return min(arv.find_nearest(vs[i])[3] for i in _PE[FR])


res = []
for f in range(N):
    sc.frame_set(f); upd(); n_ = normal_shape(); n_ = n_ if n_.z > 0 else -n_
    r0 = (W @ P[FR + 'Foot'].matrix).to_3x3().normalized(); passos = 0
    if cruza_pe():
        while cruza_pe() and passos < 60: pe_ao_alvo(FR, PH(FR + 'Foot') - n_ * 0.00025); manter_pe(FR, r0); passos += 1
    else:
        while passos < 60:
            p_ = PH(FR + 'Foot'); pe_ao_alvo(FR, p_ + n_ * 0.00025); manter_pe(FR, r0); passos += 1
            if cruza_pe(): pe_ao_alvo(FR, p_); manter_pe(FR, r0); break
    res.append(round(perto() * 1000, 2))
    for o in (FR + 'UpLeg', FR + 'Leg', FR + 'Foot'):
        P[o].keyframe_insert('location', frame=f); P[o].keyframe_insert('rotation_quaternion', frame=f)
print("CASPER_PE", FR, "contato (mm, ponto mais próximo) min/max", min(res), max(res), "| quadros > 1 mm", [(f, x) for f, x in enumerate(res) if x > 1.0][:8])
bpy.ops.wm.save_mainfile(filepath=bpy.data.filepath)
