# Capivara deitada de barriga: pose calculada (barriga 2 mm do chão, dianteiras com cotovelo e antebraço no chão para a frente,
# traseiras dobradas sob o corpo com a sola no chão, cabeça um pouco mais baixa). Ações cap_deitar (40 q) e cap_deitado (96 q).
import bpy, math
from mathutils import Vector, Matrix, Quaternion
arm = bpy.data.objects["Capivara_rig"]; g = bpy.data.objects["Capivara"]; sc = bpy.context.scene
X = Vector((1, 0, 0)); Z = Vector((0, 0, 1))
REST = {b.name: b.matrix_local.copy() for b in arm.data.bones}; COMP = {b.name: b.length for b in arm.data.bones}
def ss(t): t = max(0, min(1, t)); return t * t * (3 - 2 * t)
def apontar(nome, cab, alvo):
    R0 = REST[nome].to_3x3(); d0 = (R0 @ Vector((0, 1, 0))).normalized(); q = d0.rotation_difference((alvo - cab).normalized())
    M = (q.to_matrix() @ R0).to_4x4(); M.translation = cab; return M
def dois_ossos(a0, alvo, a, b, dobra):
    d = alvo - a0; dist = min(d.length, a + b - 1e-4); dn = d.normalized()
    x = (a * a - b * b + dist * dist) / (2 * dist); h = math.sqrt(max(0, a * a - x * x))
    perp = (dobra - dn * dobra.dot(dn)).normalized(); return a0 + dn * x + perp * h
def ang(nome): d = (REST[nome].to_3x3() @ Vector((0, 1, 0))).normalized(); return math.degrees(math.atan2(d.z, -d.y))
def dirang(a): return Vector((0, -math.cos(math.radians(a)), math.sin(math.radians(a))))
A0 = {n: ang(n) for n in ("pelve", "lombar", "torax", "pescoco", "cabeca")}
dom = lambda v: g.vertex_groups[max(v.groups, key=lambda e: e.weight).group].name if v.groups else ""
BARRIGA = [v.index for v in g.data.vertices if dom(v) in ("pelve", "lombar", "torax", "escapula.E", "escapula.D", "coxa.E", "coxa.D", "perna.E", "perna.D", "pescoco")]
PATAS = [v.index for v in g.data.vertices if dom(v).startswith(("mao", "dedos", "antebraco", "canela", "perna"))]
def malha_min(ids):
    dg = bpy.context.evaluated_depsgraph_get(); me = g.evaluated_get(dg).to_mesh(); z = min(me.vertices[i].co.z for i in ids); g.evaluated_get(dg).to_mesh_clear(); return z
