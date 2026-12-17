# -*- coding: utf-8 -*-
# T26 b18 (revisão): o laço da rabiola nos casos do cq11, com a malha real do laço e o mesmo algoritmo do patch
# (ParedeCauda.PiorAmostra / AmostrasFora + giro em volta da linha de Rabiola.Update).
import json, struct, sys, numpy as np
sys.dont_write_bytecode = True
from geo import *
p = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/FonteGlb/PipaRealista/Pipa_Tira.glb"
d = open(p, 'rb').read(); l = struct.unpack('<I', d[12:16])[0]; j = json.loads(d[20:20 + l]); b = d[20 + l + 8:]
V = []
for pr in j['meshes'][0]['primitives']:
    a = j['accessors'][pr['attributes']['POSITION']]; bv = j['bufferViews'][a['bufferView']]
    o = bv.get('byteOffset', 0) + a.get('byteOffset', 0); st = bv.get('byteStride', 12)
    V += [struct.unpack_from('<3f', b, o + i * st) for i in range(a['count'])]
V = np.array(V); V *= 0.27 / (V[:, 0].max() - V[:, 0].min())     # Rabiola.MalhaLaco: 27 cm de ponta a ponta
def extremos(V, D): return V[np.unique((D @ (V - (V.max(0) + V.min(0)) / 2).T).argmax(1))]
AMX = extremos(V, fib(1200)); AM26 = extremos(V, fib(0)); AM = np.unique(V, axis=0)   # patch: todos os vértices, sem repetir
print("laço: %d vértices, %d sem repetir (amostras do patch); só extremos em 1226 direções: %d; b18 original (26 direções): %d" % (len(V), len(AM), len(AMX), len(AM26)))

def pior_amostra(cena, p, R, am):
    W = p + am @ R.T; hit, pt, n, t = cena.linecast(p, W); prof = np.where(hit, np.einsum("ij,ij->i", pt - W, n), 0)
    i = prof.argmax(); return (prof[i], n[i]) if prof[i] > 0 else (0.0, None)

def amostras_fora(cena, c, R, am, cima, margem):
    pior0, nP = pior_amostra(cena, c, R, am)
    if pior0 <= 0: return c, 0.0
    p = c.copy(); pior = pior0
    for it in range(8):
        if pior <= 0: break
        q = p + nP * (pior + margem)
        if cena.linecast1(cima, q) is not None or cena.checksphere(q, 0.003): break
        p = q; pior, nP = pior_amostra(cena, p, R, am)
    if pior >= pior0: return c, pior0
    return p, pior

def laco(cena, c0, R, axisY, am=AM, giro=True):
    """o trecho novo de Rabiola.Update: sai pela normal; se sobra, gira em volta da linha (±15°…±90°)."""
    cima = c0 + axisY * 0.3
    c1, resto = amostras_fora(cena, c0, R, am, cima, 0.0015)
    if giro:
        for g in range(1, 7):
            for sg in (-1, 1):
                if resto <= 0: break
                R2 = eixo_angulo(axisY, sg * g * 15) @ R
                c2, r2 = amostras_fora(cena, c0, R2, am, cima, 0.0015)
                if r2 < resto: resto, c1, R = r2, c2, R2
    return c1, R, resto

def medir(cena, c, R):
    W = c + V @ R.T; pen = penetracao(cena, c, W)
    return pen.max() * 1000, int((cena.dentro(W) > 0).sum()), cena.dentro(W).max() * 1000

def caso(nome, cena, c, R, axisY, alvo=None):
    a = medir(cena, c, R)
    c1, R1, resto = laco(cena, c, R, axisY)
    d = medir(cena, c1, R1)
    cb, Rb, rb = laco(cena, c, R, axisY, am=AM26, giro=False); db = medir(cena, cb, Rb)
    ang = np.degrees(np.arccos(np.clip((np.trace(R.T @ R1) - 1) / 2, -1, 1)))
    print("%-26s ANTES %5.1f mm (%d vértices dentro)%s | b18 original (26 dir.) %5.2f mm (%d dentro) | REVISADO %5.2f mm, %d dentro (fundo %.2f mm); centro andou %.1f mm, girou %.0f°, resto %.2f mm"
          % (nome, a[0], a[1], " [log: %s mm]" % alvo if alvo else "", db[0], db[1], d[0], d[1], d[2], np.linalg.norm(c1 - c) * 1000, ang, resto * 1000))
    return d

