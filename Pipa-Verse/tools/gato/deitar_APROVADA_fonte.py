# Ações "deitar" (40 q, da pose sentada aprovada até a esfinge) e "deitado" (72 q, ciclo).
import bpy, math
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\deitar_pose.py", encoding="utf-8").read().split("BARRIGA = ")[0])
from mathutils import Vector, Matrix, Quaternion
SAP, SAL, SAT, SPESC, SHY, SHZ, SPF, SPT = g["sentar_final"]
DAP, DAL, DAT, DPESC, DHY, DHZ, DINCL, DSOBE = g["deitado"]
INCL_D[0] = DINCL; SOBE_F[0] = DSOBE; _ft, _fo, _jf = g["deitado_traseira"]; globals().update(FRENTE_T=_ft, FORA_T=_fo, JOELHO_FORA=_jf)
# posições finais (deitado) das patas, para o caminho de cada uma
globals().update(A_PELVE=DAP, A_LOMBAR=DAL, A_TORAX=DAT, A_PESC=DPESC); corpo_v3(DHZ, DHY); frente_deitada(); tras_dobrada()
P = arm.pose.bones
JOE_FIM = {l: (P[f"perna.{l}"].head - (P[f"coxa.{l}"].head + P[f"canela.{l}"].head) / 2).normalized() for l in "ED"}
FIM = {l: (P[f"mao.{l}"].head.copy(), P[f"dedosf.{l}"].head.copy(), P[f"dedost.{l}"].head.copy(), (P[f"canela.{l}"].tail - P[f"canela.{l}"].head).normalized()) for l in "ED"}
INI = {}
_acs = arm.animation_data.action; arm.animation_data.action = bpy.data.actions['sentado_APROVADA']; bpy.context.scene.frame_set(0); bpy.context.view_layer.update(); P = arm.pose.bones
JOE_INI = {l: (P[f"perna.{l}"].head - (P[f"coxa.{l}"].head + P[f"canela.{l}"].head) / 2).normalized() for l in "ED"}
arm.animation_data.action = _acs
for l in "ED":
    rec = Vector((0, SPF, 0)); INI[l] = (REST[f"mao.{l}"].translation + rec, REST[f"dedosf.{l}"].translation + rec, REST[f"dedost.{l}"].translation + Vector((0, -SPT, 0)))
DMT_SENT = Vector((0, -1, -0.87)).normalized()
def lerp(a, b, t): return a + (b - a) * t
DOBRA = {}
def pose_d(s, pF, pT, extra=0.0, dz=0.0, pTE=None):
    globals().update(A_PELVE=lerp(SAP, DAP, s), A_LOMBAR=lerp(SAL, DAL, s) + extra, A_TORAX=lerp(SAT, DAT, s) - extra, A_PESC=lerp(SPESC, DPESC, s))
    corpo_v3(lerp(SHZ, DHZ, s) + dz, lerp(SHY, DHY, s)); P = arm.pose.bones
    for l in "ED":
        u, h = pF[l]; pun = INI[l][0].lerp(FIM[l][0], u); pun.z += 0.025 * h
        bola = INI[l][1].lerp(FIM[l][1], u); bola.z += 0.025 * h
        ombro = P[f"escapula.{l}"].tail.copy()
        hint = DOBRA.get("F" + l, Vector((0, 1, -0.6)).normalized())
        cot, _ = dois_ossos(ombro, pun, COMP[f"braco.{l}"], COMP[f"antebraco.{l}"], hint)
        DOBRA["F" + l] = (cot - (ombro + pun) / 2).normalized()        # continua dobrando para o mesmo lado
        for nm, a, b in ((f"braco.{l}", ombro, cot), (f"antebraco.{l}", cot, pun), (f"mao.{l}", pun, bola)):
            P[nm].matrix = apontar(nm, a, b); bpy.context.view_layer.update()
        dd = (REST[f"dedosf.{l}"].to_3x3() @ Vector((0, 1, 0))).normalized().lerp(Vector((0, -1, -0.05)).normalized(), u)
        P[f"dedosf.{l}"].matrix = apontar(f"dedosf.{l}", bola, bola + dd); bpy.context.view_layer.update()
        # traseira: pata desliza do lugar sentado ao deitado, canela de 0,87 até a do deitado
        uT, hT = (pTE or {}).get(l, (pT, 0.0)); quad = P[f"coxa.{l}"].head.copy(); bolaT = INI[l][2].lerp(FIM[l][2], uT); bolaT.z += 0.015 * hT; dmt = DMT_SENT.lerp(FIM[l][3], s).normalized()
        jar = bolaT - dmt * COMP[f"canela.{l}"]; s_ = 1 if l == "E" else -1
        qd_ = JOE_INI[l].rotation_difference(JOE_FIM[l]); hint = (Quaternion().slerp(qd_, s) @ JOE_INI[l]).normalized()   # dobra: da sentada aprovada até a deitada aprovada
        joe, _ = dois_ossos(quad, jar, COMP[f"coxa.{l}"], COMP[f"perna.{l}"], hint)
        DOBRA["T" + l] = (joe - (quad + jar) / 2).normalized()
        for nm, a, b in ((f"coxa.{l}", quad, joe), (f"perna.{l}", joe, jar), (f"canela.{l}", jar, bolaT)):
            P[nm].matrix = apontar(nm, a, b); bpy.context.view_layer.update()
        Md = REST[f"dedost.{l}"].copy(); Md.translation = bolaT; P[f"dedost.{l}"].matrix = Md; bpy.context.view_layer.update()
    pescoco_cabeca()
    globals()["CURVA_RABO"] = lerp(18, 22, s); cabeca_e_rabo(1.0)
