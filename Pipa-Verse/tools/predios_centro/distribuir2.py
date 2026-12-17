# [19/10/2026] 2ª passada: coloca os modelos grandes que ficaram "sem_lugar" em distribuicao.json no espaço dos lotes
# antigos que ficam + terreno livre das quadras do Centro. Tudo offline (python -I), nada no Unity/Blender.
# Regras: escala real; giro múltiplo de 90°; pegada fora de asfalto/calçada/canteiro/praça (folga 0,5 m); folga 1 m de
# protegidos, 12 torres com elevador (tools/elevador/faces.json "corpo") e dos 32 já colocados; frente (+Z local) virada
# para a rua mais próxima e a no máximo ~2 m da calçada. Lote cinza tocado sai. Método: raster 0,25 m + tabela de somas.
# Ordem: maiores primeiro (6 = máximo achado em 13 ordens). Saída: distribuicao2.json + DISTRIBUICAO2.png.
import json, os, math, struct
import numpy as np
from PIL import Image, ImageDraw, ImageFont
D = os.path.dirname(os.path.abspath(__file__)); T = os.path.dirname(D)
Q = {x["nome"]: x for x in json.load(open(os.path.join(D, "predios_q.json"), encoding="utf8")) if "Bairro_Centro/" in x["caminho"]}
DIST = json.load(open(os.path.join(D, "distribuicao.json"), encoding="utf8"))
LIMP = json.load(open(os.path.join(D, "limpeza.json"), encoding="utf8"))
FACES = json.load(open(os.path.join(T, "elevador", "faces.json"), encoding="utf8"))
MJ = json.load(open(os.path.join(T, "malha", "unity", "malha_viaria.json"), encoding="utf8"))
FORA = {"158_hotel_guarani_asuncion", "163_commercial_building", "0_free_atlanta_corperate_office_building", "predio_residencial_a_beira-mar"}
JA = {p["modelo"] for p in DIST["plano"]}
CANDS = [n for n in DIST["sem_lugar"] if n not in FORA and n not in JA and n in LIMP and "erro" not in LIMP[n]]

R = 0.25                                                   # m por célula
X0, X1, Z0, Z1 = 195.0, 547.0, 200.0, 542.0                # Centro (_bairros_novos [203,539,208,534]) + margem
NX, NZ = int((X1 - X0) / R), int((Z1 - Z0) / R)
BX0, BX1, BZ0, BZ1 = 203.0, 539.0, 208.0, 534.0            # pegada tem de ficar dentro do bairro
def img(): return Image.new("L", (NX, NZ), 0)
def px(x, z): return ((x - X0) / R, (z - Z0) / R)          # linha = z (crescente), coluna = x
def ret(dr, x0, z0, x1, z1): dr.rectangle([px(x0, z0), px(x1, z1)], fill=1)

# --- ruas (asfalto/calçada/canteiro/ilha/praça), só topo, só triângulos perto do Centro
rua_i = img(); drr = ImageDraw.Draw(rua_i)
fb = open(os.path.join(T, "malha", "unity", "malha_viaria.bin"), "rb")
for nome, m in MJ["malhas"].items():
    if m["mat"] not in ("asfalto", "calcada", "grama_canteiro") or m["topo"] == 0: continue
    fb.seek(m["pos"]); nv, nt, npar = struct.unpack("<iii", fb.read(12))
    V = np.frombuffer(fb.read(nv * 12), np.float32).reshape(-1, 3, 3)[:nt]
    xs, zs = V[:, :, 0], V[:, :, 2]
    ok = (xs.max(1) > X0) & (xs.min(1) < X1) & (zs.max(1) > Z0) & (zs.min(1) < Z1)
    for t in V[ok]:
        drr.polygon([px(t[k, 0], t[k, 2]) for k in range(3)], fill=1, outline=1)
RUA = np.array(rua_i, bool)

def dilata(a, m):
    n = int(math.ceil(m / R)); out = a.copy()
    if n <= 0: return out
    # quadrado (Chebyshev) — conservador
    from scipy.ndimage import maximum_filter
    return maximum_filter(a.astype(np.uint8), size=2 * n + 1).astype(bool)

def pegada_ret(x, z, giro, larg, prof):
    g = int(round(giro)) % 360
    w, p = (larg, prof) if g in (0, 180) else (prof, larg)
    return x - w / 2, z - p / 2, x + w / 2, z + p / 2

# --- obstáculos com folga 1 m: protegidos, torres, 32 já colocados
obs_i = img(); dro = ImageDraw.Draw(obs_i)
for n in DIST["protegidos"]:
    q = Q[n]; ret(dro, q["min"][0] - 1, q["min"][2] - 1, q["max"][0] + 1, q["max"][2] + 1)
for t, f in FACES.items():
    a = f["corpo"]; ret(dro, a[0] - 1, a[1] - 1, a[2] + 1, a[3] + 1)
for p in DIST["plano"]:
    a = pegada_ret(p["x"], p["z"], p["giro"], p["larg"], p["prof"]); ret(dro, a[0] - 1, a[1] - 1, a[2] + 1, a[3] + 1)
