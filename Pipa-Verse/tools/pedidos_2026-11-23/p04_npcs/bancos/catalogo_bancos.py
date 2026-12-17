# -*- coding: utf-8 -*-
"""
P04 (23/11/2026): catálogo de TODOS os bancos da cidade, lido do disco (sem Unity).
- Objetos "banco*" (sem "_pe", sem "_medio") das cenas de setor Perto_* (Gerado/Cidade/Setores) e da ReeloCity gerada.
- Malha de cada um lida do .asset YAML (Cenario/ReeloCity/Malhas/*.asset), com escala e giro do objeto.
- Perfil transversal por raios verticais contra os TRIÂNGULOS (1 cm), no meio do comprimento e a 25 %/75 %:
  altura do topo do assento acima do pé do banco, profundidade do assento (da borda da frente ao encosto/fundo), espessura da tábua,
  altura e inclinação do encosto, vão embaixo do assento.
Saída: bancos/catalogo_bancos.tsv (um por objeto) e bancos/tipos_bancos.txt (um por malha), mais bancos/malhas/<tipo>.npz para a conta
malha × malha (pose_banco.py).
"""
import os, re, sys, glob, math, json
import numpy as np
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p03_bancos")
import ler_malha_yaml as LM

UNITY = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"
AQUI = os.path.dirname(os.path.abspath(__file__))
os.makedirs(os.path.join(AQUI, "malhas"), exist_ok=True)

def guid_para_arquivo():
    m = {}
    for p in glob.glob(UNITY + "/Assets/PipaVerse/Cenario/ReeloCity/Malhas/*.asset.meta"):
        g = re.search(r"guid: (\w+)", open(p, encoding="utf-8").read()).group(1); m[g] = p[:-5]
    return m

def quat_mat(x, y, z, w):
    return np.array([[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)], [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)], [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]])

def objetos():
    achados = []
    cenas = glob.glob(UNITY + "/Assets/PipaVerse/Gerado/Cidade/Setores/Perto_*.unity")
    for f in cenas:
        t = open(f, encoding="utf-8", errors="replace").read()
        byid = {}
        for d in t.split("\n--- "):
            mm = re.match(r"(?:--- )?!u!(\d+) &(-?\d+)", d)
            if mm: byid[mm.group(2)] = (mm.group(1), d)
        for fid, (tp, d) in byid.items():
            if tp != "1": continue
            n = re.search(r"m_Name: (.*)", d).group(1).strip(); nl = n.lower()
            if not nl.startswith("banco") or "_pe" in nl or nl.endswith("_medio"): continue
            mesh = tr = None
            for c in re.findall(r"component: \{fileID: (-?\d+)\}", d):
                if c not in byid: continue
                ct, cd = byid[c]
                if ct == "33":
                    mm = re.search(r"m_Mesh: \{fileID: (-?\d+), guid: (\w+)", cd)
                    if mm: mesh = mm.groups()
                if ct == "4":
                    q = [float(v) for v in re.search(r"m_LocalRotation: \{x: (\S+), y: (\S+), z: (\S+), w: (\S+)\}", cd).groups()]
                    p = [float(v) for v in re.search(r"m_LocalPosition: \{x: (\S+), y: (\S+), z: (\S+)\}", cd).groups()]
                    s = [float(v) for v in re.search(r"m_LocalScale: \{x: (\S+), y: (\S+), z: (\S+)\}", cd).groups()]
                    pai = re.search(r"m_Father: \{fileID: (-?\d+)\}", cd).group(1)
                    tr = (q, p, s, pai)
            if mesh and tr: achados.append((n, os.path.basename(f), mesh, tr))
    return achados

def tri_mundo(malha, q, s):
    P = np.array(malha["pos"], dtype=float) * np.array(s)
    P = P @ quat_mat(*q).T
    idx = np.array(malha["idx"], dtype=np.int64)
    n = len(idx) // 3 * 3
    return P, idx[:n].reshape(-1, 3)

def raio_vertical(P, T, x, z):
    """Alturas (y) em que a vertical (x, z) corta os triângulos."""
    a, b, c = P[T[:, 0]], P[T[:, 1]], P[T[:, 2]]
    d = (b[:, 2] - c[:, 2]) * (a[:, 0] - c[:, 0]) + (c[:, 0] - b[:, 0]) * (a[:, 2] - c[:, 2])
    ok = np.abs(d) > 1e-12
    with np.errstate(divide="ignore", invalid="ignore"):
        l1 = ((b[:, 2] - c[:, 2]) * (x - c[:, 0]) + (c[:, 0] - b[:, 0]) * (z - c[:, 2])) / d
        l2 = ((c[:, 2] - a[:, 2]) * (x - c[:, 0]) + (a[:, 0] - c[:, 0]) * (z - c[:, 2])) / d
    l3 = 1 - l1 - l2
    m = ok & (l1 >= -1e-6) & (l2 >= -1e-6) & (l3 >= -1e-6)
    return np.sort(l1[m] * a[m, 1] + l2[m] * b[m, 1] + l3[m] * c[m, 1])

