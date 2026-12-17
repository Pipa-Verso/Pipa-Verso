# P05 (24/11, sem Unity): refaz o Resources/obstaculos_pipa.bytes (formato PVOB1 do pipa_obstaculos_gerar.cs) a partir do estado
# FINAL simulado (passos H+I sobre as cenas de setor), só com objetos LIGADOS. Torres da linha de transmissão e o que não é da rede
# (que o arquivo de 30/10 já tinha e não mudou) ficam como estavam. Saída: obstaculos_pipa_P05.bytes (copiar para Assets na vaga).
import struct, numpy as np, io, contextlib, json
from scipy.spatial import cKDTree
# fonte = o arquivo de 30/10 (o de Resources já é a saída deste gerador; lê-lo de novo duplicaria/perderia linhas a cada rodada)
ORIG = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p05_postes_fios/antes/obstaculos_pipa_3010.bytes"
def ler(p):
    b = open(p, "rb").read(); assert b[:5] == b"PVOB1"; o = 5
    n = struct.unpack_from("<i", b, o)[0]; o += 4; postes = []
    for _ in range(n): postes.append(struct.unpack_from("<5f", b, o)); o += 20
    n = struct.unpack_from("<i", b, o)[0]; o += 4; fios = []
    for _ in range(n):
        k = struct.unpack_from("<i", b, o)[0]; o += 4; fios.append(np.array(struct.unpack_from(f"<{3*k}f", b, o)).reshape(k, 3)); o += 12 * k
    return postes, fios
def gravar(p, postes, fios):
    with open(p, "wb") as f:
        f.write(b"PVOB1"); f.write(struct.pack("<i", len(postes)))
        for q in postes: f.write(struct.pack("<5f", *q))
        f.write(struct.pack("<i", len(fios)))
        for l in fios: f.write(struct.pack("<i", len(l))); f.write(struct.pack(f"<{3*len(l)}f", *np.asarray(l, float).ravel()))
# estado final simulado (mesmo código do simular_HI.py, sem as medidas)
src = open("simular_HI.py", encoding="utf-8").read().split("depois = medir(cabos)")[0]
ns = {}
with contextlib.redirect_stdout(io.StringIO()): exec(src, ns)
postes, cabos, t, movidos = ns["postes"], ns["cabos"], ns["ns"]["t"], ns["movidos"]
ativo = {o["raiz_poste"] + "@" + o["cena"]: o["ativo"] for o in t if o["raiz_poste"] and o["nome"] == o["raiz_poste"]}
SETE = ns["SETE"]
# ---- postes (mesma regra do Poste() do gerador: eixo e grossura pela base, altura pelo que fica a 0,6 m do eixo)
caps = []
for k, v in postes.items():
    if not (ativo.get(k, True) or v["nome"] in SETE): continue
    W = np.vstack([P for _, P, _ in v["partes"]]); y0 = W[:, 1].min(); B = W[W[:, 1] < y0 + 0.5][:, [0, 2]]
    eixo = (B.min(0) + B.max(0)) / 2; r = float(np.clip(min(np.ptp(B[:, 0]), np.ptp(B[:, 1])) / 2, 0.08, 0.35))
    perto = W[np.linalg.norm(W[:, [0, 2]] - eixo, axis=1) < 0.6]; y1 = perto[:, 1].max() if len(perto) else y0
    if y1 - y0 < 2: continue
    caps.append((float(eixo[0]), float(eixo[1]), float(y0), float(y1), r))
# ---- cabos: cada pedaço ligado da malha (um fio) vira uma linha pelo meio, em trechos de ~1 m (como o Cabos()/Linha() do gerador)
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
malha_tri = ns["ns"]["malha_tri"]
ref = {(o["nome"], o["cena"]): o["malha"] for o in t if o["raiz_fio"] and o["malha"]}
def linha(V):
    cen = V.mean(0); a = V[np.argmax(((V - cen) ** 2).sum(1))]; b = V[np.argmax(((V - a) ** 2).sum(1))]; L = np.linalg.norm(b - a)
    if L < 0.8 or len(V) < 6: return None
    u = (b - a) / L; n = int(np.clip(np.ceil(L), 1, 80)); k = np.rint(np.clip((V - a) @ u / L, 0, 1) * n).astype(int)
    pts = np.array([V[k == i].mean(0) for i in range(n + 1) if (k == i).any()])
    if len(pts) < 2: return None
    seg_a, seg_b = pts[:-1], pts[1:]; d = seg_b - seg_a; l2 = np.maximum((d * d).sum(1), 1e-8)
    tt = np.clip(((V[:, None, :] - seg_a[None]) * d[None]).sum(2) / l2[None], 0, 1)
    esp = np.linalg.norm(V[:, None, :] - (seg_a[None] + d[None] * tt[..., None]), axis=2).min(1).max()
    return pts if esp <= 0.35 else None
linhas = []
for c in cabos:
    m = ref.get((c["nome"], c["cena"]))
    if m is None: continue
    nm, P, T = malha_tri(m)
    W = c["W"]
    if T is None or len(T) == 0 or len(P) != len(W): continue
    e = np.vstack([T[:, [0, 1]], T[:, [0, 2]]]); A = coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), shape=(len(W), len(W)))
    q = np.rint(W * 500).astype(np.int64); _, inv = np.unique(q, axis=0, return_inverse=True); inv = inv.ravel()   # costura: vértice igual no mesmo lugar
    ordem = np.argsort(inv); grupos = np.split(ordem, np.nonzero(np.diff(inv[ordem]))[0] + 1)
    ex = [(g[0], g[i]) for g in grupos if len(g) > 1 for i in range(1, len(g))]
    if ex:
        ex = np.array(ex); A = A + coo_matrix((np.ones(len(ex)), (ex[:, 0], ex[:, 1])), shape=(len(W), len(W)))
    nc, lab = connected_components(A, directed=False)
    for g in range(nc):
        V = W[lab == g]; l = linha(V)
        if l is not None: linhas.append(l)
# ---- o que do arquivo antigo fica: postes/torres longe de qualquer poste da rede (antigo ou novo lugar) e cabos longe dos meus
op, of = ler(ORIG)
todos_postes = np.array([v["o"][[0, 2]] for v in postes.values()] + [np.array(p[0])[[0, 2]] if False else np.array([p[1][0], p[1][2]]) for p in []])
velhos = np.array([np.array(de)[[0, 2]] for de in [r["de"] for r in json.load(open("luz7.json"))]] + [np.array(m["pe"])[[0, 2]] for m in json.load(open("plano4.json"))["movimentos"]])
kd = cKDTree(np.vstack([todos_postes, velhos]))
fica_p = [p for p in op if kd.query([p[0], p[1]])[0] > 1.0]
meus = cKDTree(np.vstack(linhas))
fica_f = [l for l in of if np.median(meus.query(l)[0]) > 1.5]
gravar("obstaculos_pipa_P05.bytes", fica_p + caps, fica_f + linhas)
np2, nf2 = ler("obstaculos_pipa_P05.bytes")
print(f"antigo: {len(op)} postes, {len(of)} cabos | novo: {len(np2)} postes ({len(fica_p)} mantidos + {len(caps)} da rede), {len(nf2)} cabos ({len(fica_f)} mantidos + {len(linhas)} da rede)")
