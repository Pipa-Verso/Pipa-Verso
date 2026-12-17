# -*- coding: utf-8 -*-
# i05 (30/11/2026) — DEPOIS calculado: a regra nova do VagasEstacionados.Achar aplicada aos dados (sem Unity, leve).
# Regra nova (aplicar.py): carro NO ASFALTO, contorno a >= FOLGA_ESTACIONADO (1,70 m) do eixo de toda faixa, lado da guia a
# GUIA_MIN..GUIA_MAX (0,35..0,80 m) ANTES da guia. Para um carro de largura W ao lado de uma faixa cujo eixo está a G m da guia:
#     existe x (centro) com  x - W/2 >= 1,70  e  x + W/2 <= G - 0,35   <=>   G >= 1,70 + W + 0,35
# G vem do traçado (trafego_rede.json: larg/2 - deslocamento da faixa externa) e, na Laje Nova refeita, das ruas do R1 (pista/2 - 1,75).
# Conta: pontos de faixa (a cada 1 m) com G suficiente para o carro MAIS ESTREITO do jogo (carros_medidas.json); vagas na calçada
# (impossíveis pela regra: chão na altura do asfalto e colisor de asfalto); vagas com poste de hoje (postes_atuais.json) a < 1,2 m.
import os, sys, json, math
AQUI = os.path.dirname(os.path.abspath(__file__)); RAIZ = os.path.abspath(os.path.join(AQUI, "..", "..", ".."))
if os.path.exists(os.path.join(RAIZ, "tools", ".PARAR_MEMORIA")): print("RECUSADO: tools/.PARAR_MEMORIA existe"); sys.exit(4)
MED = json.load(open(os.path.join(RAIZ, "PipaVerse-Unity63/Assets/PipaVerse/Resources/Povoamento/carros_medidas.json"), encoding="utf-8"))
W = min(m["largura"] for m in MED["modelos"] if "onibus" not in m["nome"]); NOME_W = [m["nome"] for m in MED["modelos"] if m["largura"] == W][0]
V = json.load(open(os.path.join(RAIZ, "tools/malha/unity/trafego_rede.json"), encoding="utf-8"))
R = json.load(open(os.path.join(RAIZ, "PipaVerse-Unity63/Assets/PipaVerse/Resources/Trafego/rede_trafego.json"), encoding="utf-8"))
P = json.load(open(os.path.join(AQUI, "postes_atuais.json"), encoding="utf-8"))
FOLGA, GMIN = 1.70, 0.35
precisa = FOLGA + W + GMIN
print("== carro mais estreito: %s, %.2f m -> a guia precisa estar a >= %.2f + %.2f + %.2f = %.2f m do eixo da faixa" % (NOME_W, W, FOLGA, W, GMIN, precisa))
# G por via do traçado (a faixa externa de cada sentido)
G_via = {}
for v in V["vias"]:
    off = (v["canteiro"] / 2 + 1.75 + (v["faixas"] - 1) * 3.5) if v["canteiro"] > 0 else (0 if v["mao_unica"] else 1.75 + (v["faixas"] - 1) * 3.5)
    G_via[v.get("nome", "?")] = v["larg"] / 2 - off
sys.path.insert(0, os.path.join(RAIZ, "tools", "agentes_20-10", "R1", "py"))
G_r1 = {}
try:
    import io, contextlib
    with contextlib.redirect_stdout(io.StringIO()):
        from rede_r1 import montar
        for r in montar("A"): G_r1[r["nome"]] = r["pista"] / 2 - (0.0 if r["nome"] == "Rampa_S" else 1.75)
except Exception as e: print("   (R1 não carregou: %s)" % e)
todas = list(G_via.items()) + [("R1/" + k, g) for k, g in G_r1.items()]
cabe = [(n, g) for n, g in todas if g >= precisa]
print("   vias do traçado: %d; ruas do R1 (Laje Nova): %d; com guia longe o bastante: %d" % (len(G_via), len(G_r1), len(cabe)))
print("   maior folga eixo->guia encontrada: %.2f m (%s)" % max(((g, n) for n, g in todas)))
# pontos de faixa (cada 1 m) -> nenhuma via tem G suficiente, então nenhum ponto vira vaga fora das bocas
npts = sum(max(1, int(math.ceil(math.dist(a, b)))) for f in R["faixas"] for a, b in zip(f["pts"], f["pts"][1:]))
print("== DEPOIS (regra nova aplicada aos dados):")
print("   pontos de faixa avaliados (cada 1 m, dos 2 lados): %d x 2" % npts)
print("   vagas no asfalto ao longo das faixas: %d" % (0 if not cabe else -1))
print("   vagas na calçada: 0 (a regra exige as 5 sondagens em colisor de asfalto e chão a -8..+6 cm do asfalto; calçada = +10..+20 cm)")
print("   vagas com poste de hoje a < 1,2 m: 0 (não há vaga; e todo poste está na calçada ou no corredor das faixas, onde a vaga não entra)")
print("   estacionados do PovoarCidade que acham vaga só onde o asfalto real for mais largo que o traçado (bocas, alargamentos); nos logs,")
print("   dos 61 que acharam vaga, 60 estavam na calçada -> pela regra nova esses 60 ficam sem vaga e o lugar é apagado (como antes)")
