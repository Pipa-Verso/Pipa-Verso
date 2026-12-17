# Ações "sentar" (36 q) e "sentado" (72 q, ciclo) sobre a pose final aprovada pela foto (g["sentar_final"]).
import bpy, math
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\sentar_v3.py", encoding="utf-8").read().split("hy = QC.y; hz = 0.07")[0])
from mathutils import Vector, Matrix, Quaternion
AP, AL, AT, APESC, HY, HZ, PF, PT = g["sentar_final"]
R_FIM = g["raios_rabo"][0]; globals()["CURVA_RABO"] = 18; globals()["RAIOS"] = {j: R_FIM for j in range(1, 7)}; RAIOS = globals()["RAIOS"]
def ang_mundo(nome):
    d = (REST[nome].to_3x3() @ Vector((0, 1, 0))).normalized(); return math.degrees(math.atan2(d.z, -d.y))
REP = {"pelve": ang_mundo("pelve"), "lombar": ang_mundo("lombar"), "torax": ang_mundo("torax"), "pescoco": ang_mundo("pescoco")}
def pose_s(s, passos, ergue, extra_torax=0.0, folga=0.0, rabo_s=None, sa=None):
    sa = s if sa is None else sa
    globals().update(A_PELVE=REP["pelve"] + (AP - REP["pelve"]) * sa, A_LOMBAR=REP["lombar"] + (AL - REP["lombar"]) * sa,
                     A_TORAX=REP["torax"] + (AT - REP["torax"]) * sa + extra_torax, A_PESC=REP["pescoco"] + (APESC - REP["pescoco"]) * s,
                     ESC_MISTURA=1.0 - 0.5 * sa, PASSO_F=PF, PASSO_T=PT)
    INCL_CANELA[0] = g.get("incl_canela", 0.87) * s
    corpo_v3(QC.z + (HZ - QC.z) * s, QC.y + (HY - QC.y) * s)
    pernas(s, passos=passos, ergue=ergue); pescoco_cabeca()
    for j in range(1, 7): RAIOS[j] = R_FIM + folga
    cabeca_e_rabo(s if rabo_s is None else rabo_s)
def passo_pata(f, f0, f1):
    u = min(1, max(0, (f - f0) / (f1 - f0))); return ss(u), math.sin(math.pi * u) ** 2
def chave(f):
    for pb in arm.pose.bones: pb.keyframe_insert("rotation_quaternion", frame=f); pb.keyframe_insert("location", frame=f)
def nova(nome):
    a = bpy.data.actions.get(nome)
    if a: bpy.data.actions.remove(a)
    a = bpy.data.actions.new(nome); arm.animation_data_create(); arm.animation_data.action = a; return a
for tr in list(arm.animation_data.nla_tracks) if arm.animation_data else []: arm.animation_data.nla_tracks.remove(tr)
TD = 36; ac = nova("sentar"); SA = []
for f in range(TD + 1):
    s = ss((f - 3) / (TD - 9))
    pFE = passo_pata(f, 20, 28); pFD = passo_pata(f, 25, 33); pTE = passo_pata(f, 3, 12); pTD = passo_pata(f, 8, 17)
    args = ({"FE": pFE[0], "FD": pFD[0], "TE": pTE[0], "TD": pTD[0]}, {"FE": 0.02 * pFE[1], "FD": 0.02 * pFD[1], "TE": 0.03 * pTE[1], "TD": 0.03 * pTD[1]})
    melhor = None
    for k in range(0, 21):   # arco da coluna: o mais perto de s que deixa a pata da frente alcançar (tenta avançar e atrasar)
        for sa in ((s + 0.02 * k, s - 0.02 * k) if k else (s,)):
            if not (0 <= sa <= 1): continue
            pose_s(s, *args, folga=0.010 * (1 - ss((f - 30) / 6)), sa=sa)
            P = arm.pose.bones; alc = max((P[f"escapula.{l}"].tail - P[f"mao.{l}"].head).length for l in "ED")
            if alc <= 0.1555: melhor = sa; break
        if melhor is not None: break
    if melhor is None: melhor = s; pose_s(s, *args, folga=0.010 * (1 - ss((f - 30) / 6)), sa=s)
    sa = melhor
    SA.append(round(sa, 3))
    chave(f)
ac.use_fake_user = True; ac.use_frame_range = True; ac.frame_start = 0; ac.frame_end = TD
TS = 72; ac2 = nova("sentado")
CH = [(0, 0), (8, 0), (20, 28), (34, 28), (46, -20), (58, -20), (68, 0), (72, 0)]
def gui(f):
    for (f0, a0), (f1, a1) in zip(CH, CH[1:]):
        if f0 <= f <= f1: return a0 + (a1 - a0) * ss((f - f0) / max(1, f1 - f0))
    return 0
def orelha(f, i0):
    d = f - i0; return 30 * ss(d / 3) if 0 <= d <= 3 else (30 * (1 - ss((d - 3) / 8)) if 3 < d <= 11 else 0)
for f in range(TS + 1):
    resp = math.sin(4 * math.pi * f / TS)
    pose_s(1.0, {}, {}, extra_torax=1.2 * resp)
    P = arm.pose.bones; gg = math.radians(gui(f))
    pc = P["pescoco"]; h0 = pc.head.copy(); pc.matrix = Matrix.Translation(h0) @ Quaternion(Z, 0.35 * gg).to_matrix().to_4x4() @ Matrix.Translation(-h0) @ pc.matrix; bpy.context.view_layer.update()
    hc = P["cabeca"].head.copy(); Mh = REST["cabeca"].copy(); Mh.translation = hc
    P["cabeca"].matrix = Matrix.Translation(hc) @ Quaternion(Z, gg).to_matrix().to_4x4() @ Matrix.Translation(-hc) @ Mh; bpy.context.view_layer.update()
    P["orelha.E"].rotation_quaternion = Quaternion(X, math.radians(orelha(f, 26))); P["orelha.D"].rotation_quaternion = Quaternion(X, math.radians(orelha(f, 52)))
    p6 = P["rabo6"]; c6 = p6.head.copy(); p6.matrix = Matrix.Translation(c6) @ Quaternion(Z, math.radians(16 * math.sin(2 * math.pi * f / TS))).to_matrix().to_4x4() @ Matrix.Translation(-c6) @ p6.matrix
    bpy.context.view_layer.update(); chave(f)
ac2.use_fake_user = True; ac2.use_frame_range = True; ac2.frame_start = 0; ac2.frame_end = TS - 1; ac2.use_cyclic = True
print("progresso do arco por quadro:", SA)
print("sentar", TD, "q | sentado", TS, "q")
bpy.ops.wm.save_mainfile()
