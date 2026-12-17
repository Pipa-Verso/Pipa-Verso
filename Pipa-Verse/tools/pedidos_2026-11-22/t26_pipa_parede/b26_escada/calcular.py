# -*- coding: utf-8 -*-
# T26 b26_escada: CONTA (fora do Unity) de onde fica a cápsula do jogador nas escadas de agarrar, pela MESMA geometria do
# EscadasMao.cs (:143 origem0, :185-189 Aplicar, :215 Terminar, :223 Soltar) e pelos quadris gravados nas poses aprovadas
# (Resources/pose_escada_mao_*.json, campo "quadril"). Reproduz a medida do b21 (5 pontos do eixo - raio) e a medida certa
# (segmento do eixo x caixa - raio) contra a caixa do b20 e contra as caixas candidatas do b26.   python calcular.py
import json, math, os, io, sys
RAIZ = r"D:\Pipa Verse\Pipa-Verse"; RES = os.path.join(RAIZ, r"PipaVerse-Unity63\Assets\PipaVerse\Resources"); AQUI = os.path.dirname(os.path.abspath(__file__))
RAIO, MEIA_ALTURA = 0.32, float(sys.argv[1]) if len(sys.argv) > 1 else 0.58
CENTRO = MEIA_ALTURA + RAIO; ALTURA = 2 * CENTRO; MEIO = max(0.0, ALTURA / 2 - RAIO)
DL, QUADRIL_EM_PE, SOBE = 0.34, 0.745, 0.5
SAI = []
def L(s=""):
    print(s); SAI.append(s)
def quadril(nome):
    d = json.load(io.open(os.path.join(RES, nome + ".json"), encoding="utf-8")); q = d["quadril"]
    return [(q[i], q[i + 1], q[i + 2]) for i in range(0, len(q), 3)]
CL = {k: quadril("pose_escada_mao_" + k) for k in ("subir", "subir_rapido", "sair_topo", "descer", "entrar_topo")}
ESC = {e["id"]: e for e in json.load(io.open(os.path.join(RES, "escadas_mao.json"), encoding="utf-8"))["escadas"]}
def preparar(e):
    m1 = e["degraus"] if e["degraus"] % 2 == 0 else e["degraus"] - 1
    while m1 > 6 and e["topo"] - e["passo"] * m1 < e["chao"] + 0.12: m1 -= 2
    return (m1 - 6) // 2, e["topo"] - e["passo"] * m1 - e["passo"]   # ciclosAteSair, origem0.y
def trajeto(e):
    """Amostras (fase, lateral x, distância do eixo à parede d [>0 = fora, na rua], y dos pés)."""
    ciclos, oy = preparar(e); a = []
    a.append(("teleporte ao pé (teste)", 0.0, 0.55, e["chao"] + 0.03))
    for c in sorted(set((0, max(0, ciclos - 1)))) if ciclos > 0 else []:   # 1º e último ciclo: os do meio repetem a mesma folga (eixo sempre a 0,52 m; caixa contínua)
        for k in ("subir", "subir_rapido"):
            for h in CL[k]: a.append(("subindo" if k == "subir" else "subindo (Shift)", h[0], e["afasta"] + DL - h[2], oy + SOBE * c + h[1] - QUADRIL_EM_PE))
        for h in CL["descer"]: a.append(("descendo", h[0], e["afasta"] + DL - h[2], oy + SOBE * c + h[1] - QUADRIL_EM_PE))
    for k, f in (("sair_topo", "saindo no topo"), ("entrar_topo", "entrando pelo topo")):
        for h in CL[k]: a.append((f, h[0], e["afasta"] + DL - h[2], oy + SOBE * ciclos + h[1] - QUADRIL_EM_PE))
    h = CL["sair_topo"][-1]; a.append(("em pé na laje (Terminar)", h[0], e["afasta"] + DL - h[2], e["topo"] + 0.02))
    a.append(("teleporte ao vão do topo (teste)", 0.0, -0.40, e["topo"] + 0.02))
    h = CL["subir"][0]; a.append(("solto no chão (Soltar)", 0.0, e["afasta"] + DL - (h[2] - 0.25), e["chao"] + 0.02))
    return a
