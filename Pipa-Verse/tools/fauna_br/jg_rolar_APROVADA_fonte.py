# Jaguar rola da esfinge (jg_deitado_APROVADA q0) para deitada de lado, com PESO (vídeo do esturro 99–104 s):
# o quadril tomba primeiro, o peito vem atrasado, as patas de cima caem soltas sobre as de baixo, a cabeça fica de pé (no mundo)
# e acompanha por último. jg_rolar (72 q), jg_de_lado (144 q, loop), jg_desrolar (= rolar ao contrário).
import bpy, math
from mathutils import Vector, Matrix, Quaternion
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\jg_deitar.py", encoding="utf-8").read())
A_ROLL = math.radians(globals().get("ROLL", -88))          # deita sobre o lado DIREITO (−X)
PIV_X = globals().get("PIV_X", -0.13)
TR_ = globals().get("TR_", 72)
pose(1, 1, (1, 1), (0, 0), CAB_DEIT, 0, 1)
ESF = {pb.name: (pb.rotation_quaternion.copy(), pb.location.copy(), pb.scale.copy()) for pb in P}
Q_CAB = mundo("Head_M_013").to_quaternion(); Q_N = mundo("Neck_M_010").to_quaternion()
YC = (MW @ P["Root_M_05"].head).y
Q_ROOT0 = mundo("Root_M_05").to_quaternion()
HINT0 = {}
for _l in (FR["L"], FR["R"], TR["L"], TR["R"]):
    _r, _m, _p = MW @ P[_l[0]].head, MW @ P[_l[1]].head, MW @ P[_l[2]].head; HINT0[_l[0]] = (_m - (_r + _p) / 2).normalized()
def esfinge():
    for pb in P: q, l, s_ = ESF[pb.name]; pb.rotation_quaternion = q; pb.location = l; pb.scale = s_
    bpy.context.view_layer.update()
def rot_piv(ang, piv): return Matrix.Translation(piv) @ Quaternion(Y, ang).to_matrix().to_4x4() @ Matrix.Translation(-piv)
def ik(raiz_n, meio_n, ponta_n, pata_n, alvo_pata, w):
    if w <= 0: return
    pata = MW @ P[pata_n].head; ponta = MW @ P[ponta_n].head; meio = MW @ P[meio_n].head; raiz = MW @ P[raiz_n].head
    alvo = pata.lerp(alvo_pata, w); alvo_p = alvo + (ponta - pata)
    La = (meio - raiz).length; Lb = (ponta - meio).length
    dq = mundo("Root_M_05").to_quaternion() @ Q_ROOT0.inverted()
    hint = dq @ HINT0[raiz_n]                                  # dobra da esfinge, girada com o corpo (não inverte)
    m = dois_ossos(raiz, alvo_p, La, Lb, hint.normalized())
    if raiz_n == 'Hip_L_0220' and DBGU[0]: print('DBG u=%.3f' % DBGU[0], 'raiz', tuple(round(x,3) for x in raiz), 'alvo_p', tuple(round(x,3) for x in alvo_p), 'dist %.3f La+Lb %.3f' % ((alvo_p-raiz).length, La+Lb), 'hint', tuple(round(x,2) for x in hint), 'm', tuple(round(x,3) for x in m))
    qp = mundo(ponta_n).to_quaternion()
    apontar(raiz_n, m - raiz, meio_n); apontar(meio_n, alvo_p - (MW @ P[meio_n].head), ponta_n); orient(ponta_n, qp)