def passo(f, f0, f1):
    u = min(1, max(0, (f - f0) / (f1 - f0))); return ss(u), math.sin(math.pi * u) ** 2
def chave(f):
    for pb in arm.pose.bones: pb.keyframe_insert("rotation_quaternion", frame=f); pb.keyframe_insert("location", frame=f)
def nova(nome):
    a = bpy.data.actions.get(nome)
    if a: bpy.data.actions.remove(a)
    a = bpy.data.actions.new(nome); arm.animation_data.action = a; return a
R_S = g["raios_rabo"][0]; R_D = g["raios_rabo_d"][0]; globals()["RAIOS"] = {j: R_S for j in range(1, 7)}; RAIOS = globals()["RAIOS"]
TD = 40; ac = nova("deitar"); SUBIU = []
CORPO_D = [v.index for v in g.data.vertices if not _dom(v).startswith(("rabo", "dedos", "mao", "antebraco", "canela"))]
for f in range(TD + 1):
    s = ss((f - 2) / (TD - 12))
    for j in range(1, 7): RAIOS[j] = lerp(R_S, R_D, s) + 0.010 * math.sin(math.pi * min(1, f / TD))
    dz = 0.0; fp = {"E": passo(f, 16, 28), "D": passo(f, 24, 36)}; DOBRA_ANTES = {k: v.copy() for k, v in DOBRA.items()}
    for _ in range(12):   # corpo nunca abaixo do chão: sobe só o necessário neste quadro
        salvo = dict(DOBRA); pose_d(s, fp, ss(f / TD), dz=dz, pTE={"E": passo(f, 18, 27), "D": passo(f, 23, 32)}); z = malha_min(CORPO_D)
        if z >= 0.0015: break
        DOBRA.clear(); DOBRA.update(salvo); dz += (0.002 - z) * 1.0
    SUBIU.append(round(dz * 1000, 1)); chave(f)
ac.use_fake_user = True; ac.use_frame_range = True; ac.frame_start = 0; ac.frame_end = TD
TS = 72; ac2 = nova("deitado"); DOBRA_FIM = {k: v.copy() for k, v in DOBRA_ANTES.items()}; DZ_FIM = dz
for j in range(1, 7): RAIOS[j] = R_D
CH = [(0, 0), (10, 0), (22, 32), (36, 32), (48, -24), (60, -24), (68, 0), (72, 0)]
def gui(f):
    for (f0, a0), (f1, a1) in zip(CH, CH[1:]):
        if f0 <= f <= f1: return a0 + (a1 - a0) * ss((f - f0) / max(1, f1 - f0))
    return 0
def orelha(f, i0):
    d = f - i0; return 30 * ss(d / 3) if 0 <= d <= 3 else (30 * (1 - ss((d - 3) / 8)) if 3 < d <= 11 else 0)
for f in range(TS + 1):
    resp = math.sin(4 * math.pi * f / TS)
    DOBRA.clear(); DOBRA.update({k: v.copy() for k, v in DOBRA_FIM.items()})
    pose_d(1.0, {"E": (1, 0), "D": (1, 0)}, 1.0, extra=0.8 * resp, dz=DZ_FIM)
    P = arm.pose.bones; gg = math.radians(gui(f))
    pc = P["pescoco"]; h0 = pc.head.copy(); pc.matrix = Matrix.Translation(h0) @ Quaternion(Z, 0.35 * gg).to_matrix().to_4x4() @ Matrix.Translation(-h0) @ pc.matrix; bpy.context.view_layer.update()
    hc = P["cabeca"].head.copy(); Mh = REST["cabeca"].copy(); Mh.translation = hc
    P["cabeca"].matrix = Matrix.Translation(hc) @ Quaternion(Z, gg).to_matrix().to_4x4() @ Matrix.Translation(-hc) @ Mh; bpy.context.view_layer.update()
    P["orelha.E"].rotation_quaternion = Quaternion(X, math.radians(orelha(f, 28))); P["orelha.D"].rotation_quaternion = Quaternion(X, math.radians(orelha(f, 54)))
    p6 = P["rabo6"]; c6 = p6.head.copy(); p6.matrix = Matrix.Translation(c6) @ Quaternion(Z, math.radians(16 * math.sin(2 * math.pi * f / TS))).to_matrix().to_4x4() @ Matrix.Translation(-c6) @ p6.matrix
    bpy.context.view_layer.update(); chave(f)
ac2.use_fake_user = True; ac2.use_frame_range = True; ac2.frame_start = 0; ac2.frame_end = TS - 1; ac2.use_cyclic = True
print("subida extra por quadro (mm):", SUBIU); print("deitar", TD, "q | deitado", TS, "q"); bpy.ops.wm.save_mainfile()
