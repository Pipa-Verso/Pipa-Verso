# Lê o texto da cena Quarto.unity (sem abrir o Unity) e mostra a hierarquia até 3 níveis + quais assets as malhas usam.
# Uso: python hierarquia_cena.py
import re, collections, os, glob
cena = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Cenas\Quarto.unity"
txt = open(cena, encoding="utf-8").read()
blocos = re.split(r"^--- !u!(\d+) &(-?\d+).*$", txt, flags=re.M)
go_nome, go_ativo, tr_go, tr_pai, go_tr, comp_go = {}, {}, {}, {}, {}, collections.defaultdict(list)
tipos = collections.Counter()
malha_guid = collections.Counter()
scripts = collections.Counter()
for i in range(1, len(blocos), 3):
    cls, fid, corpo = blocos[i], blocos[i + 1], blocos[i + 2]
    tipos[cls] += 1
    if cls == "1":
        m = re.search(r"m_Name: (.*)", corpo); go_nome[fid] = m.group(1).strip() if m else "?"
        m = re.search(r"m_IsActive: (\d)", corpo); go_ativo[fid] = m.group(1) if m else "?"
    elif cls in ("4", "224"):
        g = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", corpo).group(1)
        p = re.search(r"m_Father: \{fileID: (-?\d+)\}", corpo).group(1)
        tr_go[fid] = g; tr_pai[fid] = p; go_tr[g] = fid
    elif cls == "33":
        m = re.search(r"guid: ([0-9a-f]{32})", corpo)
        if m: malha_guid[m.group(1)] += 1
    elif cls == "114":
        m = re.search(r"m_Script: \{fileID: \d+, guid: ([0-9a-f]{32})", corpo)
        if m: scripts[m.group(1)] += 1
    elif cls == "1001":
        tipos["prefab_instance"] += 1
filhos = collections.defaultdict(list)
for t, p in tr_pai.items(): filhos[p].append(t)
def nome(t): g = tr_go.get(t); return f"{go_nome.get(g,'?')} (ativo={go_ativo.get(g,'?')})"
def contar(t): return 1 + sum(contar(c) for c in filhos[t])
def mostrar(t, nivel, maxn):
    print("  " * nivel + f"- {nome(t)} [{contar(t)} objs]")
    if nivel < maxn:
        for c in filhos[t]: mostrar(c, nivel + 1, maxn)
for r in filhos["0"]:
    n = go_nome.get(tr_go.get(r), "")
    mostrar(r, 0, 3 if n == "Interiores" else 0)
# caminho do Carretel_v3 e de outras peças
for alvo in ("Carretel_v3", "Caixa_Fundo", "Foto_Equipe", "Carretel_Riscado"):
    for g, n in go_nome.items():
        if n == alvo:
            t = go_tr[g]; cam = []
            while t != "0": cam.append(go_nome[tr_go[t]]); t = tr_pai[t]
            print(alvo, "=>", "/".join(reversed(cam)))
# nomes de arquivo dos guids
metas = {}
for mp in glob.glob(r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\**\*.meta", recursive=True):
    try:
        for l in open(mp, encoding="utf-8", errors="ignore"):
            if l.startswith("guid:"): metas[l.split()[1]] = mp; break
    except OSError: pass
print("== malhas por asset:")
for g, c in malha_guid.most_common(): print(c, metas.get(g, g))
print("== scripts:")
for g, c in scripts.most_common(): print(c, metas.get(g, g))
print(dict(tipos))