COXA_D = grupo("Hip_R", "Knee_R", "Ankle_R", "Toe")
COXA_D = [i for i in COXA_D if "_R_" in dom(g.data.vertices[i])]
BRACO_D = [i for i in grupo("Shoulder_R", "Elbow_R", "Wrist_R", "Finger") if "_R_" in dom(g.data.vertices[i])]
SG_COXA = globals().get("SG_COXA", -1)
DBGU = [None]
AM = {"Hip_R_0186": 0.0, "Shoulder_R_0112": 0.0}
def montar(u, lift=0.0, yaw=0.0, resp=0.0, cab_el=0.0):
    esfinge()
    wh = ss((u - 0.00) / 0.62); wc = ss((u - 0.14) / 0.62); wk = ss((u - 0.30) / 0.62); wd = ss((u - 0.35) / 0.55)
    piv = Vector((PIV_X, YC, 0.0))
    por("Root_M_05", Matrix.Translation(Vector((0, 0, lift + 0.002 * resp))) @ rot_piv(A_ROLL * wh, piv) @ mundo("Root_M_05"))
    CV = globals().get("CURVA_C", -12)   # coluna em C (peito e quadril curvam para o lado da barriga)
    for nn, kk in (("Spine1_M_06", 0.5), ("Spine2_M_07", 1.0), ("Chest_M_09", 0.8)):
        girar_mundo(nn, Quaternion(Z, math.radians(CV * kk * wh)), MW @ P[nn].head)
    if abs(wc - wh) > 1e-5: girar_mundo("Chest_M_09", Quaternion(Y, A_ROLL * (wc - wh)), MW @ P["Chest_M_09"].head)   # peito atrasado
    # coxa e braço de baixo giram em torno do eixo do corpo, de forma SUAVE (ângulo final calibrado × progresso do tombo)
    for raiz, ang in (("Hip_R_0186", AM["Hip_R_0186"]), ("Shoulder_R_0112", AM["Shoulder_R_0112"])):
        if abs(ang) > 1e-4: girar_mundo(raiz, Quaternion(Y, math.radians(ang * wh)), MW @ P[raiz].head)
    # patas de cima (esquerdas) caem soltas sobre as de baixo
    for (r, m, p_, d), (r2, m2, p2, d2), up in ((FR["L"], FR["R"], 0.055),):
        alvo = (MW @ P[d2].head) + Vector((0.0, -0.02, up))
        ik(r, m, p_, d, alvo, wd * 0.85)
    # rabo: deitado no chão, sem atravessar (curva para cima o necessário)
    RABO_IDS = globals().get("_RABO_IDS")
    TB = ("Tail0_M_0208", "Tail7_M_0209", "Tail8_M_0210", "Tail9_M_0211", "Tail10_M_0212")
    for _ in range(8):
        zr = malha_min(RABO)
        if zr >= 0.003: break
        for i, n in enumerate(TB): girar_mundo(n, Quaternion(X, math.radians((0.006 - zr) * 220 * (1 - i / 6))), MW @ P[n].head)
    # cabeça: fica de pé no mundo (pescoço divide a torção), olha em volta
    q_up = Quaternion(Z, math.radians(yaw)) @ Quaternion(X, math.radians(cab_el)) @ Q_CAB
    qn = mundo("Neck_M_010").to_quaternion(); qn_up = Quaternion(Z, math.radians(yaw * 0.4)) @ Q_N
    if qn.dot(qn_up) < 0: qn_up = -qn_up
    girar_mundo("Neck_M_010", Quaternion((1, 0, 0, 0)).slerp(qn_up @ qn.inverted(), 0.45 * wk), MW @ P["Neck_M_010"].head)
    NE = globals().get("NE", 50)
    for nn, kk in (("Neck_M_010", 0.6), ("Neck1_M_011", 0.4)):
        girar_mundo(nn, Quaternion(X, math.radians(-NE * kk * wk)), MW @ P[nn].head)   # ergue o pescoço (cabeça alta, como no vídeo)
    qh = mundo("Head_M_013").to_quaternion()
    if qh.dot(q_up) < 0: q_up = -q_up
    orient("Head_M_013", qh.slerp(q_up, wk))
def chave(f):
    for pb in P: pb.keyframe_insert("rotation_quaternion", frame=f); pb.keyframe_insert("location", frame=f); pb.keyframe_insert("scale", frame=f)
def nova(n):
    a = bpy.data.actions.get(n)
    if a: bpy.data.actions.remove(a)
    a = bpy.data.actions.new(n); arm.animation_data.action = a; return a
def suave(need, T):
    M = [max(need[max(0, i - 4):i + 5]) for i in range(T + 1)]; w = [math.exp(-(k / 2.5) ** 2) for k in range(-6, 7)]
    return [max(M[i], sum(M[min(T, max(0, i + k))] * w[k + 6] for k in range(-6, 7)) / sum(w)) for i in range(T + 1)]
