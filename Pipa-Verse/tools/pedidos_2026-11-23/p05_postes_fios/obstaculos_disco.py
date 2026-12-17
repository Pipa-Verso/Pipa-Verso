# P05 (24/11, sem Unity): refaz o Resources/obstaculos_pipa.bytes (formato PVOB1 do pipa_obstaculos_gerar.cs) a partir do estado
# FINAL simulado (passos H+I sobre as cenas de setor), só com objetos LIGADOS. Torres da linha de transmissão e o que não é da rede
# (que o arquivo de 30/10 já tinha e não mudou) ficam como estavam. Saída: obstaculos_pipa_P05.bytes (copiar para Assets na vaga).
import guarda_pesado   # 26/11: não roda com trava/Unity de outro (regra do coordenador)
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
import os as _os, sys as _sys
OPS = _os.environ.get("OPS")   # 26/11: fios como ficarão depois do remendo (ex.: OPS=patch_ops_isolador.txt)
if OPS:
    import ops_def; _n = ops_def.aplicar(cabos, OPS); print(f"operações de {OPS}: {_n} cabos deformados", file=_sys.stderr)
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
from scipy.sparse.csgraph import dijkstra
# 24/11 18:35: a linha segue o fio PELA MALHA (distância geodésica a partir de uma ponta), não pela reta entre as pontas: na reta,
# os dois braços de um fio que dobra (descida do ramal) caíam no mesmo trecho e a média ficava até 60 cm fora do fio. Trechos de 0,5 m.
# Validação: todo vértice a <= 5 cm da linha; pedaço que reprova (dois fios emendados no mesmo isolador) é separado e refeito por fio.
def linha(V, E):
    if len(V) < 6: return None
    w = np.linalg.norm(V[E[:, 0]] - V[E[:, 1]], axis=1) + 1e-6
    G = coo_matrix((np.r_[w, w], (np.r_[E[:, 0], E[:, 1]], np.r_[E[:, 1], E[:, 0]])), shape=(len(V), len(V))).tocsr()
    a = int(np.argmax(((V - V.mean(0)) ** 2).sum(1))); g = dijkstra(G, indices=a); g[~np.isfinite(g)] = -1
    if (g < 0).any(): return None
    a = int(np.argmax(g)); g = dijkstra(G, indices=a); L = g.max()
    if L < 0.8: return None
    n = int(np.clip(np.ceil(L / 0.5), 1, 200)); k = np.rint(g / L * n).astype(int)
    pts = np.array([V[k == i].mean(0) for i in range(n + 1) if (k == i).any()])
    if len(pts) < 2: return None
    seg_a, seg_b = pts[:-1], pts[1:]; d = seg_b - seg_a; l2 = np.maximum((d * d).sum(1), 1e-8)
    tt = np.clip(((V[:, None, :] - seg_a[None]) * d[None]).sum(2) / l2[None], 0, 1)
    esp = np.linalg.norm(V[:, None, :] - (seg_a[None] + d[None] * tt[..., None]), axis=2).min(1).max()
    return pts if esp <= 0.05 else None
def sub(Eg, idx):   # arestas restritas aos vértices idx, renumeradas
    m = -np.ones(idx.max() + 1 if len(idx) else 1, int); m[idx] = np.arange(len(idx))
    ok = np.isin(Eg[:, 0], idx) & np.isin(Eg[:, 1], idx); return m[Eg[ok]]
linhas = []; falhas = []
for c in cabos:
    m = ref.get((c["nome"], c["cena"]))
    if m is None: continue
    nm, P, T = malha_tri(m)
    W = c["W"]
    if T is None or len(T) == 0 or len(P) != len(W): continue
    T = np.asarray(T); e = np.vstack([T[:, [0, 1]], T[:, [1, 2]], T[:, [0, 2]]])
    A = coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), shape=(len(W), len(W)))
    ntri, lab_tri = connected_components(A, directed=False)
    q = np.rint(W * 500).astype(np.int64); _, inv = np.unique(q, axis=0, return_inverse=True); inv = inv.ravel()   # costura: vértice igual no mesmo lugar
    ordem = np.argsort(inv); grupos = np.split(ordem, np.nonzero(np.diff(inv[ordem]))[0] + 1)
    ex = np.array([(g[0], g[i]) for g in grupos if len(g) > 1 for i in range(1, len(g))]).reshape(-1, 2)
    Ec = np.vstack([e, ex]) if len(ex) else e
    nc, lab = connected_components(coo_matrix((np.ones(len(Ec)), (Ec[:, 0], Ec[:, 1])), shape=(len(W), len(W))), directed=False)
    for g in range(nc):
        idx = np.nonzero(lab == g)[0]; l = linha(W[idx], sub(Ec, idx))
        if l is not None: linhas.append(l); continue
        for h in np.unique(lab_tri[idx]):   # separa nos pedaços de malha (um fio cada)
            j = np.nonzero(lab_tri == h)[0]
            if np.ptp(W[j], axis=0).max() < 0.8: continue
            l = linha(W[j], sub(e, j))
            if l is not None: linhas.append(l)
            else: falhas.append((c["nome"], c["cena"], len(j)))