OBS = np.array(obs_i, bool)
fb2 = np.ones((NZ, NX), bool); c0, r0 = map(int, px(BX0, BZ0)); c1, r1 = map(int, px(BX1, BZ1)); fb2[r0:r1, c0:c1] = False
BLOQ = dilata(RUA, 0.5) | OBS | fb2

def sat(a):
    s = np.zeros((a.shape[0] + 1, a.shape[1] + 1), np.int32); s[1:, 1:] = a.astype(np.int32).cumsum(0).cumsum(1); return s
def soma(S, r0, c0, r1, c1):          # soma em [r0,r1) x [c0,c1), arrays
    return S[r1, c1] - S[r0, c1] - S[r1, c0] + S[r0, c0]
SR = sat(RUA)
FRENTE_MAX = 2.0 + 0.5                # faixa de busca da calçada à frente (≤ ~2 m de vão)

lotes_cinza = {n: Q[n] for n in DIST["lotes_antigos_que_ficam"]}
colocados = []; tirados = set(); sem = {}

def avalia(n, m):
    SB = sat(BLOQ)
    melhor = None
    for giro in (0, 90, 180, 270):
        w, p = (m["larg"], m["prof"]) if giro in (0, 180) else (m["prof"], m["larg"])
        cw, cp = int(math.ceil(w / R)), int(math.ceil(p / R)); k = int(round(FRENTE_MAX / R))
        if cw + 2 * k >= NX or cp + 2 * k >= NZ: continue
        # cantos (linha r0, coluna c0) válidos com margem k para as faixas laterais
        rr = np.arange(k, NZ - cp - k); cc = np.arange(k, NX - cw - k)
        R0, C0 = np.meshgrid(rr, cc, indexing="ij")
        livre = soma(SB, R0, C0, R0 + cp, C0 + cw) == 0
        if not livre.any(): continue
        # faixas de 2,5 m em cada lado: fração com rua
        fN = soma(SR, R0 + cp, C0, R0 + cp + k, C0 + cw) / (k * cw)     # +z
        fS = soma(SR, R0 - k, C0, R0, C0 + cw) / (k * cw)               # -z
        fL = soma(SR, R0, C0 + cw, R0 + cp, C0 + cw + k) / (k * cp)     # +x
        fO = soma(SR, R0, C0 - k, R0 + cp, C0) / (k * cp)               # -x
        fr = {0: fN, 180: fS, 90: fL, 270: fO}[giro]
        outros = np.maximum.reduce([v for g, v in ((0, fN), (180, fS), (90, fL), (270, fO)) if g != giro])
        ok = livre & (fr >= 0.25) & (fr >= outros - 1e-6)
        if not ok.any(): continue
        # vão até a calçada: primeira linha com rua à frente (aprox. pela fração: maior fração = mais rente)
        idx = np.argwhere(ok)
        fv = fr[ok]; sel = idx[fv >= fv.max() - 0.08]
        if len(sel) > 1500: sel = sel[np.linspace(0, len(sel) - 1, 1500).astype(int)]
        for (i, j) in sel:
            r0, c0 = R0[i, j], C0[i, j]
            x0, z0 = X0 + c0 * R, Z0 + r0 * R; x1, z1 = x0 + w, z0 + p
            toc = [ln for ln, q in lotes_cinza.items() if ln not in tirados and
                   min(x1, q["max"][0]) - max(x0, q["min"][0]) > 0.3 and min(z1, q["max"][2]) - max(z0, q["min"][2]) > 0.3]
            area_toc = sum((q["max"][0] - q["min"][0]) * (q["max"][2] - q["min"][2]) for q in (lotes_cinza[t] for t in toc))
            cob = sum(max(0, min(x1, q["max"][0]) - max(x0, q["min"][0])) * max(0, min(z1, q["max"][2]) - max(z0, q["min"][2])) for q in (lotes_cinza[t] for t in toc))
            sobra = area_toc - cob                                  # pedaço de lote cinza que vira terreno vazio
            nota = sobra - 200 * fr[i, j]                           # rente à calçada pesa
            if melhor is None or nota < melhor[0]:
                melhor = (nota, giro, (x0 + x1) / 2, (z0 + z1) / 2, toc, float(fr[i, j]), (x0, z0, x1, z1), sobra)
    return melhor

def motivo(m, n=None):
    if n in CABIA: return "só cabia (com frente rente à rua) nos mesmos espaços já ocupados por outro novo desta passada"
    for giro in (0, 90):
        w, p = (m["larg"], m["prof"]) if giro == 0 else (m["prof"], m["larg"])
        cw, cp = int(math.ceil(w / R)), int(math.ceil(p / R)); SB = sat(BLOQ)
        rr = np.arange(0, NZ - cp); cc = np.arange(0, NX - cw); R0, C0 = np.meshgrid(rr, cc, indexing="ij")
        if (soma(SB, R0, C0, R0 + cp, C0 + cw) == 0).any(): return "cabe em terreno livre, mas sem frente rente à rua"
    return "não cabe em nenhum espaço livre do Centro, nem tirando lotes cinza (pegada %.0f x %.0f m)" % (m["larg"], m["prof"])

