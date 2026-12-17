# Ritmo do montar: Δ máx de junta por intervalo de quadro do clipe (rotação relativa ao pai, invariante ao repouso) e o tempo
# total com o limite de velocidade de junta. Mesma conta que o Pedalar.cs (rodada15) faz ao carregar o JSON.
import json, math, sys, numpy as np
J = json.load(open(sys.argv[1])); os_ = J['ossos']; n = len(os_); Q = J['quadros']; R = np.array(J['rot']).reshape(Q, n, 4)
ix = {o: i for i, o in enumerate(os_)}
PAI = {"Spine": "Hips", "Spine1": "Spine", "Spine2": "Spine1", "Neck": "Spine2", "Head": "Neck", "LeftShoulder": "Spine2", "LeftArm": "LeftShoulder",
       "LeftForeArm": "LeftArm", "LeftHand": "LeftForeArm", "RightShoulder": "Spine2", "RightArm": "RightShoulder", "RightForeArm": "RightArm",
       "RightHand": "RightForeArm", "LeftUpLeg": "Hips", "LeftLeg": "LeftUpLeg", "LeftFoot": "LeftLeg", "LeftToeBase": "LeftFoot", "RightUpLeg": "Hips",
       "RightLeg": "RightUpLeg", "RightFoot": "RightLeg", "RightToeBase": "RightFoot"}
def conj(q): return q * np.array([-1, -1, -1, 1])
def qmul(a, b):
    x1, y1, z1, w1 = a; x2, y2, z2, w2 = b
    return np.array([w1*x2 + x1*w2 + y1*z2 - z1*y2, w1*y2 - x1*z2 + y1*w2 + z1*x2, w1*z2 + x1*y2 - y1*x2 + z1*w2, w1*w2 - x1*x2 - y1*y2 - z1*z2])
def ang(a, b): return math.degrees(2*math.acos(min(1.0, abs(float(np.dot(a, b))))))
D = []
for f in range(Q - 1):
    m = 0; qual = ''
    for o, p in PAI.items():
        a = qmul(conj(R[f, ix[p]]), R[f, ix[o]]); b = qmul(conj(R[f+1, ix[p]]), R[f+1, ix[o]]); d = ang(a, b)
        if d > m: m = d; qual = o
    D.append((m, qual))
VEL = float(sys.argv[2]) if len(sys.argv) > 2 else 1200.0; QPS = 45/0.30
tot = 0; tot_lim = 0
for f, (d, o) in enumerate(D):
    qps = min(QPS, VEL / max(d, 1e-6)); tot += 1/QPS; tot_lim += 1/qps
    print(f"q{f:2d}->{f+1:2d} Δ {d:5.1f}° ({o:12s}) q/s {qps:6.1f}  Δ/quadro de jogo (60 fps) antes {d*QPS/60:5.1f}° depois {d*qps/60:5.1f}°")
print(f"tempo do montar: antes {tot:.3f} s, com limite {VEL:.0f}°/s: {tot_lim:.3f} s (Blender a 30 q/s: {45/30:.2f} s)")
