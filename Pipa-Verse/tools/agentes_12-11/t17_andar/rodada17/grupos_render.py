# t17 rodada17 — complemento do escadas_orfas.py: para cada GRUPO de escada da ReeloCity.unity (EscadasLaje/EscadaLaje_NNNN,
# EscadasFerro/…, EscadasMao/…, Vila_Mapa_Escadas*), quantos MeshRenderer VISUAIS (fora de "colisao") estão ligados × desligados e se o
# GameObject está ativo. Só leitura. Saída: grupos_render.txt
import re, io, collections, sys, os
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8")
t = open("D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity", encoding="utf-8", errors="ignore").read()
docs = re.split(r"^--- !u!(\d+) &(-?\d+)[^\n]*\n", t, flags=re.M)
go = {}; tr = {}; ren = {}
for k in range(1, len(docs) - 2, 3):
    ty, fid, b = docs[k], docs[k + 1], docs[k + 2]
    if ty == "1":
        m = re.search(r"m_Name: (.*)", b); a = re.search(r"m_IsActive: (\d)", b); go[fid] = ((m.group(1).strip() if m else "?"), a.group(1) == "1" if a else True)
    elif ty == "4":
        g = re.search(r"m_GameObject: \{fileID: (-?\d+)", b); f = re.search(r"m_Father: \{fileID: (-?\d+)", b)
        if g: tr[fid] = (g.group(1), f.group(1) if f else "0")
    elif ty == "23":
        g = re.search(r"m_GameObject: \{fileID: (-?\d+)", b); e = re.search(r"m_Enabled: (\d)", b)
        if g: ren[g.group(1)] = e is not None and e.group(1) == "1"
def cadeia(tf):
    s = []
    while tf in tr: g, f = tr[tf]; s.append(go.get(g, ("?", True))); tf = f
    return list(reversed(s))
G = collections.defaultdict(lambda: [0, 0, 0])   # ligados, desligados, inativos
for tf, (g, f) in tr.items():
    if g not in ren: continue
    c = cadeia(tf); nomes = [n for n, a in c]
    if any(n.lower().startswith("colis") for n in nomes): continue
    for i, n in enumerate(nomes):
        if re.match(r"(EscadaLaje|EscadaFerro|EscadaMao|Escadaria|Escada)(_\d+)?$", n) or n.startswith("Vila_Mapa_Escadas"):
            chave = "/".join(nomes[:i + 1])[-80:]
            ativo = all(a for n2, a in c)
            if not ativo: G[chave][2] += 1
            elif ren[g]: G[chave][0] += 1
            else: G[chave][1] += 1
            break
linhas = [f"{k}: visuais ligados {v[0]}, DESLIGADOS {v[1]}, inativos {v[2]}" for k, v in sorted(G.items())]
open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "grupos_render.txt"), "w", encoding="utf-8").write("\n".join(linhas) + "\n")
print(len(linhas), "grupos"); print("\n".join(l for l in linhas if "EscadaLaje_" in l or "EscadaFerro_" in l)[:3000])
tot = [sum(v[i] for v in G.values()) for i in range(3)]; print("total ligados/desligados/inativos:", tot)
