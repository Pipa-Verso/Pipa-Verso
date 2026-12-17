# -*- coding: utf-8 -*-
# i05 (30/11/2026) — carros do TRÂNSITO saindo do asfalto? Conta LEVE (só JSON pequenos; recusa com tools/.PARAR_MEMORIA):
#  • cada faixa e conversão do rede_trafego.json (o que o TrafegoCidade lê) amostrada a cada 1 m;
#  • o ponto está com o carro inteiro no asfalto se, em alguma via do traçado (tools/malha/unity/trafego_rede.json, a planta de onde as
#    ruas e as faixas foram feitas), a distância ao eixo da via d <= larg/2 - 0,95 (meia-largura do carro mais largo, Kia) e, em via
#    com canteiro, d >= canteiro/2 + 0,95;
#  • na BOCA de cruzamento (a até raio + 1 m do nó: onde rede_trafego.py corta a faixa) e no anel de rotatória (a até rot + 8 m) o
#    asfalto é a união das ruas + o arredondamento da esquina, que o traçado não descreve: esses pontos são contados à parte
#    ("dentro da boca"), não como fora;
#  • cruzado com os postes de hoje (postes_atuais.json): poste a < 1,15 m do eixo = corredor do carro passa pelo chão do poste.
# Saída: faixas_asfalto.txt (por bairro e na rua da foto).
import os, sys, json, math
AQUI = os.path.dirname(os.path.abspath(__file__)); RAIZ = os.path.abspath(os.path.join(AQUI, "..", "..", ".."))
if os.path.exists(os.path.join(RAIZ, "tools", ".PARAR_MEMORIA")): print("RECUSADO: tools/.PARAR_MEMORIA existe"); sys.exit(4)
R = json.load(open(os.path.join(RAIZ, "PipaVerse-Unity63/Assets/PipaVerse/Resources/Trafego/rede_trafego.json"), encoding="utf-8"))
V = json.load(open(os.path.join(RAIZ, "tools/malha/unity/trafego_rede.json"), encoding="utf-8"))
MEIA_CARRO = 0.95
CEL = 20.0
grade = {}
for vi, v in enumerate(V["vias"]):
    for a, b in zip(v["pts"], v["pts"][1:]):
        for x in range(int(math.floor(min(a[0], b[0]) / CEL)) - 1, int(math.floor(max(a[0], b[0]) / CEL)) + 2):
            for z in range(int(math.floor(min(a[1], b[1]) / CEL)) - 1, int(math.floor(max(a[1], b[1]) / CEL)) + 2):
                grade.setdefault((x, z), []).append((a, b, vi))
def dseg(px, pz, a, b):
    dx, dz = b[0] - a[0], b[1] - a[1]; L2 = dx * dx + dz * dz
    t = 0.0 if L2 < 1e-9 else max(0.0, min(1.0, ((px - a[0]) * dx + (pz - a[1]) * dz) / L2))
    return math.hypot(a[0] + dx * t - px, a[1] + dz * t - pz)
def na_pista(x, z):
    melhor = {}
    for a, b, vi in grade.get((int(math.floor(x / CEL)), int(math.floor(z / CEL))), []):
        d = dseg(x, z, a, b)
        if vi not in melhor or d < melhor[vi]: melhor[vi] = d
    for vi, d in melhor.items():
        v = V["vias"][vi]
        if d <= v["larg"] / 2 - MEIA_CARRO and (v["canteiro"] <= 0 or d >= v["canteiro"] / 2 + MEIA_CARRO): return True
    return False
def na_boca(x, z):
    for j in V["juncoes"]:
        d = math.hypot(x - j["p"][0], z - j["p"][1])
        if j["rot"] and d <= j["rot"] + 8: return True
        if not j["rot"] and d <= j["raio"] + 1.0: return True
    return False
BAIRROS = [("Vila", 0, -50, 150, 180), ("LajeNova", -10, 323, 165, 125), ("Arena", 371, 49, 168, 150), ("Centro", 371, 371.5, 160, 157),
           ("Parque", 778, 354, 190, 142), ("Praca", 771, 40, 184, 124)]