PIV = REST["pelve"].translation.copy()
INC = {"T": 0.10, "F": 0.15}; EH = [0.024]; FIX = {}; HT = [0.03]
CAN = [v.index for v in g.data.vertices if dom(v).startswith(("canela", "dedost"))]; MAO = [v.index for v in g.data.vertices if dom(v).startswith(("mao", "dedosf", "antebraco"))]
DOBRA = {}; LAST = {}
def pose(s, dz, uF=None, uT=None, hF=None, hT=None, extra=0.0, gui=0.0):
    """s 0..1 em pé→deitada; uF/uT = progresso do passo de cada pata (por lado), hF/hT = altura do pé no ar"""
    uF = uF or {"E": s, "D": s}; uT = uT or {"E": s, "D": s}; hF = hF or {}; hT = hT or {}
    for pb in arm.pose.bones: pb.rotation_mode = 'QUATERNION'; pb.location = (0, 0, 0); pb.rotation_quaternion = (1, 0, 0, 0)
    bpy.context.view_layer.update(); P = arm.pose.bones
    P["pelve"].matrix = Matrix.Translation(Vector((0, 0, dz * s))) @ REST["pelve"]; bpy.context.view_layer.update()
    for nm, alvo in (("lombar", A0["lombar"] + extra * 0.5), ("torax", A0["torax"] - 3 * s - extra * 0.5)):
        h = P[nm].head.copy(); P[nm].matrix = apontar(nm, h, h + dirang(alvo)); bpy.context.view_layer.update()
    for l in "ED":
        sx = 1 if l == "E" else -1
        # dianteira deitada: cotovelo no chão logo atrás do ombro, antebraço deitado para a frente, mão na ponta
        om = P[f"escapula.{l}"].tail.copy(); u = uF[l]; a_ = COMP[f"braco.{l}"]; b_ = COMP[f"antebraco.{l}"]; m_ = COMP[f"mao.{l}"]
        E_H = EH[0]; dz_ = min(a_ * 0.97, max(0.0, om.z - E_H)); cot1 = Vector((om.x, om.y + math.sqrt(max(0, a_ * a_ - dz_ * dz_)) * 0.9, om.z - dz_))
        cot1 = om + (cot1 - om).normalized() * a_
        pu1 = Vector((om.x, cot1.y - math.sqrt(max(0, b_ * b_ - (cot1.z - (E_H + 0.004)) ** 2)), E_H + 0.004))
        bola1 = pu1 + Vector((0, -1, -0.12)).normalized() * m_
        if l in FIX: cot1, pu1, bola1 = FIX[l]          # alvos fixos no chão (pose final)
        pu0 = REST[f"mao.{l}"].translation.copy(); bola0 = REST[f"dedosf.{l}"].translation.copy()
        pu = pu0.lerp(pu1, u); bola = bola0.lerp(bola1, u); pu.z += hF.get(l, 0); bola.z += hF.get(l, 0)
        hint = (cot1 - (om + pu1) / 2).normalized() if u > 0.5 else DOBRA.get("F" + l, Vector((0, 1, 0)))
        cot = dois_ossos(om, pu, a_, b_, hint); DOBRA["F" + l] = (cot - (om + pu) / 2).normalized()
        for nm, aa, bb in ((f"braco.{l}", om, cot), (f"antebraco.{l}", cot, pu), (f"mao.{l}", pu, bola)):
            P[nm].matrix = apontar(nm, aa, bb); bpy.context.view_layer.update()
        LAST[l] = (cot1.copy(), pu1.copy(), bola1.copy())
        dd = (REST[f"dedosf.{l}"].to_3x3() @ Vector((0, 1, 0))).normalized().lerp(Vector((0, -1, -0.05)).normalized(), u)
        P[f"dedosf.{l}"].matrix = apontar(f"dedosf.{l}", bola, bola + dd); bpy.context.view_layer.update()
        # traseira deitada: coxa parada na bacia (pele não faz aba); joelho onde a coxa deixa; jarrete para trás no chão; sola deitada
        quad = P[f"coxa.{l}"].head.copy(); u = uT[l]; L1 = COMP[f"coxa.{l}"]; L2 = COMP[f"perna.{l}"]; L3 = COMP[f"canela.{l}"]
        Mp = P["pelve"].matrix @ REST["pelve"].inverted()
        K1 = (Mp @ REST[f"perna.{l}"].translation.to_4d()).to_3d()            # joelho com a coxa no repouso da bacia
        hj = HT[0]; dzk = max(0.0, K1.z - hj); J1 = Vector((K1.x, K1.y + math.sqrt(max(0, L2 * L2 - min(dzk, L2 * 0.98) ** 2)), K1.z - min(dzk, L2 * 0.98)))
        B1 = J1 + Vector((0, -1, -0.06)).normalized() * L3
        if ("T" + l) in FIX: J1, B1 = FIX["T" + l]
        LAST["T" + l] = (J1.copy(), B1.copy())
        b0 = REST[f"dedost.{l}"].translation.copy(); j0 = REST[f"canela.{l}"].translation.copy()
        bT = b0.lerp(B1, u); bT.z += hT.get(l, 0)
        jar = j0.lerp(J1, ss(s)); jar = bT + (jar - bT).normalized() * L3
        hint = (REST[f"perna.{l}"].translation - (REST[f"coxa.{l}"].translation + j0) / 2).normalized()
        joe = dois_ossos(quad, jar, L1, L2, hint)
        for nm, aa, bb in ((f"coxa.{l}", quad, joe), (f"perna.{l}", joe, jar), (f"canela.{l}", jar, bT)):
            P[nm].matrix = apontar(nm, aa, bb); bpy.context.view_layer.update()
        Md = REST[f"dedost.{l}"].copy(); Md.translation = bT; P[f"dedost.{l}"].matrix = Md; bpy.context.view_layer.update()
    ap = A0["pescoco"] - 14 * s; ac_ = A0["cabeca"] - 10 * s
    h = P["pescoco"].head.copy(); P["pescoco"].matrix = apontar("pescoco", h, h + Quaternion(Z, math.radians(gui * 0.35)) @ dirang(ap)); bpy.context.view_layer.update()
    h = P["cabeca"].head.copy(); P["cabeca"].matrix = apontar("cabeca", h, h + Quaternion(Z, math.radians(gui)) @ dirang(ac_)); bpy.context.view_layer.update()
