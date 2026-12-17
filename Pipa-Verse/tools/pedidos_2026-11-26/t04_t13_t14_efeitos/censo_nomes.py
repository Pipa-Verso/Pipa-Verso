# -*- coding: utf-8 -*-
# T04 — lê cenas Unity em YAML (fora do Unity) e, para cada objeto com Renderer (e cada PrefabInstance = um modelo inteiro), monta
# a cadeia de nomes até a raiz DA CENA ONDE ELE ESTÁ. Roda na ReeloCity.unity (fonte) e nas cenas de setor Perto_* geradas
# (Gerado/Cidade/Setores, divisão de 26/11 13:28) — nestas a cadeia é a que SOBREVIVE à divisão (o pai acima da subárvore some).
# Classifica com sombra_regra.py (espelho da regra do .cs) e grava censo_nomes.txt com contagens e amostras.
import re, io, os, sys, collections, random, glob
sys.stdout.reconfigure(encoding="utf-8")
AQUI = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, AQUI)
import sombra_regra as SR
AS = os.path.join(AQUI, "..", "..", "..", "PipaVerse-Unity63", "Assets", "PipaVerse")
CENA = os.path.join(AS, "Cenas", "ReeloCity.unity")
SET = sorted(glob.glob(os.path.join(AS, "Gerado", "Cidade", "Setores", "Perto_*.unity")))
CAB = re.compile(r"\n--- !u!(\d+) &(-?\d+)([^\n]*)\n")


def ler(caminho):
    txt = io.open(caminho, encoding="utf-8", errors="replace").read()
    b = CAB.split(txt)
    nome, go_de_tr, pai, tr_de_go, rend, lod, inst = {}, {}, {}, {}, set(), set(), {}
    for i in range(1, len(b) - 3, 4):
        tipo, fid, resto, corpo = b[i], b[i + 1], b[i + 2], b[i + 3]
        if tipo == "1001":
            m = re.search(r"propertyPath: m_Name\n\s+value: ?(.*)", corpo); p = re.search(r"m_TransformParent: \{fileID: (-?\d+)", corpo)
            inst[fid] = ((m.group(1).strip() if m else "(prefab)"), p.group(1) if p else "0")
        elif tipo == "1":
            if "stripped" in resto: continue
            m = re.search(r"\n  m_Name: ?(.*)", corpo); nome[fid] = m.group(1).strip() if m else ""
        elif tipo in ("4", "224"):
            if "stripped" in resto:
                pi = re.search(r"m_PrefabInstance: \{fileID: (-?\d+)", corpo)
                if pi: go_de_tr[fid] = "PI" + pi.group(1)
                continue
            g = re.search(r"m_GameObject: \{fileID: (-?\d+)", corpo); f = re.search(r"m_Father: \{fileID: (-?\d+)", corpo)
            if g: go_de_tr[fid] = g.group(1); tr_de_go[g.group(1)] = fid
            if f: pai[fid] = f.group(1)
        elif tipo in ("23", "137") and "stripped" not in resto:
            g = re.search(r"m_GameObject: \{fileID: (-?\d+)", corpo)
            if g: rend.add(g.group(1))
        elif tipo == "205":
            g = re.search(r"m_GameObject: \{fileID: (-?\d+)", corpo)
            if g: lod.add(g.group(1))
    for k, (n, p) in inst.items():   # a instância vira um "objeto" com o nome da raiz e o pai da modificação
        nome["PI" + k] = n; tr_de_go["PI" + k] = "T" + k; go_de_tr["T" + k] = "PI" + k; pai["T" + k] = p

    def cadeia(go):
        out = []; t = tr_de_go.get(go); vistos = 0
        while t and t != "0" and vistos < 64:
            g = go_de_tr.get(t, "?"); out.append(nome.get(g, "?")); t = pai.get(t); vistos += 1
        return out
    unidades = [(cadeia(g), "R") for g in rend] + [(cadeia("PI" + k), "P") for k in inst]
    return unidades


def censo(arquivos, rotulo, L):
    cont = collections.Counter(); ex = collections.defaultdict(list)
    for a in arquivos:
        for c, t in ler(a):
            if not c: continue
            s = SR.eh_construcao(c)
            raiz = c[-1] if len(c) > 1 else "(raiz)"
            cont[("CASA" if s else "sem", t)] += 1
            ex["CASA" if s else "sem"].append(("[prefab] " if t == "P" else "") + " / ".join(reversed(c)))
    L.append("== %s (%d cenas): %s" % (rotulo, len(arquivos), ", ".join("%s %s=%d" % (k[0], "prefab" if k[1] == "P" else "renderer", v) for k, v in sorted(cont.items()))))
    random.seed(7)
    for k in ("CASA", "sem"):
        l = ex[k]; L.append("  -- %s: amostra 60 de %d" % (k, len(l)))
        for s in random.sample(l, min(60, len(l))): L.append("     " + s)
    return ex


L = ["T04 censo de nomes (sombra só em prédio/casa) — regra em sombra_regra.py = SombraConstrucao.cs", ""]
censo([CENA], "ReeloCity.unity (fonte)", L); L.append("")
ex = censo(SET, "setores Perto_* gerados", L)
# nomes próprios (1º da cadeia) mais comuns de cada lado, nos setores
for k in ("CASA", "sem"):
    c = collections.Counter(re.sub(r"[\d.]+", "#", s.split(" / ")[-1]) for s in ex[k])
    L.append(""); L.append("  nomes mais comuns (dígitos = #) nos setores, %s:" % k)
    for n, q in c.most_common(70): L.append("     %6d  %s" % (q, n))
io.open(os.path.join(AQUI, "censo_nomes.txt"), "w", encoding="utf-8", newline="\n").write("\n".join(L) + "\n")
print("\n".join(L[:4]))