PAREDE = ((-BIG, -BIG, -BIG), (BIG, BIG, 41.23))
# ---- w1_V45: laço 18 em (31.36,4.09,41.27), deitado na parede (z), linha na horizontal; a ponta da asa entra pelo topo (y=4.00) do
#      FrentePedra_G78 em (31.32,4.00,41.26), 39 mm. Asa para baixo: X do laço = (0,-1,0), Y (linha) = (1,0,0). A borda do topo fica
#      entre o centro (x=31.36: o raio reto do código antigo passava fora) e o ponto batido (x=31.32).
R45 = np.array([[0, -1, 0], [1, 0, 0], [0, 0, 1]], float).T
pedra = ((-BIG, -BIG, 41.23), (31.34, 4.00, 41.60))
caso("w1_V45 (FrentePedra_G78)", Cena([PAREDE, pedra]), np.array([31.36, 4.094, 41.27]), R45, np.array([1., 0, 0]), 39)
# ---- w1_V-45: laço 17 em (32.97,4.41,41.27), pendurado junto da parede; a asa entra na face n=(-1,0,0) do Casa_G78_Vidros em
#      (33.07,4.38,41.26), 26 mm. X do laço = (1,0,0), linha na vertical.
vidro = ((33.07, 4.0, 41.23), (33.6, 5.0, 41.45))
caso("w1_V-45 (Casa_G78_Vidros)", Cena([PAREDE, vidro]), np.array([32.9612, 4.41, 41.27]), np.eye(3), np.array([0, 1., 0]), 26)
# ---- os outros do cq11 pela mesma conta (topo de pedra/laje embaixo de laço inclinado)
# ---- casos que o cq11 não teve
print("-- casos fora do log")
caso("quina fechada (chão+parede)", Cena([((-BIG, -BIG, -BIG), (BIG, 0, BIG)), ((0.05, -BIG, -BIG), (BIG, BIG, BIG))]), np.array([0.0, 0.05, 0.0]), eixo_angulo(np.array([0, 0, 1.]), -35), eixo_angulo(np.array([0, 0, 1.]), -35) @ np.array([0, 1., 0]))
caso("parede fina (chapa 2 cm)", Cena([((0.08, -1, -1), (0.10, 1, 1))]), np.zeros(3), np.eye(3), np.array([0, 1., 0]))
caso("fresta de 20 cm (não cabe)", Cena([((-BIG, -BIG, -BIG), (-0.10, BIG, BIG)), ((0.10, -BIG, -BIG), (BIG, BIG, BIG))]), np.zeros(3), np.eye(3), np.array([0, 1., 0]))
caso("laço deitado no degrau", Cena([((-BIG, -BIG, -BIG), (BIG, 0, BIG)), ((0.09, -BIG, -BIG), (BIG, 0.18, BIG))]), np.array([0.0, 0.045, 0.0]), eixo_angulo(np.array([1., 0, 0]), 90), np.array([0, 0, -1.]))
# 4000 poses ao acaso junto de uma quina de 3 faces (ponto de cima livre e trecho livre, como o Solida garante)
rng = np.random.default_rng(7); cena = Cena([((-BIG, -BIG, -BIG), (BIG, 0, BIG)), ((0.12, -BIG, -BIG), (BIG, BIG, BIG)), ((-BIG, -BIG, 0.12), (0.0, 0.2, BIG))])
pa = pd = 0; n1 = 0; nb = 0; pb = 0; nd = 0; ruins = []
for i in range(4000):
    q = rng.normal(size=4); q /= np.linalg.norm(q); w, x, y, z = q
    R = np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])
    c = np.array([rng.uniform(-0.2, 0.08), rng.uniform(0.04, 0.2), rng.uniform(-0.2, 0.08)])
    cima = c + R[:, 1] * 0.3
    if cena.checksphere(c, 0.04) or cena.checksphere(cima, 0.04) or cena.linecast1(cima, c) is not None: continue
    a = medir(cena, c, R)[0]
    if a <= 0: continue
    c1, R1, resto = laco(cena, c, R, R[:, 1]); dd = medir(cena, c1, R1)[0]
    cb, Rb, rb = laco(cena, c, R, R[:, 1], am=AM26, giro=False); db = medir(cena, cb, Rb)[0]
    n1 += 1; pa = max(pa, a); pd = max(pd, dd); pb = max(pb, db); nb += db > 1.0; nd += dd > 1.0
    if dd > 1.0: ruins.append((dd, a, c, resto, np.linalg.norm(c1 - c)))
print("quina de 3 faces, %d poses ao acaso com o laço dentro: ANTES até %.0f mm | b18 original até %.1f mm (%d poses > 1 mm) | REVISADO até %.2f mm (%d poses > 1 mm)" % (n1, pa, pb, nb, pd, nd))
for r in sorted(ruins, key=lambda r: -r[0])[:6]: print("   ruim: depois %.1f antes %.1f centro %s resto %.1f mm andou %.1f mm" % (r[0], r[1], np.round(r[2], 3), r[3] * 1000, r[4] * 1000))
