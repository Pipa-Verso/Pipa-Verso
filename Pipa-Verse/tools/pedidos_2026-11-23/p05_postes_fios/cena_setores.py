# P05: lê as cenas de setor geradas (Gerado/Cidade/Setores/*.unity), DO DISCO, sem Unity.
# Devolve objetos com nome, cena, matriz de mundo, malha (guid) e pai, para fios/ramais/postes de TODAS as redes.
import re, glob, os, numpy as np, pickle
U = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/"
SET = U + "Gerado/Cidade/Setores/"
cab = re.compile(r"^--- !u!(\d+) &(-?\d+)( stripped)?\n", re.M)
RX_FIO = re.compile(r"^(Fios?_|Ramal_|Cabo_|Fiacao)")
RX_POSTE = re.compile(r"^(Poste|PosteEnergia|PosteRE)")
def q2m(x, y, z, w):
    return np.array([[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)], [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)], [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]])
def v3(s): return [float(a) for a in re.findall(r"[xyzw]: (-?[\d.eE+-]+)", s)]
def ler(f):
    t = open(f, encoding="utf-8", errors="replace").read(); parts = cab.split(t)
    gos, trs, mfs, ativo = {}, {}, {}, {}
    for k in range(1, len(parts), 4):
        tp, i, strip, b = parts[k], parts[k + 1], parts[k + 2], parts[k + 3]
        if tp == "1":
            m = re.search(r"m_Name: (.*)", b); gos[i] = m.group(1).strip() if m else ""
            ativo[i] = "m_IsActive: 1" in b
        elif tp == "4" and not strip:
            g = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", b).group(1)
            r = v3(re.search(r"m_LocalRotation: \{.*\}", b).group(0)); p = v3(re.search(r"m_LocalPosition: \{.*\}", b).group(0))
            s = v3(re.search(r"m_LocalScale: \{.*\}", b).group(0)); fa = re.search(r"m_Father: \{fileID: (-?\d+)\}", b).group(1)
            M = np.eye(4); M[:3, :3] = q2m(*r) * np.array(s); M[:3, 3] = p
            trs[i] = (g, fa, M)
        elif tp == "33" and not strip:
            g = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", b).group(1); m = re.search(r"m_Mesh: \{fileID: (-?\d+)(?:, guid: (\w+))?", b)
            if m and m.group(2): mfs[g] = (m.group(1), m.group(2))
    g2t = {v[0]: k for k, v in trs.items()}
    cache = {}
    def mundo(ti):
        if ti in cache: return cache[ti]
        g, fa, M = trs[ti]; W = M if fa == "0" or fa not in trs else mundo(fa) @ M; cache[ti] = W; return W
    def caminho(ti):
        nomes = []
        while ti in trs: nomes.append(gos.get(trs[ti][0], "?")); ti = trs[ti][1]
        return nomes[::-1]
    out = []
    for g, nome in gos.items():
        if g not in g2t: continue
        ti = g2t[g]; cam = caminho(ti)
        # objeto da rede: algum ancestral (ou ele) com nome de fio/poste
        fio = next((c for c in cam if RX_FIO.match(c)), None); pos = next((c for c in cam if RX_POSTE.match(c)), None)
        if not fio and not pos: continue
        at = all(ativo.get(trs[t][0], True) for t in [ti])  # o próprio
        out.append(dict(nome=nome, cam="/".join(cam), raiz_fio=fio, raiz_poste=pos, W=mundo(ti), malha=mfs.get(g), ativo=at, cena=os.path.basename(f)[:-6]))
    return out
if __name__ == "__main__":
    tudo = []
    fs = sorted(glob.glob(SET + "Perto_*.unity")) + sorted(glob.glob(SET + "Medio_*.unity")) + [U + "Gerado/Cidade/ReeloCity.unity"]
    for n, f in enumerate(fs):
        tx = open(f, encoding="utf-8", errors="replace").read()
        if not re.search(r"m_Name: (Fios?_|Ramal_|Poste|Cabo_)", tx): continue
        tudo += ler(f)
    pickle.dump(tudo, open("setores_rede.pkl", "wb"))
    import collections
    print(len(tudo), collections.Counter((o["cena"].split("_")[0], bool(o["raiz_fio"]), o["malha"] is not None) for o in tudo))
