# Rolar v2: tronco tomba rígido sobre a borda da barriga (esfinge → de lado); patas ficam no chão e DESLIZAM da posição da
# esfinge para a posição de lado (IK de dois ossos no mundo, joelho/cotovelo entre as duas poses), nunca abaixo do chão.
import bpy, math
from mathutils import Vector, Quaternion, Matrix
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\lzG.py", encoding="utf-8").read())
Yv = Vector((0, 1, 0)); Zv = Vector((0, 0, 1))
REST = {b.name: b.matrix_local.copy() for b in arm.data.bones}; COMP = {b.name: b.length for b in arm.data.bones}
def ss(t): t = max(0, min(1, t)); return t * t * (3 - 2 * t)
def apontar(nome, cab, alvo):
    R0 = REST[nome].to_3x3(); d0 = (R0 @ Yv).normalized(); q = d0.rotation_difference((alvo - cab).normalized())
    M = (q.to_matrix() @ R0).to_4x4(); M.translation = cab; return M
def dois_ossos(a0, alvo, a, b, dobra):
    d = alvo - a0; dist = min(d.length, a + b - 1e-4); dn = d.normalized()
    x = (a * a - b * b + dist * dist) / (2 * dist); h = math.sqrt(max(0, a * a - x * x))
    perp = (dobra - dn * dobra.dot(dn)).normalized(); return a0 + dn * x + perp * h
def local(): return {pb.name: (pb.rotation_quaternion.copy(), pb.location.copy()) for pb in arm.pose.bones}
def aplicar(L):
    for pb in arm.pose.bones:
        q, l = L[pb.name]; pb.rotation_mode = 'QUATERNION'; pb.rotation_quaternion = q; pb.location = l
    bpy.context.view_layer.update()
CAD = {"F": ("braco", "antebraco", "mao", "dedosf"), "T": ("coxa", "perna", "canela", "dedost")}
def mundo():
    P = arm.pose.bones; W = {}
    for k, (a, b, c, d) in CAD.items():
        for l in "ED":
            W[(k, l)] = dict(raiz=P[f"{a}.{l}"].head.copy(), meio=P[f"{b}.{l}"].head.copy(), punho=P[f"{c}.{l}"].head.copy(), bola=P[f"{d}.{l}"].head.copy(), ponta=P[f"{d}.{l}"].tail.copy())
    return W, P["pelve"].matrix.copy()
LADO_L = local(); W_LADO, M_LADO = mundo()
arm.animation_data.action = bpy.data.actions["on_deitado_APROVADA"]; sc.frame_set(0); bpy.context.view_layer.update()
ESF_L = local(); W_ESF, M_ESF = mundo(); arm.animation_data.action = None
ROLL_ANG = -LADO * PR["ROLL"]
def rot_piv(px, ang):
    piv = Vector((px, M_ESF.translation.y, 0.0))
    return Matrix.Translation(piv) @ Quaternion(Yv, math.radians(ang)).to_matrix().to_4x4() @ Matrix.Translation(-piv)
PX = min((0.18, -0.18, 0.12, -0.12), key=lambda px: ((rot_piv(px, ROLL_ANG) @ M_ESF).translation - M_LADO.translation).length)
RES = M_LADO @ (rot_piv(PX, ROLL_ANG) @ M_ESF).inverted()
def pelve_mundo(w):
    Mr = rot_piv(PX, ROLL_ANG * w) @ M_ESF
    return Matrix.Translation(RES.translation * w) @ Quaternion((1, 0, 0, 0)).slerp(RES.to_quaternion(), w).to_matrix().to_4x4() @ Mr
PERNA_OSSOS = {f"{x}.{l}" for v in CAD.values() for x in v for l in "ED"}
TR = globals().get("TR_", 84)
def pesos(f):
    u = f / TR
    return ss((u - 0.10) / 0.75), ss((u - 0.0) / 0.85), ss((u - 0.30) / 0.70)   # tronco, patas (deslizam), cabeça
HPREV = {}
def montar(f, lift=0.0):
    wc, wl, wh = pesos(f); L = {}
    for n in ESF_L:
        qa, la = ESF_L[n]; qb, lb = LADO_L[n]
        if qa.dot(qb) < 0: qb = -qb
        w = wh if (n in ("pescoco", "cabeca") or n.startswith(("orelha", "olho"))) else wc
        L[n] = (qa.slerp(qb, w), la.lerp(lb, w))
    aplicar(L); P = arm.pose.bones
    P["pelve"].matrix = Matrix.Translation(Vector((0, 0, lift))) @ pelve_mundo(wc); bpy.context.view_layer.update()
    for k, (a, b, c, d) in CAD.items():
        for l in "ED":
            e, s = W_ESF[(k, l)], W_LADO[(k, l)]
            raiz = P[f"{a}.{l}"].head.copy()
            bola = e["bola"].lerp(s["bola"], wl); punho = e["punho"].lerp(s["punho"], wl); ponta = e["ponta"].lerp(s["ponta"], wl)
            bola.z = max(bola.z, 0.012); ponta.z = max(ponta.z, 0.006); punho.z = max(punho.z, 0.03)
            dm = (bola - punho).normalized(); punho = bola - dm * COMP[f"{c}.{l}"]
            hint_e = (e["meio"] - (e["raiz"] + e["punho"]) / 2).normalized(); hint_s = (s["meio"] - (s["raiz"] + s["punho"]) / 2).normalized()
            hint = hint_e.lerp(hint_s, wl).normalized()
            if (k, l) in HPREV: hint = (HPREV[(k, l)] * 0.6 + hint * 0.4).normalized()   # a dobra não inverte de um quadro para o outro
            meio = dois_ossos(raiz, punho, COMP[f"{a}.{l}"], COMP[f"{b}.{l}"], hint)
            for nm, aa, bb in ((f"{a}.{l}", raiz, meio), (f"{b}.{l}", meio, punho), (f"{c}.{l}", punho, bola), (f"{d}.{l}", bola, ponta)):
                P[nm].matrix = apontar(nm, aa, bb); bpy.context.view_layer.update()
            HPREV[(k, l)] = (meio - (raiz + punho) / 2).normalized()
            if k == "F" and f"axila.{l}" in P:
                P[f"axila.{l}"].rotation_quaternion = Quaternion((1, 0, 0, 0)).slerp(P[f"braco.{l}"].rotation_quaternion, 0.5); bpy.context.view_layer.update()