ordem = sorted(CANDS, key=lambda n: -LIMP[n]["larg"] * LIMP[n]["prof"])   # maiores primeiro: testado contra 12 ordens aleatórias, máx. = 6 em todas; esta dá a maior área
CABIA = {n for n in ordem if avalia(n, LIMP[n]) is not None}
for n in ordem:
    m = LIMP[n]; b = avalia(n, m)
    if b is None: sem[n] = motivo(m, n); continue
    nota, giro, cx, cz, toc, fr, (x0, z0, x1, z1), sobra = b
    tirados.update(toc)
    y = min(lotes_cinza[t]["min"][1] for t in toc) if toc else 0.1
    colocados.append({"modelo": n, "x": round(cx, 2), "z": round(cz, 2), "giro": float(giro), "lotes": toc,
                      "larg": m["larg"], "prof": m["prof"], "alt": m["alt"], "sobra_m2": round(sobra, 1), "y": round(y, 3),
                      "frente_rua": round(fr, 2)})
    c0, r0 = int((x0 - 1 - X0) / R), int((z0 - 1 - Z0) / R); c1, r1 = int(math.ceil((x1 + 1 - X0) / R)), int(math.ceil((z1 + 1 - Z0) / R))
    BLOQ[max(r0, 0):r1, max(c0, 0):c1] = True
    print("OK", n, giro, round(cx, 1), round(cz, 1), toc)

ficam = [n for n in lotes_cinza if n not in tirados]
json.dump({"plano": colocados, "sem_lugar": sem, "lotes_tirados": sorted(tirados), "lotes_antigos_que_ficam": ficam,
           "protegidos": DIST["protegidos"]}, open(os.path.join(D, "distribuicao2.json"), "w", encoding="utf8"), ensure_ascii=False, indent=1)
print(f"colocados {len(colocados)}/{len(CANDS)}; sem lugar {len(sem)}; lotes cinza saem {len(tirados)}, ficam {len(ficam)}")
for n, v in sem.items(): print("  SEM", n, "-", v)

# --- planta
E = 3; W, H = int((BX1 - BX0 + 20) * E), int((BZ1 - BZ0 + 20) * E); ox, oz = BX0 - 10, BZ0 - 10
im = Image.new("RGB", (W, H), "white"); dr = ImageDraw.Draw(im)
P = lambda x, z: ((x - ox) * E, (BZ1 + 10 - z) * E)
sub = RUA[::2, ::2]
rz, rc = np.nonzero(sub)
for r, c in zip(rz, rc):
    x, z = X0 + c * 2 * R, Z0 + r * 2 * R
    if ox <= x <= BX1 + 10 and oz <= z <= BZ1 + 10:
        a = P(x, z + 2 * R); dr.rectangle([a, (a[0] + 2 * R * E, a[1] + 2 * R * E)], fill=(70, 70, 70))
def caixa(a, cor, borda): dr.rectangle([P(a[0], a[3]), P(a[2], a[1])], fill=cor, outline=borda)
for n in ficam: q = Q[n]; caixa((q["min"][0], q["min"][2], q["max"][0], q["max"][2]), (185, 185, 185), (120, 120, 120))
for n in DIST["protegidos"]: q = Q[n]; caixa((q["min"][0], q["min"][2], q["max"][0], q["max"][2]), (255, 170, 200), (180, 60, 110))
for t, f in FACES.items(): caixa(f["corpo"], (255, 220, 120), (160, 110, 0))
fo = ImageFont.truetype("arial.ttf", 12)
def predio(p, cor, borda):
    a = pegada_ret(p["x"], p["z"], p["giro"], p["larg"], p["prof"]); caixa(a, cor, borda)
    fx, fz = math.sin(math.radians(p["giro"])), math.cos(math.radians(p["giro"]))
    s = (p["prof"] if int(p["giro"]) % 180 == 0 else p["prof"]) / 2
    dr.line([P(p["x"], p["z"]), P(p["x"] + fx * s, p["z"] + fz * s)], fill=(200, 0, 0), width=3)
    c = P(p["x"], p["z"]); dr.text((c[0] - 10, c[1] - 6), p["modelo"].split("_")[0], fill="black", font=fo)
for p in DIST["plano"]: predio(p, (170, 210, 245), (40, 90, 160))
for p in colocados: predio(p, (110, 210, 110), (0, 110, 0))
for t, f in FACES.items(): c = P((f["corpo"][0] + f["corpo"][2]) / 2, (f["corpo"][1] + f["corpo"][3]) / 2); dr.text((c[0] - 8, c[1] - 6), t, fill=(120, 70, 0), font=fo)
dr.text((8, 8), "Centro - 2a passada: verde = novos (%d), azul = 32 ja colocados, rosa = protegidos, amarelo = torres c/ elevador, cinza = lotes que ficam (%d), seta vermelha = frente" % (len(colocados), len(ficam)), fill="black", font=fo)
im.save(os.path.join(D, "DISTRIBUICAO2.png"))