# altura da pose deitada pela malha: barriga a 2 mm; em cada altura a canela/punho inclinam até a pele ficar a 1 mm do chão
def ajustar_inc(dz):
    for _ in range(12):
        DOBRA.clear(); pose(1.0, dz); zt = malha_min(CAN); zf = malha_min(MAO)
        HT[0] = min(0.08, max(0.008, HT[0] + (0.001 - zt) * 0.9))
        if abs(zt - 0.001) < 0.0005: break
lo, hi = -0.40, 0.0
for _ in range(16):
    mid = (lo + hi) / 2; ajustar_inc(mid); DOBRA.clear(); pose(1.0, mid)
    if malha_min(BARRIGA) > 0.002: hi = mid
    else: lo = mid
DZ = hi; ajustar_inc(DZ)
ANTE = [v.index for v in g.data.vertices if dom(v).startswith(("antebraco", "mao", "dedosf"))]
for _ in range(12):   # cotovelo/antebraço: pele a 1 mm do chão
    DOBRA.clear(); pose(1.0, DZ); za = malha_min(ANTE); EH[0] += (0.001 - za) * 0.9
    if abs(za - 0.001) < 0.0005: break
DOBRA.clear(); pose(1.0, DZ); FIX.update({l: v for l, v in LAST.items()})
print('jarrete a', round(HT[0] * 100, 2), 'cm')
print("cotovelo a", round(EH[0] * 100, 2), "cm")
print(f"deitada: corpo desce {DZ*100:.1f} cm | barriga {malha_min(BARRIGA)*1000:.1f} mm | canela {malha_min(CAN)*1000:.1f} mm | mão {malha_min(MAO)*1000:.1f} mm | inclinações {INC}")
g["cap_deitada_dz"] = DZ
def chave(f):
    for pb in arm.pose.bones: pb.keyframe_insert("rotation_quaternion", frame=f); pb.keyframe_insert("location", frame=f)
def nova(n):
    a = bpy.data.actions.get(n)
    if a: bpy.data.actions.remove(a)
    a = bpy.data.actions.new(n); arm.animation_data.action = a; return a
def passo(f, f0, f1): u = min(1, max(0, (f - f0) / (f1 - f0))); return ss(u), math.sin(math.pi * u) ** 2
DOBRA.clear(); TD = 40; ac = nova("cap_deitar")
for f in range(TD + 1):
    s = ss((f - 4) / 32)
    fe, fd = passo(f, 2, 12), passo(f, 8, 18); te, td = passo(f, 14, 24), passo(f, 20, 30)
    pose(s, DZ, {"E": fe[0], "D": fd[0]}, {"E": te[0], "D": td[0]}, {"E": 0.03 * fe[1], "D": 0.03 * fd[1]}, {"E": 0.025 * te[1], "D": 0.025 * td[1]}); chave(f)
ac.use_fake_user = True; ac.use_frame_range = True; ac.frame_start = 0; ac.frame_end = TD
DOB_FIM = {k: v.copy() for k, v in DOBRA.items()}
TS = 96; ac2 = nova("cap_deitado")
CH = [(0, 0), (12, 0), (34, 16), (52, 16), (68, -12), (84, -12), (92, 0), (96, 0)]
def gk(f):
    for (f0, a0), (f1, a1) in zip(CH, CH[1:]):
        if f0 <= f <= f1: return a0 + (a1 - a0) * ss((f - f0) / max(1, f1 - f0))
    return 0
for f in range(TS + 1):
    DOBRA.clear(); DOBRA.update({k: v.copy() for k, v in DOB_FIM.items()})
    pose(1.0, DZ, extra=1.0 * math.sin(4 * math.pi * f / TS), gui=gk(f)); chave(f)
ac2.use_fake_user = True; ac2.use_frame_range = True; ac2.frame_start = 0; ac2.frame_end = TS - 1; ac2.use_cyclic = True
print("cap_deitar", TD, "q | cap_deitado", TS, "q"); bpy.ops.wm.save_mainfile()
