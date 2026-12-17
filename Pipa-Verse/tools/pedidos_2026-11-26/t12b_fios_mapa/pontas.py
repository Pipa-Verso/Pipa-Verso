# T12b passo 2: pontas (fixações) e malha de mundo de TODOS os cabos (RE, Vila, LN) a partir das cenas Perto geradas em 26/11 03:54
# (setores_rede.pkl do P05 = estado da ReeloCity de md5 9e99cb54…, gravada 03:53). Pontas = vértices extremos (±15 cm) ao longo do
# eixo horizontal principal do cabo. Coordenadas no plano como malha.json: (x, y, z) = (Unity X, Unity Z, Unity Y).
import pickle, re, sys, collections, numpy as np
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p05_postes_fios")
FMT = {0: 4, 1: 2, 2: 1, 3: 1, 4: 2, 5: 2, 6: 1, 7: 1, 8: 2, 9: 2, 10: 4, 11: 4}
def posicoes(caminho):
    "posições do stream 0 de um .asset de malha; passo limitado ao tamanho real do dado (o canal de outro stream não conta)"
    tx = open(caminho, encoding="utf-8").read(); nv = int(re.search(r"m_VertexCount: (\d+)", tx).group(1)); st = 0
    for s_, o_, f_, d_ in re.findall(r"- stream: (\d+)\n\s+offset: (\d+)\n\s+format: (\d+)\n\s+dimension: (\d+)", tx):
        if int(s_) == 0 and int(d_) & 15: st = max(st, int(o_) + FMT[int(f_)] * (int(d_) & 15))
    raw = np.frombuffer(bytes.fromhex(re.search(r"_typelessdata: ([0-9a-f]+)", tx).group(1)), np.uint8); st = min(st, len(raw) // nv)
    return np.frombuffer(raw[: nv * st].reshape(nv, st)[:, :12].tobytes(), np.float32).reshape(nv, 3).astype(np.float64)
d = pickle.load(open(r"D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p05_postes_fios/setores_rede.pkl", "rb"))
g2f = pickle.load(open("g2f.pkl", "rb"))
rx = re.compile(r"^(Fios_|Ramal_)")
grupos = collections.defaultdict(list)
for o in d:
    if not (o["cena"].startswith("Perto") and o["raiz_fio"] and rx.match(o["raiz_fio"]) and o["malha"]): continue
    grupos[o["raiz_fio"]].append(o)
out = {}
for raiz, os_ in grupos.items():
    vs = []
    for o in os_:
        V = posicoes(g2f[o["malha"][1]]); W = o["W"]; vs.append(V @ W[:3, :3].T + W[:3, 3])
    V = np.vstack(vs); P = V[:, [0, 2, 1]]
    H = P[:, :2]; c = H.mean(0); u = np.linalg.svd(H - c, full_matrices=False)[2][0]; s = (H - c) @ u
    a = P[s <= s.min() + 0.15].mean(0); b = P[s >= s.max() - 0.15].mean(0)
    # perfil: menor z do cabo em 16 faixas ao longo do vão (para a folga real sobre o chão)
    k = np.clip(((s - s.min()) / max(s.max() - s.min(), 1e-6) * 16).astype(int), 0, 15)
    perf = []
    for i in range(16):
        m = k == i
        if m.any(): j = np.argmin(P[m, 2]); perf.append(P[m][j].tolist())
    out[raiz] = dict(A=a.tolist(), B=b.tolist(), perfil=perf, cenas=sorted({o["cena"] for o in os_}), n=len(os_))
pickle.dump(out, open("pontas.pkl", "wb"))
c = collections.Counter(re.sub(r"\d+", "N", k) for k in out); print(len(out), c.most_common())
