# T12 (26/11/2026): as redes ANTIGAS da Vila (Fios_NN_MM, Ramal_Casa_*) e da Laje Nova (Fios_LN_*, Ramal_LN_*) na MESMA regra
# (t12_regra.py). Não há plano delas em rede_nova.json: as pontas saem das MALHAS no disco (cenas Perto, censo do P05 setores_rede.pkl,
# malhas .asset lidas com asset_mesh.posicoes). Pontas = vértices extremos ao longo do eixo horizontal do cabo; z = altura da fixação.
# Vão: as duas fixações; nível pelo Δz das fixações (mesma altura de fixação dos dois lados). Ramal: ponta alta = poste, baixa = parede;
# nível pelo terreno sob as duas pontas (altura_grade.npz). Saída: t12_vila_ln.json + linhas "O|nome|motivo" para o t12_aplicar.cs.
import pickle, re, glob, json, math, sys, collections, numpy as np
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p05_postes_fios")
def posicoes(caminho):
    "posições (stream 0) de um .asset de malha; passo do stream 0 = maior offset+tamanho dos canais dele, limitado ao tamanho do dado"
    tx = open(caminho, encoding="utf-8").read(); nv = int(re.search(r"m_VertexCount: (\d+)", tx).group(1))
    FMT = {0: 4, 1: 2, 2: 1, 3: 1, 4: 2, 5: 2, 6: 1, 7: 1, 8: 2, 9: 2, 10: 4, 11: 4}; st = 0
    for s_, o_, f_, d_ in re.findall(r"- stream: (\d+)
\s+offset: (\d+)
\s+format: (\d+)
\s+dimension: (\d+)", tx):
        if int(s_) == 0 and int(d_) & 15: st = max(st, int(o_) + FMT[int(f_)] * (int(d_) & 15))
    raw = np.frombuffer(bytes.fromhex(re.search(r"_typelessdata: ([0-9a-f]+)", tx).group(1)), np.uint8)
    st = min(st, len(raw) // nv)
    return np.frombuffer(raw[: nv * st].reshape(nv, st)[:, :12].tobytes(), np.float32).reshape(nv, 3).astype(np.float64)
from t12_regra import motivo_vao, motivo_ramal, terreno
d = pickle.load(open(r"D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p05_postes_fios/setores_rede.pkl", "rb"))
rx = re.compile(r"^(Fios_\d\d_\d\d|Fios_LN_\d|Ramal_Casa_|Ramal_LN_)")
objs = {o["nome"]: o for o in d if o["cena"].startswith("Perto") and rx.match(o["nome"]) and o["malha"]}
U = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/"; g2f = {}
gs = {o["malha"][1] for o in objs.values()}
for m in glob.glob(U + "PipaVerse/**/*.asset.meta", recursive=True):
    for l in open(m, encoding="utf-8", errors="replace"):
        if l.startswith("guid:"):
            if l.split()[1] in gs: g2f[l.split()[1]] = m[:-5]
            break
out, mot = [], collections.Counter()
for nome, o in sorted(objs.items()):
    V = posicoes(g2f[o["malha"][1]]); W = o["W"]; V = V @ W[:3, :3].T + W[:3, 3]
    H = V[:, [0, 2]]; c = H.mean(0); u = np.linalg.svd(H - c, full_matrices=False)[2][0]; s = (H - c) @ u
    a = V[s <= s.min() + 0.15].mean(0); b = V[s >= s.max() - 0.15].mean(0)
    A, B = (a[0], a[2], a[1]), (b[0], b[2], b[1])          # (x, y, z) como no plano: y = z do Unity, z = altura
    if nome.startswith("Fios"):
        m = motivo_vao((A[0], A[1], A[2] - 7.0), (B[0], B[1], B[2] - 7.0), "linha")   # base ≈ fixação − 7 m (só o Δz e a folga contam)
    else:
        p, w = (A, B) if A[2] >= B[2] else (B, A)
        tp, tw = terreno(p[0], p[1]), terreno(w[0], w[1])
        m = motivo_ramal((p[0], p[1], tp if tp > -1e8 else 0), (w[0], w[1], tw if tw > -1e8 else 0))
    out.append({"nome": nome, "A": [round(x, 2) for x in A], "B": [round(x, 2) for x in B], "motivo": m})
    if m: mot[m.split("(")[0].strip()] += 1
json.dump(out, open("t12_vila_ln.json", "w", encoding="utf-8"), ensure_ascii=False, indent=1)
sai = [x for x in out if x["motivo"]]
open("t12_vila_ln_unity.txt", "w", encoding="utf-8", newline="\n").write("".join(f"O|{x['nome']}|{x['motivo']}\n" for x in sai))
cont = collections.Counter(re.match(r"(Fios_LN|Fios|Ramal_Casa|Ramal_LN)", x["nome"]).group(1) for x in out)
cs = collections.Counter(re.match(r"(Fios_LN|Fios|Ramal_Casa|Ramal_LN)", x["nome"]).group(1) for x in sai)
print("Vila/LN: objetos", dict(cont), "| saem", dict(cs), "| motivos", mot.most_common())
