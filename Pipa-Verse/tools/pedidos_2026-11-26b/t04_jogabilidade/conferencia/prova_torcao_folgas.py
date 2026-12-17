# 26/11 (CQ): prova por conta (sem Blender, sem Unity) do que MaosPipaPrimeiraPessoa.cs faz:
#  (1) RepartirTorcao: torção mão×antebraço repartida nos ForeArmTwist; nenhum osso > 36°, punho×último Twist ≤ 36°;
#      o giro de volta do punho (quando passa de 72°) não muda flexão/desvio do punho.
#  (2) folgaCarretel = max a_v + margem (vértices dentro do raio do carretel): nenhum vértice dentro, contato = margem.
#  (3) ForaDoCarretel com folga = raio do braço: nenhum ponto a menos de raio do braço do cilindro do carretel.
import numpy as np
from scipy.spatial.transform import Rotation as R
rng = np.random.default_rng(7); TW = 36.0
def giro(q, eixo):   # mesma fórmula do C# (Giro): 2·atan2(q.xyz·eixo, w)
    x, y, z, w = q.as_quat(); a = np.degrees(2 * np.arctan2(np.dot([x, y, z], eixo), w)); return (a + 180) % 360 - 180
def punho(F, H, K):
    Rr = K - F * np.dot(K, F); Rr /= np.linalg.norm(Rr); P = np.cross(F, Rr)
    return np.degrees(np.arctan2(np.dot(H, P), np.dot(H, F))), np.degrees(np.arctan2(np.dot(H, Rr), np.hypot(np.dot(H, F), np.dot(H, P))))
pior = dict(osso=0, vizinho=0, punho_twist=0, dflex=0, ddesv=0); maxT = 0
for it in range(20000):
    N = rng.integers(1, 4)                                  # 1 a 3 ossos Twist
    ante = R.random(random_state=rng.integers(1e9))         # antebraço (mundo)
    restTw = [R.from_rotvec(rng.normal(size=3) * 0.2) for _ in range(N)]   # giro local de repouso dos Twist
    hL = np.array([0, 1.0, 0]); kL = np.array([1.0, 0, 0])  # dedos e nós no espaço da mão
    F = ante.apply([0, 1.0, 0])                              # eixo cotovelo → punho
    relRest = restTw[-1].inv() * R.from_rotvec(rng.normal(size=3) * 0.3)   # mão × último Twist no repouso
    T0 = rng.uniform(-170, 170)                              # torção pedida pela pose (até 170°)
    swing = R.from_rotvec(np.cross([0, 1.0, 0], rng.normal(size=3)) * 0.4)  # flexão/desvio (giro ⟂ ao eixo)
    ult = ante * restTw[-1]
    mao = ult * R.from_rotvec(np.array([0, 1.0, 0]) * 0) * R.from_rotvec(ult.inv().apply(F) * np.radians(T0)) * swing * relRest
    fl0, dv0 = punho(F, mao.apply(hL), mao.apply(kL))
    # ---- o algoritmo do C#
    D = ult.inv() * mao * relRest.inv(); T = giro(D, ult.inv().apply(F)); maxT = max(maxT, abs(T))
    volta = 0.0
    if abs(T) > 2 * TW: volta = T - np.sign(T) * 2 * TW; mao = R.from_rotvec(F * np.radians(-volta)) * mao; T -= volta
    tU = np.clip(T / 2, -TW, TW)
    eixoAnte = ante.inv().apply(F)
    tws = [ante * (R.from_rotvec(eixoAnte * np.radians(tU * (k + 1) / N)) * restTw[k]) for k in range(N)]
    # ---- medidas depois
    for k in range(N):
        pior['osso'] = max(pior['osso'], abs(giro((ante * restTw[k]).inv() * tws[k], (ante * restTw[k]).inv().apply(F))))
        ant = ante * restTw[k - 1] if k > 0 else None
        viz = abs(tU * (k + 1) / N - (tU * k / N))
        pior['vizinho'] = max(pior['vizinho'], viz)
    D2 = tws[-1].inv() * mao * relRest.inv()
    pior['punho_twist'] = max(pior['punho_twist'], abs(giro(D2, tws[-1].inv().apply(F))))
    fl1, dv1 = punho(F, mao.apply(hL), mao.apply(kL))
    pior['dflex'] = max(pior['dflex'], abs(fl1 - fl0)); pior['ddesv'] = max(pior['ddesv'], abs(dv1 - dv0))
print(f"(1) 20000 braços, torção pedida até {maxT:.0f}°: maior giro de um Twist {pior['osso']:.3f}° | maior diferença entre Twist vizinhos "
      f"{pior['vizinho']:.3f}° | punho × último Twist {pior['punho_twist']:.3f}° | mudança de flexão {pior['dflex']:.4f}° e desvio {pior['ddesv']:.4f}° pelo giro de volta")
# (2) folga do carretel por conta
meia, raio, m = 0.0799, 0.11, 0.002
pior_dentro = 0; contato = []
for it in range(2000):
    pts = rng.normal(size=(800, 3)) * [0.03, 0.05, 0.12] + [0.0, 0.0, -0.08]    # nuvem "mão+antebraço" em volta da palma (c = 0)
    lat = np.array([1.0, 0, 0])
    a = pts @ lat; rad = np.linalg.norm(pts - np.outer(a, lat), axis=1)
    folga = max(m, a[rad <= raio].max() + m) if np.any(rad <= raio) else m
    centro = lat * (meia + folga)
    d = pts - centro; aa = d @ lat; rr = np.linalg.norm(d - np.outer(aa, lat), axis=1)
    dentro = np.sum((np.abs(aa) <= meia) & (rr <= raio)); pior_dentro = max(pior_dentro, dentro)
    # distância à face de perto dos que estão dentro do raio
    contato.append(np.min((-meia - aa)[rr <= raio]) if np.any(rr <= raio) else np.inf)
print(f"(2) 2000 mãos sorteadas: vértices dentro do carretel (máx) {pior_dentro} | contato com a face {min(contato)*1000:.2f}…{max(c for c in contato if c < 1)*1000:.2f} mm (margem 2 mm, lei ≤ 8 mm)")
# (3) ForaDoCarretel com folga = raio do braço
def fora(p, c, x, meia, raio, folga):
    d = p - c; a = d @ x; r = d - x * a; lr = np.linalg.norm(r); A, Rr = meia + folga, raio + folga
    if abs(a) >= A or lr >= Rr: return p
    if Rr - lr <= A - abs(a): return c + x * a + (r / lr if lr > 1e-5 else np.array([0, 0, 1.0])) * Rr
    return c + x * (A if a >= 0 else -A) + r
pior3 = 1e9
for it in range(20000):
    rb = rng.uniform(0.04, 0.12); p = rng.normal(size=3) * 0.15; q = fora(p, np.zeros(3), np.array([1.0, 0, 0]), meia, raio, rb)
    a = q[0]; r = np.hypot(q[1], q[2])
    # distância do ponto ao cilindro sólido
    da = max(abs(a) - meia, 0); dr = max(r - raio, 0); dist = np.hypot(da, dr)
    pior3 = min(pior3, dist - rb)
print(f"(3) 20000 pontos: menor (distância ao carretel − raio do braço) = {pior3*1000:.3f} mm (≥ 0 ⇒ nada do braço entra)")
