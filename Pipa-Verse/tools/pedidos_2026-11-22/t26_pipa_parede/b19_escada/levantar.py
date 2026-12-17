# -*- coding: utf-8 -*-
# T26 b19_escada (24/11/2026): levantamento SÓ LEITURA, no disco (cenas .unity em YAML), dos objetos "EscadaMao".
# Não abre o Unity e não grava nada fora desta pasta.   python levantar.py  ->  levantamento.txt
import os, re, io, glob, collections
P = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse"
AQUI = os.path.dirname(os.path.abspath(__file__))
CENAS = sorted(glob.glob(os.path.join(P, "Gerado", "Cidade", "Setores", "*.unity"))) + [os.path.join(P, "Gerado", "Cidade", "ReeloCity.unity"), os.path.join(P, "Cenas", "ReeloCity.unity")]
COL = {"64": "MeshCollider", "65": "BoxCollider", "135": "SphereCollider", "136": "CapsuleCollider"}
cab = re.compile(r"^--- !u!(\d+) &(-?\d+)")
linhas = []; tot = collections.Counter(); porTipoCena = collections.defaultdict(collections.Counter); exemplos = {}; camadas = collections.Counter(); nomesPais = collections.Counter()
for cam in CENAS:
    txt = io.open(cam, encoding="utf-8", errors="replace").read()
    if "EscadaMao" not in txt: continue
    docs = re.split(r"(?m)^(?=--- !u!)", txt)
    go = {}; tr_de_go = {}; pai = {}; go_de_tr = {}; filhos = collections.defaultdict(list); cols = collections.defaultdict(list); malha = {}; lodg = set(); fora = 0
    for d in docs:
        m = cab.match(d)
        if not m:
            continue
        tipo, fid = m.group(1), m.group(2)
        if tipo == "1":
            n = re.search(r"(?m)^  m_Name: (.*)$", d); l = re.search(r"(?m)^  m_Layer: (\d+)", d); st = re.search(r"(?m)^  m_StaticEditorFlags: (\d+)", d)
            go[fid] = (n.group(1).strip() if n else "", int(l.group(1)) if l else -1, int(st.group(1)) if st else -1)
        elif tipo == "4":
            g = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", d); f = re.search(r"m_Father: \{fileID: (-?\d+)\}", d)
            if g: tr_de_go[g.group(1)] = fid; go_de_tr[fid] = g.group(1); pai[fid] = f.group(1) if f else "0"
        elif tipo in COL:
            g = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", d); t = re.search(r"m_IsTrigger: (\d)", d); e = re.search(r"m_Enabled: (\d)", d)
            if g: cols[g.group(1)].append(COL[tipo] + ("(gatilho)" if t and t.group(1) == "1" else "") + ("(desligado)" if e and e.group(1) == "0" else ""))
        elif tipo == "33":
            g = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", d); me = re.search(r"m_Mesh: \{fileID: (-?\d+)(?:, guid: ([0-9a-f]+))?", d)
            if g and me: malha[g.group(1)] = (me.group(2) or "cena") + ":" + me.group(1)
        elif tipo == "205":
            g = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", d)
            if g: lodg.add(g.group(1))
        elif "EscadaMao" in d: fora += 1
    for t, p in pai.items(): filhos[p].append(t)
    def desc(g):
        out = [g]; pilha = [tr_de_go.get(g)]
        while pilha:
            t = pilha.pop()
            for f in filhos.get(t, []):
                if f in go_de_tr: out.append(go_de_tr[f]); pilha.append(f)
        return out
    nome_cena = os.path.relpath(cam, P).replace("\\", "/")
    if fora: linhas.append("  AVISO %s: %d blocos que não são GameObject citam EscadaMao (prefab/override?)" % (nome_cena, fora))
    for g, (nome, camada, est) in go.items():
        if "EscadaMao" not in nome: continue
        tipo = "CASA (Casa_*_EscadaMao_*)" if re.match(r"Casa_.*_EscadaMao", nome) else "AGARRAR (EscadaMao_<id>)" if re.match(r"EscadaMao_\d+$", nome) else "RAIZ EscadasMao" if nome == "EscadasMao" else "OUTRO (" + re.sub(r"\d+", "#", nome) + ")"
        ds = desc(g); cs = [(go[x][0], c) for x in ds for c in cols.get(x, [])]
        tp = pai.get(tr_de_go.get(g), "0"); npai = go.get(go_de_tr.get(tp, ""), ("(raiz da cena)",))[0]
        tem = "COM colisor" if cs else "SEM colisor"
        tot[(tipo, tem)] += 1; porTipoCena[tipo][nome_cena.split("/")[-1].split("_")[0] if "Setores" in nome_cena else nome_cena] += 1; camadas[(tipo, camada)] += 1; nomesPais[(tipo, re.sub(r"\d+", "#", npai))] += 1
        fs = [go[x][0] for x in ds[1:]]
        linhas.append("%s | %s | %s | camada %d | static %d | pai %s | LODGroup %s | filhos %s | malhas %s | colisores %s" % (nome_cena, nome, tem, camada, est, npai, "sim" if g in lodg else "não", ",".join(fs) or "-", ",".join(sorted({malha[x] for x in ds if x in malha})) or "-", ",".join("%s:%s" % c for c in cs) or "-"))
res = ["LEVANTAMENTO EscadaMao nas cenas do disco (%d cenas lidas)" % len(CENAS), ""]
for k in sorted(tot): res.append("  %-34s %-12s %d" % (k[0], k[1], tot[k]))
res.append(""); res.append("por tipo de cena:")
for t in sorted(porTipoCena): res.append("  %-34s %s" % (t, dict(porTipoCena[t])))
res.append("camadas: " + ", ".join("%s camada %d: %d" % (k[0], k[1], v) for k, v in sorted(camadas.items())))
res.append("pais: " + ", ".join("%s <- %s: %d" % (k[0], k[1], v) for k, v in sorted(nomesPais.items())))
res.append(""); res += sorted(linhas)
io.open(os.path.join(AQUI, "levantamento.txt"), "w", encoding="utf-8").write("\n".join(res) + "\n")
print("\n".join(res[:14])); print(len(linhas), "linhas")
