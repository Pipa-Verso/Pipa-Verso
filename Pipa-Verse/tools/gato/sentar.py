# Ações "sentar" (descer, 32 q) e "sentado" (72 q, ciclo), usando a pose calculada em sentar_pose.py (g["sentar"]).
import bpy, math
from mathutils import Vector, Quaternion
src = open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\sentar_pose.py", encoding="utf-8").read()
exec(src.split("# busca:")[0])
ANGP, K, HY, HZ = g["sentar"]; BASE_R = {j + 1: r for j, r in enumerate(g["raios_rabo"])}; globals()["RAIOS"] = dict(BASE_R)
ini = (0.0, 0.0, QC.y, QC.z)
def passo_pata(f, f0, f1):   # progresso do passo (0..1) e altura da pata no ar
    s = ss((f - f0) / (f1 - f0)); h = (math.sin(math.pi * min(1, max(0, (f - f0) / (f1 - f0)))) ** 2)
    return s, h
def chave(ac, f):
    for pb in arm.pose.bones: pb.keyframe_insert("rotation_quaternion", frame=f); pb.keyframe_insert("location", frame=f)
def nova(nome):
    a = bpy.data.actions.get(nome)
    if a: bpy.data.actions.remove(a)
    a = bpy.data.actions.new(nome); arm.animation_data_create(); arm.animation_data.action = a; return a
TD = 32
ac = nova("sentar")
for f in range(TD + 1):
    s = ss((f - 6) / (TD - 6))                                   # corpo desce depois que as patas começam a andar
    angp, k, hy, hz = [a + (b - a) * s for a, b in zip(ini, (ANGP, K, HY, HZ))]
    INCL_CANELA[0] = g.get("incl_canela", 0.87) * s
    pFE = passo_pata(f, 2, 10); pFD = passo_pata(f, 7, 15); pTE = passo_pata(f, 10, 19); pTD = passo_pata(f, 15, 24)
    corpo(angp, k, hy, hz)
    pernas(s, passos={"FE": pFE[0], "FD": pFD[0], "TE": pTE[0], "TD": pTD[0]}, ergue={"FE": 0.02 * pFE[1], "FD": 0.02 * pFD[1], "TE": 0.025 * pTE[1], "TD": 0.025 * pTD[1]})
    folga = 0.006 * (1 - ss((f - 24) / 8))   # folga do rabo na descida (some no fim, emenda com o sentado)
    for j in BASE_R: RAIOS[j] = BASE_R[j] + folga
    cabeca_e_rabo(s); chave(ac, f)
ac.use_fake_user = True; ac.use_frame_range = True; ac.frame_start = 0; ac.frame_end = TD
TS = 72
for j in BASE_R: RAIOS[j] = BASE_R[j]
ac2 = nova("sentado")
CH = [(0, 0), (8, 0), (20, 30), (34, 30), (46, -20), (58, -20), (68, 0), (72, 0)]
def gui(f):
    for (f0, a0), (f1, a1) in zip(CH, CH[1:]):
        if f0 <= f <= f1: return a0 + (a1 - a0) * ss((f - f0) / max(1, f1 - f0))
    return 0
def orelha(f, i0):
    d = f - i0; return 30 * ss(d / 3) if 0 <= d <= 3 else (30 * (1 - ss((d - 3) / 8)) if 3 < d <= 11 else 0)
for f in range(TS + 1):
    resp = math.sin(4 * math.pi * f / TS)
    corpo(ANGP, K + 0.8 * resp, HY, HZ); pernas(1.0); cabeca_e_rabo(1.0)
    P = arm.pose.bones; gg = math.radians(gui(f))
    P["pescoco"].rotation_quaternion = Quaternion(Z, 0.35 * gg) @ P["pescoco"].rotation_quaternion; bpy.context.view_layer.update()
    hc = P["cabeca"].head.copy(); Mh = REST["cabeca"].copy(); Mh.translation = hc
    from mathutils import Matrix
    P["cabeca"].matrix = Matrix.Translation(hc) @ Quaternion(Z, gg).to_matrix().to_4x4() @ Matrix.Translation(-hc) @ Mh; bpy.context.view_layer.update()
    P["orelha.E"].rotation_quaternion = Quaternion(X, math.radians(orelha(f, 26))); P["orelha.D"].rotation_quaternion = Quaternion(X, math.radians(orelha(f, 52)))
    p6 = P["rabo6"]; c6 = p6.head.copy()   # ponta mexe no chão: gira em torno da vertical do mundo
    p6.matrix = Matrix.Translation(c6) @ Quaternion(Z, math.radians(16 * math.sin(2 * math.pi * f / TS))).to_matrix().to_4x4() @ Matrix.Translation(-c6) @ p6.matrix
    bpy.context.view_layer.update(); chave(ac2, f)
ac2.use_fake_user = True; ac2.use_frame_range = True; ac2.frame_start = 0; ac2.frame_end = TS - 1; ac2.use_cyclic = True
print("sentar", TD, "q | sentado", TS, "q")
bpy.ops.wm.save_mainfile()
