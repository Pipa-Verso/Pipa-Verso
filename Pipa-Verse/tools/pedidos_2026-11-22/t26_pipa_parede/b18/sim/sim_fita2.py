# -*- coding: utf-8 -*-
# Poses paradas da fita com a pele real: (1) w1_M-45 reconstituído — fita esticada no patamar, ossos c00_03..06 "deitados" na face
# errada (normal de lado, de uma pedra vizinha): a fita fica de pé na borda e a borda entra no topo; (2) poses ao acaso.
# ANTES = rotação do código atual; DEPOIS = Aplicar do patch (rotação -> AmostrasCadeia com os pesos -> rotação ... até parar).
import sys, numpy as np
sys.dont_write_bytecode = True; sys.argv = sys.argv[:1]
import sim_fita as S
from geo import *
amE, dono = S.medir_amostras(200)
CHAO = ((-BIG, -BIG, -BIG), (BIG, 0, BIG)); cena = Cena([CHAO])
base = S.Fita(cena, False); base.p = S.reta((0.85, 0, -0.52))(); base.prev = base.p.copy(); base.ok = base.p.copy()
for q in range(150): base.quadro(1 / 60.)
print("fita assentada no patamar (código atual): pior %.2f mm; altura dos ossos c00_03..06: %s m; raio de colisão deles: %s m" % (base.medir()[0], np.round(base.p[3:7, 1], 3), np.round(S.RCK[3:7], 3)))
def provar(nome, p, cn, cena=cena):
    f = S.Fita(cena, False); f.p = p.copy(); f.prev = p.copy(); f.ok = p.copy(); f.cn = cn.copy(); f.perto = True; f.rotacoes(); a = f.medir()
    g = S.Fita(cena, True, amE); g.p = p.copy(); g.prev = p.copy(); g.ok = p.copy(); g.cn = cn.copy(); g.perto = True; g.aplicar(); d = g.medir()
    sub = np.linalg.norm(g.p - p, axis=1).max() * 1000
    if nome: print("%-44s ANTES %6.1f mm (%4d vértices > 1 mm, osso c00_%02d) | DEPOIS %5.2f mm, %d vértices > 1 mm, fundo %.2f mm; osso que mais andou %.0f mm, voltas %d" % (nome, a[0], a[1], a[3], d[0], d[1], d[2] if d[0] > 0 else 0, sub, g.voltas))
    return a, d, g
lado = np.cross(base.p[5] - base.p[4], [0, 1., 0]); lado /= np.linalg.norm(lado)
cn = base.cn.copy(); cn[3:7] = lado
provar("w1_M-45 reconstituído (c00_03..06 de pé) [log: 42 mm]", base.p, cn)
cn = base.cn.copy(); cn[15:20] = lado
pw = base.p.copy()
provar("fita de pé no meio (c00_15..19)", pw, cn)
rng = np.random.default_rng(3); pa = pd = 0; n = 0; nd = 0; vm = 0
for i in range(60):
    cn = base.cn.copy(); p = base.p.copy()
    for k in rng.choice(np.arange(2, S.NB), size=rng.integers(2, 10), replace=False):
        v = rng.normal(size=3); cn[k] = v / np.linalg.norm(v)
    p[1:, 1] = np.maximum(0.045, p[1:, 1] - rng.uniform(0, 0.08, size=S.NB - 1))      # ossos mais baixos (o Solida garante o centro fora)
    a, d, g = provar(None, p, cn); n += a[0] > 1; pa = max(pa, a[0]); pd = max(pd, d[0]); nd += d[0] > 1; vm = max(vm, g.voltas)
print("60 poses ao acaso no patamar (ossos rolados e abaixados): %d com a fita dentro, ANTES até %.0f mm | DEPOIS até %.2f mm (%d poses > 1 mm), voltas máx %d" % (n, pa, pd, nd, vm))
# quina: patamar + parede de lado + degrau na frente
cena2 = Cena([CHAO, ((-BIG, -BIG, -BIG), (base.p[:, 0].min() - 0.05, BIG, BIG)), ((-BIG, -BIG, base.p[10, 2]), (BIG, 0.12, BIG))])
pa = pd = 0; n = 0; nd = 0
for i in range(40):
    cn = base.cn.copy(); p = base.p.copy(); p[:, 0] -= 0; 
    for k in rng.choice(np.arange(2, S.NB), size=rng.integers(2, 10), replace=False):
        v = rng.normal(size=3); cn[k] = v / np.linalg.norm(v)
    p[1:, 1] = np.maximum(0.045, p[1:, 1] - rng.uniform(0, 0.08, size=S.NB - 1)); p[10:, 1] += 0.17
    if any(cena2.checksphere(p[k], 0.04) for k in range(1, S.NB)): continue
    a, d, g = provar(None, p, cn, cena2); n += a[0] > 1; pa = max(pa, a[0]); pd = max(pd, d[0]); nd += d[0] > 1
print("poses ao acaso com parede de lado + degrau de 12 cm: %d com a fita dentro, ANTES até %.0f mm | DEPOIS até %.2f mm (%d poses > 1 mm)" % (n, pa, pd, nd))
