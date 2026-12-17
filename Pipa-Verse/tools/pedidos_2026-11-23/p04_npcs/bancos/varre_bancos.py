# -*- coding: utf-8 -*-
"""P04 (25/11/2026, fora do Unity): VARREDURA dos lugares de sentar × assento VISÍVEL nas cenas.
Para cada banco de Resources/bancos_cidade.json (bx, bz = borda do assento medida), procura nas cenas (núcleo Cenas/ReeloCity.unity e setores
Gerado/Cidade/Setores/*.unity) os GameObjects com o mesmo nome e, para cada um: posição no MUNDO (cadeia m_Father com posição/rotação/escala
locais), ativo (m_IsActive), componentes (MeshRenderer ligado? MeshFilter? MeshCollider? LODGroup e as alturas/renderers de cada LOD) e a
distância horizontal do objeto à borda medida (bx, bz). Saída: bancos/varre_bancos.txt (uma linha por banco e o resumo dos sem assento visível)."""
import os, re, sys, json, glob, math
try: sys.stdout.reconfigure(encoding="utf-8")
except Exception: pass
RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse"
AQUI = os.path.dirname(os.path.abspath(__file__))
DOC = re.compile(r"^--- !u!(\d+) &(\d+)", re.M)

def blocos(txt):
    pos = [(m.start(), int(m.group(1)), m.group(2)) for m in DOC.finditer(txt)]
    for i, (s, cls, fid) in enumerate(pos):
        e = pos[i + 1][0] if i + 1 < len(pos) else len(txt)
        yield cls, fid, txt[s:e]

def v3(s, k):
    m = re.search(k + r": \{x: ([-\d.eE]+), y: ([-\d.eE]+), z: ([-\d.eE]+)", s); return tuple(float(x) for x in m.groups()) if m else (0.0, 0.0, 0.0)
def q4(s, k):
    m = re.search(k + r": \{x: ([-\d.eE]+), y: ([-\d.eE]+), z: ([-\d.eE]+), w: ([-\d.eE]+)", s); return tuple(float(x) for x in m.groups()) if m else (0, 0, 0, 1)
def qmul(a, b):
    ax, ay, az, aw = a; bx, by, bz, bw = b
    return (aw*bx+ax*bw+ay*bz-az*by, aw*by-ax*bz+ay*bw+az*bx, aw*bz+ax*by-ay*bx+az*bw, aw*bw-ax*bx-ay*by-az*bz)
def qrot(q, v):
    x, y, z, w = q; vx, vy, vz = v
    ix, iy, iz, iw = w*vx+y*vz-z*vy, w*vy+z*vx-x*vz, w*vz+x*vy-y*vx, -x*vx-y*vy-z*vz
    return (ix*w+iw*-x+iy*-z-iz*-y, iy*w+iw*-y+iz*-x-ix*-z, iz*w+iw*-z+ix*-y-iy*-x)

