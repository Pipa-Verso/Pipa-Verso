# 18/10/2026 — depuração do casper (só lê): quadro 0, shape de ponta-cabeça a 25° com o tail no chão atrás do pé de trás; pé da
# frente com o tornozelo ao lado do nose (lado do calcanhar) e os dedos por baixo. Mostra onde a malha cruza o shape.
import bpy, math
from mathutils import Matrix, Vector, Quaternion
from mathutils.bvhtree import BVHTree
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/colar_pes.py", encoding="utf-8").read().split("\nfor nome in ACOES_PES:")[0])
G.location = Vector((4.0, 48.09960174560547, 0.0))
base = bpy.data.actions['mn_manual']; G.animation_data.action = base; SK.animation_data.action = bpy.data.actions['mn_manual_skate']; sc.frame_set(0); upd()
Rm = (SK.matrix_world @ M0.inverted()).to_3x3().normalized()
TR, FR = 'Right', 'Left'
tras, frente = PH(TR + 'Foot'), PH(FR + 'Foot'); F = frente - tras; F.z = 0; F.normalize(); L = F.cross(UP).normalized()
TH = rad(25); ponta = Vector((tras.x, tras.y, CHAO)) - F * 0.075
Fp = (F * math.cos(TH) + UP * math.sin(TH)).normalized(); N_ = L.cross(Fp).normalized()
if N_.z < 0: N_ = -N_
Rclipe = Matrix((Rm @ Vector((0, -1, 0)), Rm @ Vector((1, 0, 0)), Rm @ Vector((0, 0, 1)))).transposed()
Rn = Matrix((Fp, (-N_).cross(Fp), -N_)).transposed() @ Rclipe.inverted() @ Rm
ct = ponta + Fp * 0.405 + N_ * 0.006
SK.matrix_world = Matrix.Translation(ct - Rn @ (SK_C + Vector((0, 0, 0.059 - 0.006)))) @ Rn.to_4x4() @ M0; upd()
print("pé da frente antes", tuple(round(v, 3) for v in PH(FR + 'Foot')), "dedos→", tuple(round(v, 2) for v in (PH(FR + 'ToeBase') - PH(FR + 'Foot')).normalized()), "L", tuple(round(v, 2) for v in L), "F", tuple(round(v, 2) for v in F))
nose = ponta + Fp * 0.72
for lat in (0.13, 0.19, -0.13, -0.19):
    for desce in (0.03, 0.06):
        alvo = nose - N_ * desce + L * lat
        ik2(FR + 'UpLeg', FR + 'Leg', FR + 'Foot', alvo, polo(FR))
        vs = _malha(); a_ = BVHTree.FromPolygons(vs, _POLYS); b_ = _bvh_obj(DECK); pares = a_.overlap(b_)
        pts = [sum((vs[i] for i in _POLYS[ia]), Vector()) / len(_POLYS[ia]) for ia, ib in pares]
        Ti = (SK.matrix_world @ M0.inverted()).inverted()
        osso = {}
        for p in pts:
            b = min(('Foot', 'ToeBase', 'Leg', 'UpLeg'), key=lambda n: (p - PH(FR + n)).length); osso[b] = osso.get(b, 0) + 1
        print(f"lado {lat:+.2f} desce {desce:.2f}: chegou {round((PH(FR + 'Foot') - alvo).length, 3)} m do alvo | cruza {len(pares)} | perto de {osso} | joelho z {PH(FR + 'Leg').z - CHAO:.2f}")
print("fim")