for raiz, ids in (("Hip_R_0186", COXA_D), ("Shoulder_R_0112", BRACO_D)):
    melhor = None
    for sg in (-1, 1):
        a_ = 0.0
        for _ in range(40):
            AM[raiz] = a_; montar(1.0)
            if malha_min(ids) >= 0.002: break
            a_ += 2 * sg
        if melhor is None or abs(a_) < abs(melhor): melhor = a_
    AM[raiz] = melhor
print("giro final das pernas de baixo (graus):", AM)
NEED = []
for f in range(TR_ + 1):
    montar(f / TR_); NEED.append(max(0.0, 0.002 - malha_min(TUDO)))
LIFT = suave(NEED, TR_); LIFT[0] = 0.0
# no fim, a altura de repouso de lado (constante) = LIFT final
L_FIM = LIFT[TR_]
print("elevação (mm, a cada 6 q):", [round(x * 1000) for x in LIFT[::6]])
if globals().get("SO_TESTE"):
    montar(1.0, 0.0); import collections
    me = g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); c = collections.Counter(); mnz = {}
    for v in me.vertices:
        z = (g.matrix_world @ v.co).z
        if z < -0.005: n_ = dom(g.data.vertices[v.index]); c[n_] += 1; mnz[n_] = min(mnz.get(n_, 0), round(z * 1000))
    g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh_clear()
    print("abaixo do chão sem elevação (n, mm):", [(k, n, mnz[k]) for k, n in c.most_common(10)])
    montar(1.0, L_FIM)
else:
    QUA = []
    for f in range(TR_ + 1):
        montar(f / TR_, LIFT[f]); QUA.append({pb.name: (pb.rotation_quaternion.copy(), pb.location.copy(), pb.scale.copy()) for pb in P})
    def aplicar(L):
        for pb in P: q, l, s_ = L[pb.name]; pb.rotation_quaternion = q; pb.location = l; pb.scale = s_
        bpy.context.view_layer.update()
    ac = nova("jg_rolar")
    for f in range(TR_ + 1): aplicar(QUA[f]); chave(f)
    ac.use_fake_user = True; ac.use_frame_range = True; ac.frame_start = 0; ac.frame_end = TR_
    ac2 = nova("jg_desrolar")
    for f in range(TR_ + 1): aplicar(QUA[TR_ - f]); chave(f)
    ac2.use_fake_user = True; ac2.use_frame_range = True; ac2.frame_start = 0; ac2.frame_end = TR_
    TS = 144; ac3 = nova("jg_de_lado")
    TRL = [(0, 0), (20, 0), (40, 30), (62, 30), (78, 0), (96, -24), (114, -24), (130, 0), (144, 0)]
    def yawt(f):
        for (f0, y0), (f1, y1) in zip(TRL, TRL[1:]):
            if f0 <= f <= f1: return lerp(y0, y1, ss((f - f0) / max(1, f1 - f0)))
        return 0
    for f in range(TS + 1):
        fase = f / TS; r = math.sin(2 * math.pi * 4 * fase)
        montar(1.0, L_FIM, yawt(f), r, 2 * math.sin(2 * math.pi * 2 * fase))
        tw = 8 * math.sin(2 * math.pi * 3 * fase) ** 2
        girar_mundo("Ear1_L_0103", Quaternion(Z, math.radians(tw))); girar_mundo("Ear4_R_0106", Quaternion(Z, math.radians(-tw * 0.6)))
        for i, n in enumerate(("Tail14_M_0216", "Tail15_M_0200", "Tail16_M_0218")):
            girar_mundo(n, Quaternion(X, math.radians(10 * math.sin(2 * math.pi * 3 * fase) ** 2 * (0.5 + 0.25 * i))))
        chave(f)
    ac3.use_fake_user = True; ac3.use_frame_range = True; ac3.frame_start = 0; ac3.frame_end = TS - 1; ac3.use_cyclic = True
    bpy.ops.wm.save_mainfile(); print("jg_rolar/jg_desrolar", TR_, "q | jg_de_lado", TS, "q")
