# RECOIL DO ATACANTE (LUT-11: soco bate na guarda e volta) — 17/10/2026. Referência: melee_unarmed_base/cross_r_recoil (24 q, 0,77 s).
# Começa EXATAMENTE no quadro de impacto do kb_direto_APROVADA (punho esticado) e volta à guarda em 24 q, mais rápido no início
# (rebote: o punho é parado pela guarda e volta), com um tranco do tronco p/ trás nos primeiros quadros (só coluna e pescoço —
# quadril e pernas seguem as chaves aprovadas, pés não escorregam). Termina na guarda aprovada (= fim do direto).
import bpy, math
from mathutils import Quaternion, Matrix, Vector
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; ad = G.animation_data; ad.use_nla = False; W = G.matrix_world
SRC = bpy.data.actions["kb_direto_APROVADA"]; NOME = "recoil"; N = 24
F = Vector((0, -1, 0)); L = Vector((1, 0, 0))
ad.action = SRC; s0, s1 = map(int, SRC.frame_range)
imp, best = s0, -9.0
for f in range(s0, s1 + 1):                                  # impacto = punho D mais longe do peito (na horizontal)
    sc.frame_set(f); v = (W @ G.pose.bones["RightHand"].head) - (W @ G.pose.bones["Spine2"].head); v.z = 0.0; d = v.length
    if d > best: best, imp = d, f
print("impacto do direto no q%d (punho %.3f m do peito)" % (imp, best))
def tempo(f):
    x = f / (N - 1); return imp + (s1 - imp) * (1.0 - (1.0 - x) ** 2.2)        # rebote: rápido no começo, assenta no fim
quadros = []
for f in range(N):
    t = tempo(f); fi = int(math.floor(t)); sub = t - fi
    sc.frame_set(fi, subframe=sub); bpy.context.view_layer.update()
    tr = math.sin(math.pi * min(1.0, f / 9.0)) * (1.0 if f <= 9 else 0.0)        # tranco 0..1..0 em q0-9
    for nome, ang in (("Spine1", -4.0), ("Spine2", -3.0), ("Neck", 5.0)):
        if tr <= 0: break
        pb = G.pose.bones[nome]; Mw = W @ pb.matrix; h = Mw.translation.copy()
        pb.matrix = W.inverted() @ (Matrix.Translation(h) @ Quaternion(L, math.radians(ang * tr)).to_matrix().to_4x4() @ Matrix.Translation(-h) @ Mw)
        bpy.context.view_layer.update()
    quadros.append({pb.name: pb.matrix_basis.copy() for pb in G.pose.bones})
old = bpy.data.actions.get(NOME)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new(NOME); acao.use_fake_user = True; ad.action = acao
for f, q in enumerate(quadros):
    for pb in G.pose.bones:
        if pb.name.endswith("Bind") and "ForeArmTwist" not in pb.name: continue
        pb.matrix_basis = q[pb.name]
        pb.keyframe_insert("location", frame=f)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=f)
sc.frame_start = 0; sc.frame_end = N - 1; sc.frame_set(0)
print(NOME, N, "quadros; q0 = kb_direto_APROVADA q%d (impacto), fim = guarda" % imp)
bpy.ops.wm.save_mainfile(); print("salvo")
