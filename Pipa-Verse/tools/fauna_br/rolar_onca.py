# Onça rola da esfinge (on_deitado_APROVADA q0) para deitada de lado (deitar_lado_onca, parâmetros de lzG.py), fica de lado em loop e volta.
# on_rolar (60 q), on_de_lado (144 q, loop), on_desrolar (60 q = rolar ao contrário). Altura do corpo corrigida por quadro (curva suave):
# nada no chão, tronco encostando.
import bpy, math
from mathutils import Vector, Quaternion
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\lzG.py", encoding="utf-8").read())
Z = Vector((0, 0, 1))
def ss(t): t = max(0, min(1, t)); return t * t * (3 - 2 * t)
def local():
    return {pb.name: (pb.rotation_quaternion.copy(), pb.location.copy()) for pb in arm.pose.bones}
def aplicar(L):
    for pb in arm.pose.bones:
        q, l = L[pb.name]; pb.rotation_mode = 'QUATERNION'; pb.rotation_quaternion = q; pb.location = l
    bpy.context.view_layer.update()
LADO_POSE = local()                                          # pose de lado (lzG.py já aplicou)
arm.animation_data.action = bpy.data.actions["on_deitado_APROVADA"]; sc.frame_set(0); bpy.context.view_layer.update()
ESF = local(); arm.animation_data.action = None
TUDO = list(range(len(g.data.vertices)))
from mathutils import Matrix
aplicar(ESF); M_ESF = arm.pose.bones["pelve"].matrix.copy()
aplicar(LADO_POSE); M_LADO = arm.pose.bones["pelve"].matrix.copy()
ROLL_ANG = -LADO * PR["ROLL"]
def rot_piv(px, ang):
    piv = Vector((px, M_ESF.translation.y, 0.0))
    return Matrix.Translation(piv) @ Quaternion(Vector((0, 1, 0)), math.radians(ang)).to_matrix().to_4x4() @ Matrix.Translation(-piv)
# borda de apoio: o lado (x) que deixa o rolamento puro mais perto da pose final
PX = min((0.16, -0.16, 0.0), key=lambda px: ((rot_piv(px, ROLL_ANG) @ M_ESF).translation - M_LADO.translation).length)
RES = M_LADO @ (rot_piv(PX, ROLL_ANG) @ M_ESF).inverted()      # resto (pequeno) entre o rolamento puro e a pose final
def pelve_mundo(w):
    Mr = rot_piv(PX, ROLL_ANG * w) @ M_ESF
    q = Quaternion((1, 0, 0, 0)).slerp(RES.to_quaternion(), w); tr = RES.translation * w
    return Matrix.Translation(tr) @ q.to_matrix().to_4x4() @ Mr
def mistura(w_corpo, w_pernas, w_cab):
    L = {}
    for n in ESF:
        qa, la = ESF[n]; qb, lb = LADO_POSE[n]
        if qa.dot(qb) < 0: qb = -qb
        w = w_corpo if n in ("raiz", "pelve", "lombar", "torax") or n.startswith("rabo") else (w_cab if n in ("pescoco", "cabeca") or n.startswith(("orelha", "olho")) else w_pernas)
        L[n] = (qa.slerp(qb, w), la.lerp(lb, w))
    return L
TR = 60
def pesos(f):   # pernas soltam primeiro, corpo tomba, cabeça acompanha por último
    u = f / TR; wc = ss((u - 0.05) / 0.8)
    return wc, wc ** globals().get("EXP_P", 1.0), ss((u - 0.3) / 0.7)
def com_altura(L, dz, w_corpo=None):
    aplicar(L)
    if w_corpo is not None:
        arm.pose.bones["pelve"].matrix = pelve_mundo(w_corpo); bpy.context.view_layer.update()
    pb = arm.pose.bones["raiz"]; pb.matrix = Matrix.Translation(Vector((0, 0, dz))) @ pb.matrix; bpy.context.view_layer.update()
# pernas de baixo: menor giro (no mundo, em torno do eixo do corpo, no ombro/quadril) que tira a perna do chão
PERNAS = {"F": ("braco", ("antebraco", "mao", "dedosf", "braco")), "T": ("coxa", ("perna", "canela", "dedost", "coxa"))}
IDS = {(k, l): [v.index for v in g.data.vertices if dom(v).startswith(tuple(p + "." + l for p in pre[1]))] for k, pre in PERNAS.items() for l in "ED"}
def girar_perna(k, l, ang):
    if abs(ang) < 1e-6: return
    pb = arm.pose.bones[f"{PERNAS[k][0]}.{l}"]; h = pb.head.copy()
    pb.matrix = Matrix.Translation(h) @ Quaternion(Vector((0, 1, 0)), math.radians(ang)).to_matrix().to_4x4() @ Matrix.Translation(-h) @ pb.matrix
    bpy.context.view_layer.update()
def pose_completa(f, cor=None):
    com_altura(mistura(*pesos(f)), 0.0, pesos(f)[0])
    for key, a in (cor or {}).items(): girar_perna(key[0], key[1], a)