def fechar(f):
    w = ss((f / TR - 0.82) / 0.18)
    if w <= 0: return
    for n in PERNA_OSSOS | {"axila.E", "axila.D"}:
        if n not in arm.pose.bones: continue
        pb = arm.pose.bones[n]; qb, lb = LADO_L[n]; qa = pb.rotation_quaternion.copy()
        if qa.dot(qb) < 0: qb = -qb
        pb.rotation_quaternion = qa.slerp(qb, w)
    bpy.context.view_layer.update()
TUDO = list(range(len(g.data.vertices)))
NEED = []; HPREV.clear()
for f in range(TR + 1):
    montar(f); fechar(f); NEED.append(max(0.0, 0.001 - malha_min(TUDO)))
Mx = [max(NEED[max(0, i - 4):i + 5]) for i in range(TR + 1)]
wg = [math.exp(-(k / 2.5) ** 2) for k in range(-6, 7)]
LIFT = [max(Mx[i], sum(Mx[min(TR, max(0, i + k))] * wg[k + 6] for k in range(-6, 7)) / sum(wg)) for i in range(TR + 1)]
LIFT[TR] = 0.0; LIFT[0] = 0.0
def chave(f):
    for pb in arm.pose.bones: pb.rotation_mode = 'QUATERNION'; pb.keyframe_insert("rotation_quaternion", frame=f); pb.keyframe_insert("location", frame=f)
def nova(n):
    a = bpy.data.actions.get(n)
    if a: bpy.data.actions.remove(a)
    a = bpy.data.actions.new(n); arm.animation_data.action = a; return a
HPREV.clear(); QUADROS = []
for f in range(TR + 1):
    montar(f, LIFT[f]); fechar(f); QUADROS.append(local())
# suaviza as pernas no tempo (o braço de baixo mudava de direção rápido) — mantém início e fim exatos
OSS = [n for n in PERNA_OSSOS | {"axila.E", "axila.D"} if n in arm.pose.bones]
wsm = [math.exp(-(k / 2.0) ** 2) for k in range(-5, 6)]
SM = []
for f in range(TR + 1):
    L = dict(QUADROS[f])
    if 0 < f < TR:
        for n in OSS:
            ref = QUADROS[f][n][0]; acc = Quaternion((0, 0, 0, 0))
            for k, w in zip(range(-5, 6), wsm):
                q = QUADROS[min(TR, max(0, f + k))][n][0]
                if q.dot(ref) < 0: q = -q
                acc = Quaternion([a + w * b for a, b in zip(acc, q)])
            acc.normalize(); L[n] = (acc, QUADROS[f][n][1])
    SM.append(L)
# depois de suavizar, garante o chão: corpo sobe o que faltar (curva suave)
NEED2 = []
for f in range(TR + 1):
    aplicar(SM[f]); NEED2.append(max(0.0, 0.001 - malha_min(TUDO)))
Mx2 = [max(NEED2[max(0, i - 4):i + 5]) for i in range(TR + 1)]
L2 = [max(Mx2[i], sum(Mx2[min(TR, max(0, i + k))] * wg[k + 6] for k in range(-6, 7)) / sum(wg)) for i in range(TR + 1)]
for f in range(TR + 1):
    q, l = SM[f]["raiz"]; SM[f]["raiz"] = (q, l)   # raiz: Y local = cima do mundo
    if L2[f] > 0: SM[f]["raiz"] = (q, l + Vector((0, L2[f], 0)))
QUADROS = SM
print("elevação extra após suavizar (mm):", [round(x * 1000) for x in L2[::5]])
ac = nova("on_rolar")
for f in range(TR + 1): aplicar(QUADROS[f]); chave(f)
ac.use_fake_user = True; ac.use_frame_range = True; ac.frame_start = 0; ac.frame_end = TR
ac2 = nova("on_desrolar")
for f in range(TR + 1): aplicar(QUADROS[TR - f]); chave(f)
ac2.use_fake_user = True; ac2.use_frame_range = True; ac2.frame_start = 0; ac2.frame_end = TR
bpy.ops.wm.save_mainfile()
print("apoio x", PX, "| resto", round(RES.translation.length * 1000), "mm", round(math.degrees(RES.to_quaternion().angle), 1), "° | elevação (mm, a cada 5 q):", [round(x * 1000) for x in LIFT[::5]])