print(f"linhas da rede: {len(linhas)} | pedaços sem linha válida (<= 5 cm): {len(falhas)} {falhas[:5]}")
# ---- o que do arquivo antigo fica: postes/torres longe de qualquer poste da rede (antigo ou novo lugar) e cabos longe dos meus
op, of = ler(ORIG)
todos_postes = np.array([v["o"][[0, 2]] for v in postes.values()] + [np.array(p[0])[[0, 2]] if False else np.array([p[1][0], p[1][2]]) for p in []])
velhos = np.array([np.array(de)[[0, 2]] for de in [r["de"] for r in json.load(open("luz7.json"))]] + [np.array(m["pe"])[[0, 2]] for m in json.load(open("plano4.json"))["movimentos"]])
kd = cKDTree(np.vstack([todos_postes, velhos]))
fica_p = [p for p in op if kd.query([p[0], p[1]])[0] > 1.0]
meus = cKDTree(np.vstack(linhas))
# 24/11 19:30: linha antiga só fica se estiver SOBRE uma malha visível de agora (poste, cabo da rede ou linha de transmissão; mediana
# ≤ 25 cm até os vértices). Sem isso ficavam 4 linhas de cabos que não existem mais (0435→0436 na altura velha, ramal do 0467): pipa
# presa no ar a 0,75–15 m de qualquer fio.
from glb import Glb, quat_mat
_g = Glb("D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenario/RedeEletrica/RE_Linha_Transmissao.glb"); _J = _g.J; _lt = []
def _vis(i, M):
    n = _J["nodes"][i]; T = np.eye(4)
    if "matrix" in n: T = np.array(n["matrix"]).reshape(4, 4).T
    else: T[:3, :3] = quat_mat(n.get("rotation", [0, 0, 0, 1])) * np.array(n.get("scale", [1, 1, 1])); T[:3, 3] = n.get("translation", [0, 0, 0])
    M = M @ T
    if "mesh" in n: _lt.extend(P @ M[:3, :3].T + M[:3, 3] for _, P in _g.prims(n["mesh"]))
    for c in n.get("children", []): _vis(c, M)
for r in _J["scenes"][_J.get("scene", 0)]["nodes"]: _vis(r, np.eye(4))
_lt = np.vstack(_lt); _lt[:, 2] *= -1   # mundo = (gx, gy, -gz)
from asset_mesh import dist_ponto_tri
_tri = []   # (bbox min, bbox max, A, B, C) de todo objeto com malha ligado (poste, cabo, ramal) nas cenas Perto/núcleo + transmissão
_mudados = set()
if OPS: _mudados = {l.split("|")[1] for l in open(OPS, encoding="utf-8") if l.startswith("DEF|")}
for c in cabos:   # com OPS: os cabos mexidos entram com a malha DEFORMADA (senão a linha velha de onde o fio estava passaria como "sobre malha")
    if c["nome"] not in _mudados: continue
    _m = ref.get((c["nome"], c["cena"]))
    if _m is None: continue
    _, _P, _T = malha_tri(_m)
    if _T is None or len(_T) == 0 or len(_P) != len(c["W"]): continue
    _T = np.asarray(_T); W = c["W"]; _tri.append((W.min(0), W.max(0), W[_T[:, 0]], W[_T[:, 1]], W[_T[:, 2]]))
for o in t:
    if o["nome"] in _mudados: continue
    if o["malha"] and o["ativo"] and (o["cena"].startswith("Perto") or o["cena"] == "ReeloCity"):
        try: _, P, T = malha_tri(o["malha"])
        except Exception: continue
        if T is None or len(T) == 0: continue
        W = P @ o["W"][:3, :3].T + o["W"][:3, 3]; T = np.asarray(T); _tri.append((W.min(0), W.max(0), W[T[:, 0]], W[T[:, 1]], W[T[:, 2]]))
_kdlt = cKDTree(_lt)
def _sobre_malha(l):   # mediana da distância EXATA (triângulo) da linha antiga à malha visível; transmissão pelos vértices do glb
    S = np.vstack([l[j] + (l[j + 1] - l[j]) * s for j in range(len(l) - 1) for s in np.linspace(0, 1, 6)])
    if np.median(_kdlt.query(l)[0]) <= 0.05: return True   # pontos da própria linha (são vértices do glb); os intermediários caem entre vértices
    c = [x for x in _tri if (x[0] < S.max(0) + 0.5).all() and (x[1] > S.min(0) - 0.5).all()]
    if not c: return False
    A = np.vstack([x[2] for x in c]); B = np.vstack([x[3] for x in c]); C = np.vstack([x[4] for x in c])
    return np.median([dist_ponto_tri(q, A, B, C).min() for q in S]) <= 0.05
fica_f = [l for l in of if np.median(meus.query(l)[0]) > 1.5 and _sobre_malha(l)]
print(f"linhas antigas longe das minhas: {sum(np.median(meus.query(l)[0]) > 1.5 for l in of)} | sobre malha visível (ficam): {len(fica_f)}")
SAIDA = "obstaculos_pipa_ISO.bytes" if OPS else "obstaculos_pipa_P05.bytes"   # com OPS não sobrescreve o arquivo em uso
gravar(SAIDA, fica_p + caps, fica_f + linhas)
np2, nf2 = ler(SAIDA)
print(f"antigo: {len(op)} postes, {len(of)} cabos | novo: {len(np2)} postes ({len(fica_p)} mantidos + {len(caps)} da rede), {len(nf2)} cabos ({len(fica_f)} mantidos + {len(linhas)} da rede)")
