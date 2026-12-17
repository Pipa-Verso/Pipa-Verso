# t02 rodada15 — simula, fora do Unity, o montar com a correção (mesma conta do Pedalar.cs: PesoEntrada + AvancarClipe) a 60 q/s
# (relógio da prova) e mede no JSON aprovado: quadro do clipe por quadro de jogo, Δ máx de junta (rotação relativa ao pai, ≥ flexão)
# e flexão dos joelhos (eixo da perna, confere com o Unity: q20 120°). Uso: python simular15.py [pose_montar_bmx.json]
import json, math, sys, numpy as np
F = sys.argv[1] if len(sys.argv) > 1 else r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/pose_montar_bmx.json"
J = json.load(open(F)); os_ = J['ossos']; n = len(os_); Q = J['quadros']; R = np.array(J['rot']).reshape(Q, n, 4); ix = {o: i for i, o in enumerate(os_)}
PAI = {"Spine": "Hips", "Spine1": "Spine", "Spine2": "Spine1", "Neck": "Spine2", "Head": "Neck", "LeftShoulder": "Spine2", "LeftArm": "LeftShoulder",
       "LeftForeArm": "LeftArm", "LeftHand": "LeftForeArm", "RightShoulder": "Spine2", "RightArm": "RightShoulder", "RightForeArm": "RightArm",
       "RightHand": "RightForeArm", "LeftUpLeg": "Hips", "LeftLeg": "LeftUpLeg", "LeftFoot": "LeftLeg", "LeftToeBase": "LeftFoot", "RightUpLeg": "Hips",
       "RightLeg": "RightUpLeg", "RightFoot": "RightLeg", "RightToeBase": "RightFoot"}
def conj(q): return q * np.array([-1, -1, -1, 1])
def qmul(a, b):
    x1, y1, z1, w1 = a; x2, y2, z2, w2 = b
    return np.array([w1*x2 + x1*w2 + y1*z2 - z1*y2, w1*y2 - x1*z2 + y1*w2 + z1*x2, w1*z2 + x1*y2 - y1*x2 + z1*w2, w1*w2 - x1*x2 - y1*y2 - z1*z2])
def ang(a, b): return math.degrees(2*math.acos(min(1.0, abs(float(np.dot(a, b))/(np.linalg.norm(a)*np.linalg.norm(b))))))
def slerp(a, b, t):
    d = float(np.dot(a, b))
    if d < 0: b = -b; d = -d
    if d > 0.9995: r = a + t*(b - a); return r/np.linalg.norm(r)
    th = math.acos(d); return (math.sin((1-t)*th)*a + math.sin(t*th)*b)/math.sin(th)
def rotq(q, o):
    a = int(math.floor(q)); b = min(a+1, Q-1); return slerp(R[a, ix[o]], R[b, ix[o]], q - a)
def qrot(q, v):
    u = q[:3]; w = q[3]; return 2*np.dot(u, v)*u + (w*w - np.dot(u, u))*v + 2*w*np.cross(u, v)
def joelho(q, l):
    dn = np.array([0, -1., 0]); p = qrot(rotq(q, l+'UpLeg'), dn); s = qrot(rotq(q, l+'Leg'), dn); return math.degrees(math.acos(max(-1, min(1, np.dot(p, s)))))
D = []
for f in range(Q - 1):
    m = 0
    for o, p in PAI.items():
        a = qmul(conj(R[f, ix[p]]), R[f, ix[o]]); b = qmul(conj(R[f+1, ix[p]]), R[f+1, ix[o]]); m = max(m, ang(a, b))
    D.append(m)
TEMPO_MONTAR, VEL, dt = 0.30, 1080.0, 1/60
QPS = 45/TEMPO_MONTAR; T_ENT = min(max(TEMPO_MONTAR*0.4, 0.05), 0.25)
def avancar(q, dt, qps, s):
    for _ in range(64):
        if dt <= 1e-6: break
        i = math.floor(q + 1e-4) if s > 0 else math.ceil(q - 1e-4) - 1
        if i < 0 or i >= len(D): q += s*qps*dt; break
        taxa = min(qps, VEL/max(D[i], 0.01)); borda = i + 1 if s > 0 else i; falta = abs(borda - q); passo = taxa*dt
        if passo < falta: q += s*passo; break
        q = borda; dt -= falta/taxa
    return q
def rel_max(q0, q1):  # maior giro de junta entre dois instantes do clipe
    m = 0
    for o, p in PAI.items():
        a = qmul(conj(rotq(q0, p)), rotq(q0, o)); b = qmul(conj(rotq(q1, p)), rotq(q1, o)); m = max(m, ang(a, b))
    return m
t = 0; q = 0; k = 0; qa = 0; jE0 = joelho(0, 'Left'); jD0 = joelho(0, 'Right'); pior = (0, 0); pjo = (0, 0)
print("quadro  t(s)   peso  q do clipe  Δjunta máx  joelho E/D  Δjoelho")
while True:
    k += 1; t += dt; peso = min(1, t/T_ENT)
    if peso >= 0.999: q = avancar(q, dt, QPS, 1)
    if q >= 45: q = 45
    dj = rel_max(qa, q); jE = joelho(q, 'Left'); jD = joelho(q, 'Right'); djo = max(abs(jE - jE0), abs(jD - jD0))
    if dj > pior[0]: pior = (dj, q)
    if djo > pjo[0]: pjo = (djo, q)
    print(f"{k:4d}  {t:5.3f}  {peso:4.2f}  {q:8.2f}   {dj:6.1f}°   {jE:5.1f}/{jD:5.1f}  {djo:5.1f}°")
    qa, jE0, jD0 = q, jE, jD
    if q >= 45: break
print(f"RESUMO: montar {t:.3f} s ({k} quadros de jogo; antes 0,300 s = 18 quadros + mistura por cima) | Δjunta máx {pior[0]:.1f}° (q{pior[1]:.1f}) "
      f"| Δjoelho máx {pjo[0]:.1f}° (q{pjo[1]:.1f}) [prova: ≤ 20°] | joelho máx {max(joelho(x/4, l) for x in range(181) for l in ('Left', 'Right')):.0f}° [≤ 140]")