def perfil(P, T):
    mn, mx = P.min(0), P.max(0); chao = mn[1]
    emX = (mx[0] - mn[0]) >= (mx[2] - mn[2])
    comp = (mx[0] - mn[0]) if emX else (mx[2] - mn[2]); larg = (mx[2] - mn[2]) if emX else (mx[0] - mn[0])
    res = []
    for frac in (0.25, 0.5, 0.75):
        lon = (mn[0] if emX else mn[2]) + frac * comp
        lin = []
        s0 = mn[2] if emX else mn[0]
        for k in range(int(larg / 0.01) + 1):
            sv = s0 + k * 0.01
            x, z = (lon, sv) if emX else (sv, lon)
            hs = raio_vertical(P, T, x, z) - chao
            assento = [h for h in hs if 0.25 <= h <= 0.62]
            alto = [h for h in hs if h > 0.62]
            lin.append((sv, max(assento) if assento else None, min(assento) if assento else None, max(alto) if alto else None))
        res.append(lin)
    # o meio decide; frente = lado oposto ao encosto (sem encosto: indefinido -> os dois lados servem)
    meio = res[1]
    com_assento = [r for r in meio if r[1] is not None]
    com_encosto = [r for r in meio if r[3] is not None]
    if not com_assento: return None
    topo = float(np.median([r[1] for r in com_assento]))
    esp = float(np.median([r[1] - r[2] for r in com_assento]))
    a0, a1 = com_assento[0][0], com_assento[-1][0]
    enc = None
    if com_encosto:
        e0, e1 = com_encosto[0][0], com_encosto[-1][0]
        meio_enc = 0.5 * (e0 + e1); meio_ass = 0.5 * (a0 + a1)
        frente_neg = meio_enc > meio_ass   # encosto no lado +: a frente é o lado −
        borda = a0 if frente_neg else a1
        frente_enc = e0 if frente_neg else e1
        prof = abs(frente_enc - borda)
        alt_enc = float(max(r[3] for r in com_encosto))
        enc = dict(altura=alt_enc, frente_ate_encosto=prof, espessura=abs(e1 - e0))
        profundidade = prof
    else:
        profundidade = abs(a1 - a0)
    return dict(eixo_comprido="x" if emX else "z", comprimento=float(comp), largura=float(larg), topo_assento=topo,
                espessura_tabua=esp, profundidade_assento=float(profundidade), encosto=enc, altura_total=float(mx[1] - mn[1]))

def main():
    g2f = guid_para_arquivo()
    cache = {}; linhas = []; tipos = {}
    for n, cena, (mfid, g), (q, p, s, pai) in sorted(objetos()):
        arq = g2f.get(g)
        if arq is None: linhas.append((n, cena, "?", "malha fora de Malhas/", "")); continue
        chave = (arq, mfid)
        if chave not in cache:
            ms = LM.ler(arq, fileid=mfid)
            cache[chave] = ms[0] if ms else None
        m = cache[chave]
        if m is None: linhas.append((n, cena, os.path.basename(arq) + "#" + mfid, "malha não lida", "")); continue
        P, T = tri_mundo(m, q, s)
        pf = perfil(P, T)
        tipo = re.sub(r"[\._]?\d+$", "", n)
        tipos.setdefault((tipo, os.path.basename(arq)), []).append((n, pf))
        np.savez_compressed(os.path.join(AQUI, "malhas", n + ".npz"), P=P, T=T, pos=np.array(p), q=np.array(q), s=np.array(s))
        linhas.append((n, cena, os.path.basename(arq) + "#" + mfid, json.dumps(pf, ensure_ascii=False) if pf else "SEM ASSENTO", f"{p} esc {s}"))
    with open(os.path.join(AQUI, "catalogo_bancos.tsv"), "w", encoding="utf-8") as w:
        w.write("objeto\tcena\tmalha\tperfil\tposicao\n")
        for l in linhas: w.write("\t".join(map(str, l)) + "\n")
    with open(os.path.join(AQUI, "tipos_bancos.txt"), "w", encoding="utf-8") as w:
        for (tipo, arq), lst in sorted(tipos.items()):
            pfs = [x[1] for x in lst if x[1]]
            if not pfs: w.write(f"{tipo} ({arq}): {len(lst)} objetos, SEM ASSENTO medido\n"); continue
            def faixa(k):
                v = [f[k] for f in pfs]; return f"{min(v):.3f}–{max(v):.3f}" if max(v) - min(v) > 0.002 else f"{v[0]:.3f}"
            encs = [f["encosto"] for f in pfs if f["encosto"]]
            w.write(f"{tipo} ({arq}): {len(lst)} objetos | assento {faixa('topo_assento')} m do pé | profundidade {faixa('profundidade_assento')} m"
                    f" | tábua {faixa('espessura_tabua')} m | comprimento {faixa('comprimento')} m | "
                    + (f"encosto em {len(encs)}: altura {min(e['altura'] for e in encs):.3f}–{max(e['altura'] for e in encs):.3f} m" if encs else "SEM encosto")
                    + "\n")
    print(open(os.path.join(AQUI, "tipos_bancos.txt"), encoding="utf-8").read())
    print("objetos:", len(linhas))

if __name__ == "__main__": main()
