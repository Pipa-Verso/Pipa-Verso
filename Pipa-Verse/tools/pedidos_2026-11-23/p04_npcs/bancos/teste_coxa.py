# -*- coding: utf-8 -*-
# P04: adulto alcança o chão no banco se a coxa descer por cima da borda (sem entrar)? Busca frente × inclinação da coxa.
import sys, math, numpy as np
sys.path.insert(0, "."); import prova_assentos as A, prova_bancos as PB
def caps_incl(coxa, canela, pe, torn, incl, assento_rel, baixo=0.10):
    caps, yq = A.capsulas(coxa, canela, pe, torn, baixo, assento_rel)
    out = []
    for i, (p0, p1, r) in enumerate(caps):
        if i in (0, 2):   # coxas: desce incl° em volta do quadril
            d = p1 - p0; ang = math.radians(incl); d2 = np.array([d[0], -abs(d[2]) * math.sin(ang), abs(d[2]) * math.cos(ang)]); p1n = p0 + d2
            out.append((p0, p1n, r)); joelho = p1n
        elif i in (1, 3): out.append((joelho, joelho - np.array([0, canela, 0]), r))
        else: out.append((p0, p1, r))
    return (out, yq), joelho
lg = A.lugares()
for nome in ("Banco_026", "Banco_passeio_013", "Banco_bosque_01", "Banco_alameda_15"):
    L = [x for x in lg if x["nome"] == nome][0]; mb = A.malha_banco(nome); g = PB.Grade(*mb)
    for cn, (coxa, canela, pe, torn) in A.CORPOS.items():
        melhor = None
        for incl in range(0, 26, 2):
            c, j = caps_incl(coxa, canela, pe, torn, incl, L["topo"] - L["base"])
            r = A.busca(lambda w: g.dentro(w), lambda w: g.topo_abaixo(w, 0.30), c, L["borda"], L["F"], L["topo"], L["base"])
            if r["dentro"] != 0: continue
            jy = j[1] + r["subida"]; sp = A.pes(coxa, canela, pe, torn, jy, 0.0)
            if melhor is None or sp[0] < melhor[1][0]: melhor = (incl, sp, r)
            if sp[0] <= 0.008: break
        if melhor: incl, sp, r = melhor; print(f"{nome} {cn}: coxa desce {incl}° frente {r['frente']*100:.0f} cm subida {r['subida']*100:.1f} cm -> pé {'NO CHÃO' if sp[0] <= 0.008 else 'pendurado'} sobra {sp[0]*1000:.0f} mm ponta {sp[2]:.0f}° joelho {180-(90-incl)-sp[1]:.0f}°")
        else: print(nome, cn, "sem solução")