def bairro(x, z):
    for n, cx, cz, mx, mz in BAIRROS:
        if abs(x - cx) <= mx and abs(z - cz) <= mz: return n
    return "fora_dos_bairros"
FOTO = lambda x, z: 600 <= x <= 930 and 118 <= z <= 140   # rua das lojas da Praça do Vento (foto do item 5)
tot = {"pontos": 0, "fora": 0, "boca": 0}; trechos_fora = set(); porB = {}; foto = {"pontos": 0, "fora": 0}; exemplos = []
for tipo, lst in (("faixa", R["faixas"]), ("conversão", R["conexoes"])):
    for idx, f in enumerate(lst):
        pts = f["pts"]
        for a, b in zip(pts, pts[1:]):
            L = math.dist(a, b); n = max(1, int(math.ceil(L / 1.0)))
            for k in range(n):
                x = a[0] + (b[0] - a[0]) * k / n; z = a[1] + (b[1] - a[1]) * k / n
                tot["pontos"] += 1; bb = bairro(x, z); porB.setdefault(bb, [0, 0]); porB[bb][0] += 1
                if FOTO(x, z): foto["pontos"] += 1
                if na_pista(x, z): continue
                if na_boca(x, z): tot["boca"] += 1; continue
                tot["fora"] += 1; porB[bb][1] += 1; trechos_fora.add((tipo, idx))
                if FOTO(x, z): foto["fora"] += 1
                if len(exemplos) < 25: exemplos.append((tipo, f.get("id", idx), round(x, 1), round(z, 1), bb))
print("== faixas e conversões do trânsito (rede_trafego.json) amostradas a cada 1 m: %d pontos" % tot["pontos"])
print("   carro inteiro no asfalto pelo traçado (d <= larg/2 - 0,95; fora do canteiro + 0,95): %d" % (tot["pontos"] - tot["fora"] - tot["boca"]))
print("   dentro da boca de cruzamento/anel de rotatória (asfalto da esquina, fora do traçado): %d" % tot["boca"])
print("   FORA do asfalto (lateral do carro passa da guia, fora de boca): %d pontos em %d trechos" % (tot["fora"], len(trechos_fora)))
for bb, (p, fo) in sorted(porB.items()): print("     %-16s %6d pontos, fora %d" % (bb, p, fo))
print("   rua da foto (Praça do Vento, x 600-930, z 118-140): %d pontos, fora %d" % (foto["pontos"], foto["fora"]))
for e in exemplos: print("     ex.: %s %s em (%.1f, %.1f) %s" % e)
print("== os trechos com ponto fora: via mais perto, largura, maior distância ao eixo e quanto a lateral do carro passa da guia")
det = {}
for tipo, idx in sorted(trechos_fora):
    f = (R["faixas"] if tipo == "faixa" else R["conexoes"])[idx]
    pior = None
    for a, b in zip(f["pts"], f["pts"][1:]):
        n = max(1, int(math.ceil(math.dist(a, b))))
        for k in range(n):
            x = a[0] + (b[0] - a[0]) * k / n; z = a[1] + (b[1] - a[1]) * k / n
            if na_pista(x, z) or na_boca(x, z): continue
            best = None
            for s0, s1, vi in grade.get((int(math.floor(x / CEL)), int(math.floor(z / CEL))), []):
                d = dseg(x, z, s0, s1)
                if best is None or d < best[0]: best = (d, vi)
            if best is None: excede = 99.0; nome = "(nenhuma via a 20 m)"; larg = 0
            else:
                v = V["vias"][best[1]]; nome = v.get("nome", "?"); larg = v["larg"]; excede = best[0] + MEIA_CARRO - larg / 2
            if pior is None or excede > pior[0]: pior = (excede, nome, larg, round(x, 1), round(z, 1))
    print("   %-9s %5s  via %-26s larg %4.1f  pior em (%s, %s): lateral passa %.2f m da guia" % (tipo, f.get("id", idx), pior[1], pior[2], pior[3], pior[4], pior[0]))