def d_ponto(px, pd, py, cx):
    x0, x1, d0, d1, y0, y1 = cx
    return math.sqrt(max(x0 - px, 0, px - x1) ** 2 + max(d0 - pd, 0, pd - d1) ** 2 + max(y0 - py, 0, py - y1) ** 2)
def d_teste(x, d, y, cx):   # b21/t26_escada_subida.cs:72-80: 5 pontos do eixo, ClosestPoint, menos o raio
    return min(d_ponto(x, d, y + CENTRO + MEIO * i * 0.5, cx) for i in range(-2, 3)) - RAIO
def d_real(x, d, y, cx):    # segmento do eixo (pés + raio … pés + altura - raio) x caixa, menos o raio
    x0, x1, d0, d1, y0, y1 = cx; a, b = y + RAIO, y + ALTURA - RAIO
    dv = max(y0 - b, 0, a - y1)
    return math.sqrt(max(x0 - x, 0, x - x1) ** 2 + max(d0 - d, 0, d - d1) ** 2 + dv ** 2) - RAIO
def caixas(e, fundo, y_de, y_ate, meia=0.025):
    return [(s * e["meia_largura"] - meia, s * e["meia_largura"] + meia, 0.0, fundo, y_de, y_ate) for s in (-1, 1)]
L("CÁPSULA (Jogador.cs:46-48, :537-539): raio %.3f, altura %.3f, centro (0; %.3f; 0); eixo de pés+%.3f a pés+%.3f" % (RAIO, ALTURA, CENTRO, RAIO, ALTURA - RAIO))
for k, v in CL.items():
    L("pose %-13s %3d quadros | quadril x %+.3f…%+.3f | y %.3f…%.3f | z(frente) %+.3f…%+.3f -> eixo a %.3f…%.3f m da parede (afasta 0,18)" % (
        k, len(v), min(h[0] for h in v), max(h[0] for h in v), min(h[1] for h in v), max(h[1] for h in v), min(h[2] for h in v), max(h[2] for h in v),
        0.52 - max(h[2] for h in v), 0.52 - min(h[2] for h in v)))
def pior(e, cxs, f):
    m = None
    for (fase, x, d, y) in trajeto(e):
        v = min(f(x, d, y, c) for c in cxs)
        if m is None or v < m[0]: m = (v, fase, x, d, y)
    return m
def por_fase(e, cxs, f):
    r = {}
    for (fase, x, d, y) in trajeto(e):
        v = min(f(x, d, y, c) for c in cxs)
        if fase not in r or v < r[fase][0]: r[fase] = (v, x, d, y)
    return r
for i in (4027, 4086):
    e = ESC[i]; c, oy = preparar(e)
    L(""); L("ESCADA %d: chão %.3f, laje %.3f, degraus %d, ciclos até sair %d, origem0.y %.3f" % (i, e["chao"], e["topo"], e["degraus"], c, oy))
    b20 = caixas(e, e["afasta"] - 0.025, e["chao"] + 0.25, e["topo"] - 0.05)
    L("  caixa do b20 (fundo 0…0,155; chão+0,25 … laje-0,05), menor valor por fase:   [medida do b21 | medida certa]")
    t, r = por_fase(e, b20, d_teste), por_fase(e, b20, d_real)
    for fase in t: L("    %-34s b21 %+.3f (x %+.3f, parede %+.3f, pés y %.3f) | certa %+.3f" % (fase, t[fase][0], t[fase][1], t[fase][2], t[fase][3], r[fase][0]))
def fino(v, sub=10):   # o jogo interpola o quadril entre quadros (PoseCalculadaGenies.QuadrilEm): 10 passos por quadro
    r = []
    for a, b in zip(v, v[1:]):
        for k in range(sub): r.append(tuple(a[j] + (b[j] - a[j]) * k / sub for j in range(3)))
    return r + [v[-1]]