def cena(arq, nomes):
    txt = open(arq, encoding="utf-8", errors="ignore").read()
    B = {}; T = {}; go_nome = {}
    for cls, fid, s in blocos(txt):
        B[fid] = (cls, s)
        if cls == 1:
            m = re.search(r"m_Name: (.*)", s); go_nome[fid] = m.group(1).strip() if m else ""
    for fid, (cls, s) in B.items():
        if cls in (4, 224):  # Transform / RectTransform
            g = re.search(r"m_GameObject: \{fileID: (\d+)\}", s); f = re.search(r"m_Father: \{fileID: (\d+)\}", s)
            T[fid] = dict(go=g.group(1) if g else "0", pai=f.group(1) if f else "0", p=v3(s, "m_LocalPosition"), r=q4(s, "m_LocalRotation"), e=v3(s, "m_LocalScale"))
    tr_do_go = {t["go"]: fid for fid, t in T.items()}
    def mundo(tid):
        p, r, e = (0.0, 0.0, 0.0), (0, 0, 0, 1), (1.0, 1.0, 1.0); cad = []
        while tid in T: cad.append(T[tid]); tid = T[tid]["pai"]
        for t in reversed(cad):
            lp = (t["p"][0]*e[0], t["p"][1]*e[1], t["p"][2]*e[2]); rp = qrot(r, lp)
            p = (p[0]+rp[0], p[1]+rp[1], p[2]+rp[2]); r = qmul(r, t["r"]); e = (e[0]*t["e"][0], e[1]*t["e"][1], e[2]*t["e"][2])
        return p
    out = []
    for gid, nome in go_nome.items():
        if nome not in nomes: continue
        s = B[gid][1]; ativo = "m_IsActive: 1" in s
        comps = re.findall(r"component: \{fileID: (\d+)\}", s); info = {"MeshRenderer": None, "MeshFilter": False, "MeshCollider": False, "LODGroup": None, "filhosRenderer": 0}
        for c in comps:
            if c not in B: continue
            cls, cs = B[c]
            if cls == 23: info["MeshRenderer"] = "m_Enabled: 1" in cs
            elif cls == 33: info["MeshFilter"] = True
            elif cls == 64: info["MeshCollider"] = True
            elif cls == 205:
                lods = re.findall(r"screenRelativeHeight: ([\d.eE-]+)", cs); rends = re.findall(r"renderer: \{fileID: (\d+)\}", cs)
                info["LODGroup"] = f"LODs alturas {','.join(lods)} renderers {len(rends)} ({'ok' if all(r in B for r in rends) else 'renderer AUSENTE'})" + (" desligado" if "m_Enabled: 0" in cs else "")
        # renderers em filhos (o visual pode estar num filho)
        tid = tr_do_go.get(gid)
        for fid2, t in T.items():
            if t["pai"] == tid:
                for c in re.findall(r"component: \{fileID: (\d+)\}", B.get(t["go"], (0, ""))[1]):
                    if c in B and B[c][0] == 23 and "m_Enabled: 1" in B[c][1]: info["filhosRenderer"] += 1
        out.append((nome, ativo, mundo(tid) if tid else (float("nan"),)*3, info))
    return out

def main():
    tab = json.load(open(os.path.join(RAIZ, "Resources", "bancos_cidade.json"), encoding="utf-8-sig"))["bancos"]
    nomes = {b["nome"] for b in tab}; achados = {n: [] for n in nomes}
    cenas = [os.path.join(RAIZ, "Cenas", "ReeloCity.unity")] + sorted(glob.glob(os.path.join(RAIZ, "Gerado", "Cidade", "Setores", "*.unity")))
    for c in cenas:
        for nome, ativo, p, info in cena(c, nomes): achados[nome].append((os.path.basename(c), ativo, p, info))
    linhas, sem = [], []
    for b in sorted(tab, key=lambda x: x["nome"]):
        vis = False; desc = []
        for arq, ativo, p, info in achados[b["nome"]]:
            d = math.hypot(p[0] - b["bx"], p[2] - b["bz"]) if not math.isnan(p[0]) else float("nan")
            r = info["MeshRenderer"]; temR = (r is True) or info["filhosRenderer"] > 0
            if ativo and temR and d < 1.0: vis = True
            desc.append(f"{arq}: ativo={ativo} mundo=({p[0]:.2f},{p[1]:.2f},{p[2]:.2f}) a {d:.2f} m da borda | MeshRenderer={r} filhosRenderer={info['filhosRenderer']} MeshFilter={info['MeshFilter']} MeshCollider={info['MeshCollider']} LOD={info['LODGroup']}")
        linhas.append(f"{b['nome']} (borda {b['bx']:.2f},{b['bz']:.2f} topo {b['topo']:.2f}): {'VISÍVEL' if vis else 'SEM ASSENTO VISÍVEL'}\n    " + ("\n    ".join(desc) if desc else "NENHUM objeto com esse nome nas cenas"))
        if not vis: sem.append(b["nome"])
    res = f"VARREDURA {len(tab)} bancos (bancos_cidade.json) × {len(cenas)} cenas: {len(tab) - len(sem)} com assento visível (ativo + renderer ligado a < 1 m da borda), {len(sem)} SEM: {', '.join(sem)}\n\n" + "\n".join(linhas)
    open(os.path.join(AQUI, "varre_bancos.txt"), "w", encoding="utf-8").write(res); print(res[:3000])
if __name__ == "__main__": main()
