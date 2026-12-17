# -*- coding: utf-8 -*-
# i05 (29/11/2026) — conta, só com dados (sem Unity), LEVE (< 100 MB):
#  1) folga entre o eixo da faixa externa e a guia, por tipo de via (tools/malha/unity/trafego_rede.json, 77 kB) — se nenhuma via
#     tem 1,70 + largura do carro + vão da guia, não existe vaga no asfalto fora da rota do trânsito nas vias normais
#  2) as vagas que o VagasEstacionados escolheu (logs já existentes em tools/, lidos LINHA A LINHA) e a altura delas (+0,1..0,2 = calçada)
# 30/11: a versão anterior unia os triângulos do malha.json com shapely e passou de 15 GB (derrubou a memória). Esta não lê malha.json
# nem cena nenhuma. Recusa se tools/.PARAR_MEMORIA existir.
import json, os, re, sys, math
RAIZ = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
if os.path.exists(os.path.join(RAIZ, "tools", ".PARAR_MEMORIA")): print("RECUSADO: tools/.PARAR_MEMORIA existe"); sys.exit(4)
V = json.load(open(os.path.join(RAIZ, "tools/malha/unity/trafego_rede.json"), encoding="utf-8"))
FOLGA, LARG_CARRO, VAO_GUIA = 1.70, 1.90, 0.35
print("== 1) eixo da faixa externa -> guia, por tipo de via (FAIXA 3,5 m de tools/malha/rede_trafego.py)")
tot = {}
for v in V["vias"]:
    L = sum(math.dist(a, b) for a, b in zip(v["pts"], v["pts"][1:]))
    off = (v["canteiro"] / 2 + 1.75 + (v["faixas"] - 1) * 3.5) if v["canteiro"] > 0 else (0 if v["mao_unica"] else 1.75 + (v["faixas"] - 1) * 3.5)
    k = (v["classe"], v["larg"], round(v["larg"] / 2 - off, 2)); tot[k] = tot.get(k, 0) + L
for k, L in sorted(tot.items()): print("   %-10s largura %5.1f m: eixo da faixa externa -> guia = %.2f m  (%.0f m de via)" % (k[0], k[1], k[2], L))
prec = FOLGA + LARG_CARRO + VAO_GUIA
cabe = [k for k in tot if k[2] >= prec]
print("   carro parado no asfalto fora da rota precisa de %.2f + %.2f + %.2f = %.2f m -> vias onde cabe: %d de %d tipos" % (FOLGA, LARG_CARRO, VAO_GUIA, prec, len(cabe), len(tot)))
print("== 2) vagas escolhidas pelo VagasEstacionados (linhas '[Estacionados] ... foi para a vaga' dos logs em tools/)")
rx = re.compile(r"(carro_\w+) \((\w+)\) foi para a vaga: \(([-\d.]+), ([-\d.]+), ([-\d.]+)\) → \(([-\d.]+), ([-\d.]+), ([-\d.]+)\)")
vis = {}
for d_, _, fs in os.walk(os.path.join(RAIZ, "tools")):
    if "i05_carros_calcada" in d_ or ".git" in d_: continue
    for f in fs:
        if not (f.endswith(".log") or f.endswith(".txt")): continue
        try:
            with open(os.path.join(d_, f), encoding="utf-8", errors="ignore") as h:
                for ln in h:                                  # linha a linha: nunca o arquivo inteiro na memória
                    if "foi para a vaga" not in ln: continue
                    m = rx.search(ln)
                    if m: vis[(m.group(1), m.group(2), m.group(6), m.group(8))] = (float(m.group(4)), float(m.group(7)))
        except OSError: pass
cal = sum(1 for y0, y1 in vis.values() if y1 - y0 >= 0.06)
print("   %d vagas distintas; subiram a guia (y +0,1..+0,2 m = CALÇADA): %d; na altura do asfalto: %d" % (len(vis), cal, len(vis) - cal))
for k in sorted(vis):
    if k[0].startswith("carro_Praca"): print("   %s (%s) -> (%s, %.1f, %s)" % (k[0], k[1], k[2], vis[k][1], k[3]))