CL = {k: fino(v) for k, v in CL.items()}
L(""); L("CANDIDATAS b26 (medida certa; quadril interpolado 10x entre quadros; pior caso nas %d escadas do plano):" % len(ESC))
UNICAS = {}
for _e in ESC.values(): UNICAS.setdefault((round(_e['topo'] - _e['chao'], 3), _e['degraus'], _e['passo'], _e['afasta'], _e['meia_largura']), _e)
def pior_todas(fundo, abaixo):   # uma escada de cada geometria (altura, degraus, passo, afasta, meia largura): as iguais repetem a conta
    m = None
    for e in UNICAS.values():
        if preparar(e)[0] < 0 or e["topo"] - abaixo - e["chao"] - 0.25 < 0.3: continue
        v = pior(e, caixas(e, fundo, e["chao"] + 0.25, e["topo"] - abaixo), d_real)
        if m is None or v[0] < m[0]: m = v + (e["id"],)
    return m
for fundo in (0.155, 0.10, 0.06):
    for ab in (0.05, 0.30, 0.40, 0.45, 0.50, 0.55, 0.60, 0.70):
        m = pior_todas(fundo, ab)
        L("  fundo 0…%.3f, topo da caixa = laje-%.2f: folga mínima %+.3f m (%s; escada %d; x %+.3f, parede %+.3f, pés a laje%+.3f) %s" % (fundo, ab, m[0], m[1], m[5], m[2], m[3], m[4] - ESC[m[5]]["topo"], "OK >= 0,02" if m[0] >= 0.02 else "NÃO"))
L(""); L("MENOR RECUO DO TOPO com folga >= 0,02 m (fundo 0…0,155), de 1 em 1 cm:")
esc = None
for k in range(30, 61):
    m = pior_todas(0.155, k / 100.0)
    if m[0] >= 0.02: esc = k / 100.0; L("  laje-%.2f: folga %+.3f m (%s, escada %d)" % (esc, m[0], m[1], m[5])); break
ESCOLHA = 0.60
m = pior_todas(0.155, ESCOLHA); L("ESCOLHIDO: topo da caixa = laje-%.2f (folga %+.3f m, %s) — 5 cm de sobra sobre o menor recuo que passa, porque a pose é conta e não medida no Play" % (ESCOLHA, m[0], m[1]) if esc is not None else "NENHUM recuo passa")
L(""); L("O QUE A CAIXA ESCOLHIDA COBRE (mãos-francesas do gerador, tools/escadas_mao_blender.py:80-83: chão+0,35 + k*1,5 e laje-0,12; chapa ±0,035):")
tot = cob = 0; so_topo = 0; pior_n = 0
for e in ESC.values():
    hs = [e["chao"] + 0.35 + k * 1.5 for k in range(int((e["topo"] - e["chao"] - 0.6) / 1.5) + 1)] + [e["topo"] - 0.12]
    c = [y for y in hs if e["chao"] + 0.25 <= y - 0.035 and y + 0.035 <= e["topo"] - ESCOLHA]
    tot += len(hs); cob += len(c); fora = len(hs) - len(c); pior_n = max(pior_n, fora); so_topo += 1 if fora == 1 else 0
L("  %d escadas do plano: %d mãos-francesas por lateral, %d cobertas inteiras, %d FORA (a de laje-0,12 em todas; pior escada %d fora; escadas só com a do topo fora: %d)" % (len(ESC), tot, cob, tot - cob, pior_n, so_topo))
e = ESC[4027]; L("  caso medido (4027, rabiola a 4,8 cm da parede, 20,9 cm de lado, altura 6,34): caixa de %.2f a %.2f -> %s" % (e["chao"] + 0.25, e["topo"] - ESCOLHA, "DENTRO" if e["chao"] + 0.25 <= 6.34 <= e["topo"] - ESCOLHA else "FORA"))
L(""); L("O MESMO CORPO x CAIXAS \"lateral\" QUE JÁ EXISTEM HOJE (EscadasMaoImportar.cs:60-68: 0,05 x (laje-chão) x 0,05 em afasta, do chão à laje):")
for i in (4027, 4086):
    e = ESC[i]; lat = [(s * e["meia_largura"] - 0.025, s * e["meia_largura"] + 0.025, e["afasta"] - 0.025, e["afasta"] + 0.025, e["chao"], e["topo"]) for s in (-1, 1)]
    r = por_fase(e, lat, d_real); L("  escada %d: " % i + " | ".join("%s %+.3f" % (f, v[0]) for f, v in r.items()))
io.open(os.path.join(AQUI, "calcular.txt"), "w", encoding="utf-8").write("\n".join(SAI) + "\n")
