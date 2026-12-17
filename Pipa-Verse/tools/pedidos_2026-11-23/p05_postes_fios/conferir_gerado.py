# P05 (24/11 21:20) — conferência PELO DISCO dos derivados (Gerado/) depois de uma geração, sem Unity. Saída: medidas/conferir_gerado.txt
#  P03: todo pedaço Gerado/PisosCelula/*Preenchimento_frestas* com as submalhas 15, 29 e 31 (material de banco) VAZIAS (0 índices)
#  P02: (a) pedaços do terreno Chao_grama_cidade_subestacao das células 12..13 × 1..2 sem nenhum triângulo com o centro dentro do
#       furo do bowl (x 648,3..665,7 / z 99,5..112,5, p02_aplicar.cs); (b) Perto_13_1 usa a malha Pista_skate (Skate_deck religado)
#  P05: no núcleo Gerado/Cidade/ReeloCity.unity uma lâmpada (DadosSetoresCidade.lampadas) a ≤ 1,5 m (horizontal) de cada um dos 7 postes
import glob, re, sys, json, os
sys.path.insert(0, "../p02_pista_concreto"); from ler_malha import ler as ler_malha
U = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/"; G = U + "Gerado/"; out = []; falhas = 0
def ok(c, s):
    global falhas; falhas += 0 if c else 1; out.append(("OK    " if c else "FALHA ") + s)
# P03
ruins = []; n = 0
for f in glob.glob(G + "PisosCelula/*Preenchimento_frestas*.asset"):
    t = open(f, encoding="utf-8", errors="replace").read(); sub = re.findall(r"indexCount: (\d+)", t.split("m_Shapes:")[0]); n += 1
    ic = [int(x) for x in sub]; cheias = [k for k in (15, 29, 31) if k < len(ic) and ic[k] > 0]
    if cheias: ruins.append((os.path.basename(f), cheias))
ok(n > 0 and not ruins, f"P03 frestas: {n} pedaços, {len(ruins)} com triângulo de banco (submalhas 15/29/31) {ruins[:3]}")
# P02 (a): área do furo ainda coberta pelo terreno (grade de 25 cm dentro do retângulo, ponto dentro de triângulo em XZ, margem 2 cm)
import numpy as np
def cobertos(arquivos):
    gx, gz = np.meshgrid(np.arange(648.32, 665.69, 0.25), np.arange(99.52, 112.49, 0.25)); P = np.c_[gx.ravel(), gz.ravel()]; cob = np.zeros(len(P), bool)
    for f in arquivos:
        _, pos, tris, _, _ = ler_malha(f); V = np.array(pos)[:, [0, 2]]; T = np.array(tris)
        A, B, C = V[T[:, 0]], V[T[:, 1]], V[T[:, 2]]
        m = (np.maximum(np.maximum(A, B), C) >= [648.3, 99.5]).all(1) & (np.minimum(np.minimum(A, B), C) <= [665.7, 112.5]).all(1)
        for a, b, c in zip(A[m], B[m], C[m]):
            def lado(p, q): return (q[0] - p[0]) * (P[:, 1] - p[1]) - (q[1] - p[1]) * (P[:, 0] - p[0])
            d1, d2, d3 = lado(a, b), lado(b, c), lado(c, a); cob |= ((d1 >= 0) & (d2 >= 0) & (d3 >= 0)) | ((d1 <= 0) & (d2 <= 0) & (d3 <= 0))
    return cob.sum() * 0.0625
pecas = glob.glob(G + "PisosCelula/*Chao_grama_cidade_subestacao_1[23]_[12]_*.asset"); m = len(pecas); area = cobertos(pecas)
ok(m == 4 and area == 0, f"P02 furo do bowl: {m} pedaços do terreno nas células 12..13×1..2, área do furo (226,2 m²) ainda coberta: {area:.2f} m²")
# P02 (b)
gp = [l.split()[1] for l in open(U + "Cenario/ReeloCity/Malhas/Pista_skate.asset.meta") if l.startswith("guid:")][0]
ok(gp in open(G + "Cidade/Setores/Perto_13_1.unity", encoding="utf-8", errors="replace").read(), f"P02 Skate_deck: Perto_13_1 usa a malha Pista_skate ({gp[:8]})")
# P05 lâmpadas
nuc = open(G + "Cidade/ReeloCity.unity", encoding="utf-8", errors="replace").read()
bloco = nuc[nuc.find("lampadas:"):]; bloco = bloco[:bloco.find("\n    lugares:")] if "\n    lugares:" in bloco else bloco[:2000000]
L = [(float(x), float(z)) for x, y, z in re.findall(r"p: \{x: ([-\d.e]+), y: ([-\d.e]+), z: ([-\d.e]+)\}", bloco)]
for r in json.load(open("luz7.json")):
    px, _, pz = r["para"]; d = min(((x - px) ** 2 + (z - pz) ** 2) ** 0.5 for x, z in L) if L else 9e9
    ok(d <= 1.5, f"P05 lâmpada do {r['poste']} ({px:.1f}, {pz:.1f}): mais perto a {d:.2f} m (de {len(L)} lâmpadas no núcleo)")
out.append(f"{falhas} falha(s)"); open("medidas/conferir_gerado.txt", "w", encoding="utf-8").write("\n".join(out) + "\n"); print("\n".join(out)); sys.exit(1 if falhas else 0)