CORR = {key: [0.0] * (TR + 1) for key in IDS}
for f in range(TR + 1):
    for key in IDS:
        melhor = 0.0
        for sinal in (1, -1):
            for a in range(0, 91, 5):
                pose_completa(f, {**{kk: CORR[kk][f] for kk in IDS}, key: sinal * a})
                if malha_min(IDS[key]) >= 0.002: melhor = sinal * a; break
            else: continue
            if melhor != 0.0 or True: break
        CORR[key][f] = melhor
for key in IDS:   # curva suave (mantém o maior giro por perto)
    c = CORR[key]; Mx = [max(c[max(0, i - 4):i + 5], key=abs) for i in range(TR + 1)]
    wg_ = [math.exp(-(k_ / 2.5) ** 2) for k_ in range(-6, 7)]
    CORR[key] = [sum(Mx[min(TR, max(0, i + k_))] * wg_[k_ + 6] for k_ in range(-6, 7)) / sum(wg_) for i in range(TR + 1)]
    CORR[key][0] = 0.0; CORR[key][TR] = 0.0
print("giros das pernas (graus, a cada 5 q):", {f"{k}{l}": [round(x) for x in CORR[(k, l)][::5]] for k, l in CORR})
# passada 1: quanto o corpo precisa subir (nada abaixo de 1 mm) em cada quadro
NEED = []
for f in range(TR + 1):
    pose_completa(f, {kk: CORR[kk][f] for kk in IDS}); NEED.append(max(0.0, 0.001 - malha_min(TUDO)))
M = [max(NEED[max(0, i - 4):i + 5]) for i in range(TR + 1)]
wg = [math.exp(-(k / 2.5) ** 2) for k in range(-6, 7)]
LIFT = [max(M[i], sum(M[min(TR, max(0, i + k))] * wg[k + 6] for k in range(-6, 7)) / sum(wg)) for i in range(TR + 1)]
def chave(f):
    for pb in arm.pose.bones: pb.keyframe_insert("rotation_quaternion", frame=f); pb.keyframe_insert("location", frame=f)
def nova(n):
    a = bpy.data.actions.get(n)
    if a: bpy.data.actions.remove(a)
    a = bpy.data.actions.new(n); arm.animation_data.action = a; return a
ac = nova("on_rolar")
for f in range(TR + 1):
    pose_completa(f, {kk: CORR[kk][f] for kk in IDS}); pb = arm.pose.bones['raiz']; pb.matrix = Matrix.Translation(Vector((0, 0, LIFT[f]))) @ pb.matrix; bpy.context.view_layer.update(); chave(f)
ac.use_fake_user = True; ac.use_frame_range = True; ac.frame_start = 0; ac.frame_end = TR
ac2 = nova("on_desrolar")
for f in range(TR + 1):
    g_ = TR - f; pose_completa(g_, {kk: CORR[kk][g_] for kk in IDS}); pb = arm.pose.bones['raiz']; pb.matrix = Matrix.Translation(Vector((0, 0, LIFT[g_]))) @ pb.matrix; bpy.context.view_layer.update(); chave(f)
ac2.use_fake_user = True; ac2.use_frame_range = True; ac2.frame_start = 0; ac2.frame_end = TR
# deitada de lado em loop: respira, cabeça olha em volta (no mundo), orelhas, ponta do rabo
TS = 144; ac3 = nova("on_de_lado")
TRL = [(0, 0), (20, 0), (40, 28), (62, 28), (78, 0), (96, -22), (114, -22), (130, 0), (144, 0)]
def yawt(f):
    for (f0, y0), (f1, y1) in zip(TRL, TRL[1:]):
        if f0 <= f <= f1: return y0 + (y1 - y0) * ss((f - f0) / max(1, f1 - f0))
    return 0
base_ym = PR.get("YAW_M", 0)
for f in range(TS + 1):
    fase = f / TS; r = math.sin(2 * math.pi * 4 * fase)
    pose_lado(1.0, {"YAW_M": base_ym + yawt(f), "CAB_EL": PR["CAB_EL"] + 3 * math.sin(2 * math.pi * 2 * fase)})
    P = arm.pose.bones
    tq = Quaternion(Vector((1, 0, 0)), math.radians(0.8 * r)); P["torax"].rotation_quaternion = tq @ P["torax"].rotation_quaternion
    tw = 8 * math.sin(2 * math.pi * 3 * fase) ** 9
    for ln, s_ in (("E", 1), ("D", -1)):
        P[f"orelha.{ln}"].rotation_quaternion = Quaternion(Vector((0, 1, 0)), math.radians(s_ * (tw + max(0, -s_ * yawt(f)) / 28 * 25)))
    for i in (5, 6):
        P[f"rabo{i}"].rotation_quaternion = Quaternion(Z, math.radians(10 * math.sin(2 * math.pi * 3 * fase) * (0.6 if i == 5 else 1))) @ P[f"rabo{i}"].rotation_quaternion
    bpy.context.view_layer.update(); chave(f)
ac3.use_fake_user = True; ac3.use_frame_range = True; ac3.frame_start = 0; ac3.frame_end = TS - 1; ac3.use_cyclic = True
bpy.ops.wm.save_mainfile(); print("on_rolar/on_desrolar", TR, "q | on_de_lado", TS, "q | apoio x", PX, "| resto", round(RES.translation.length * 1000), "mm", round(math.degrees(RES.to_quaternion().angle), 1), "° | elevação por quadro (mm)", [round(x * 1000) for x in LIFT[::5]])
