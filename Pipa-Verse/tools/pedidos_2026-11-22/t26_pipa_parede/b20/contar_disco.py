# -*- coding: utf-8 -*-
# T26 b20 (24/11/2026) — CONTAGEM FORA DO UNITY, SÓ LEITURA: quantos MeshCollider há hoje, no disco, dentro das Guarnicao_*_janela
# das cenas Perto_*.unity (YAML de texto). Prova independente do antes/depois do t26_guarnicoes_colisor_desfazer.cs.
# Não edita nada: abre as cenas em modo leitura e grava só b20/guarnicoes_contagem_disco.txt (ou o arquivo dado em --saida).
#   python contar_disco.py                 # as cenas do projeto (Assets/PipaVerse/Gerado/Cidade/Setores/Perto_*.unity)
#   python contar_disco.py --pasta PASTA   # outra pasta com Perto_*.unity (ex.: a cópia rodada_b19_resultados/cenas_D_depois_2026-11-24)
#   python contar_disco.py --saida ARQ     # outro arquivo de saída (ex.: guarnicoes_contagem_disco_depois.txt, depois do desfazer)
# "NOSSO" = o que o t26_guarnicoes_colisor_aplicar.cs pôs: MeshCollider (!u!64) num objeto FILHO de uma Guarnicao_*_janela cuja
# m_Mesh é a mesma m_Mesh do MeshFilter (!u!33) do MESMO objeto. Qualquer outro colisor dentro da guarnição é listado à parte.
import os, sys, re, io, glob, hashlib, datetime, collections
RAIZ = r"D:\Pipa Verse\Pipa-Verse"; AQUI = os.path.dirname(os.path.abspath(__file__))
PASTA = os.path.join(RAIZ, r"PipaVerse-Unity63\Assets\PipaVerse\Gerado\Cidade\Setores"); SAIDA = os.path.join(AQUI, "guarnicoes_contagem_disco.txt")
LISTA = os.path.join(RAIZ, r"tools\pedidos_2026-11-22\rodada_b19_resultados\cenas_alteradas_D.txt")
a = sys.argv[1:]
while a:
    if a[0] == "--pasta" and len(a) > 1: PASTA = a[1]; a = a[2:]
    elif a[0] == "--saida" and len(a) > 1: SAIDA = a[1]; a = a[2:]
    else: print("uso: python contar_disco.py [--pasta PASTA] [--saida ARQ]   (só leitura das cenas)"); sys.exit(2)
COLISORES = {"64": "MeshCollider", "65": "BoxCollider", "135": "SphereCollider", "136": "CapsuleCollider"}
CAB = re.compile(rb"^--- !u!(\d+) &(-?\d+)( stripped)?\r?$", re.M)


def campo(b, nome):
    m = re.search(rb"^\s*" + nome + rb": (.*?)\r?$", b, re.M); return m.group(1).decode("utf-8", "replace") if m else None


def fid(s):
    m = re.search(r"fileID: (-?\d+)", s or ""); return m.group(1) if m else None


def cena(p):
    d = open(p, "rb").read()
    if not d.startswith(b"%YAML"): return None, hashlib.md5(d).hexdigest()
    if b"Guarnicao_" not in d: return {"g": 0}, hashlib.md5(d).hexdigest()
    cabs = list(CAB.finditer(d)); go = {}; tr = {}; tr_de = {}; mf = {}; col = collections.defaultdict(list)
    for i, m in enumerate(cabs):
        tipo = m.group(1).decode(); ident = m.group(2).decode(); b = d[m.end():cabs[i + 1].start() if i + 1 < len(cabs) else len(d)]
        if tipo == "1": go[ident] = (campo(b, b"m_Name"), campo(b, b"m_Layer"))
        elif tipo in ("4", "224"): g = fid(campo(b, b"m_GameObject")); tr[ident] = (g, fid(campo(b, b"m_Father"))); tr_de[g] = ident
        elif tipo == "33": mf[fid(campo(b, b"m_GameObject"))] = campo(b, b"m_Mesh")
        elif tipo in COLISORES: col[fid(campo(b, b"m_GameObject"))].append((COLISORES[tipo], campo(b, b"m_Mesh")))
    filhos = collections.defaultdict(list)
    for t, (g, pai) in tr.items():
        if pai and pai != "0" and pai in tr: filhos[tr[pai][0]].append(g)
    r = {"g": 0, "nossos": 0, "outros": [], "com": 0, "onde": collections.Counter(), "camadas": collections.Counter(), "malhas": set()}
    for g, (nome, camada) in go.items():
        if not nome or not nome.startswith("Guarnicao_") or not nome.endswith("_janela"): continue
        r["g"] += 1; tem = 0; pilha = [(g, 0)]; cam_irmaos = {}
        for f in filhos[g]: cam_irmaos[go[f][0]] = go[f][1]
        while pilha:
            x, prof = pilha.pop()
            for tp, malha in col.get(x, []):
                if tp == "MeshCollider" and prof > 0 and x in mf and malha == mf[x]:
                    r["nossos"] += 1; tem += 1; r["onde"][go[x][0]] += 1; r["malhas"].add(malha)
                    r["camadas"]["colisor em %s camada %s | LOD0 %s | guarnição (pai) %s" % (go[x][0], go[x][1], cam_irmaos.get("LOD0", "-"), camada)] += 1
                else: r["outros"].append("%s / %s [%s]" % (nome, go[x][0], tp))
            for f in filhos[x]: pilha.append((f, prof + 1))
        r["com"] += 1 if tem else 0
    return r, hashlib.md5(d).hexdigest()


S = []
def L(s=""): print(s); S.append(s)
L("T26 b20 — contagem no DISCO (python, só leitura do YAML) em %s" % datetime.datetime.now().strftime("%d/%m/%Y %H:%M:%S"))
L("pasta: %s" % PASTA)
alvo = [os.path.basename(l.strip()) for l in io.open(LISTA, encoding="utf-8", errors="replace") if l.strip()] if os.path.exists(LISTA) else []
arqs = sorted(glob.glob(os.path.join(PASTA, "Perto_*.unity"))); tot = collections.Counter(); binarias = []; fora = []; camadas = collections.Counter(); onde = collections.Counter()
L("cenas Perto_*.unity na pasta: %d; cenas da lista do _aplicar (cenas_alteradas_D.txt): %d" % (len(arqs), len(alvo)))
L(""); L("cena; md5; guarnições de janela; guarnições com colisor nosso; MeshCollider NOSSOS; outros colisores dentro da guarnição")
for p in arqs:
    r, h = cena(p); n = os.path.basename(p)
    if r is None: binarias.append(n); continue
    if r["g"] == 0: continue
    if n not in alvo: fora.append(n)
    tot["cenas"] += 1; tot["g"] += r["g"]; tot["com"] += r["com"]; tot["nossos"] += r["nossos"]; tot["outros"] += len(r["outros"]); camadas.update(r["camadas"]); onde.update(r["onde"])
    L("%s; %s; %d; %d; %d; %d" % (n, h, r["g"], r["com"], r["nossos"], len(r["outros"])))
    for o in r["outros"][:20]: L("    OUTRO (não é nosso): " + o)
L("")
L("TOTAL: %d cenas com guarnição de janela; %d guarnições; %d com colisor nosso; MeshCollider NOSSOS %d; outros colisores %d" % (tot["cenas"], tot["g"], tot["com"], tot["nossos"], tot["outros"]))
L("objeto que carrega o colisor nosso (nome: quantos): " + ("; ".join("%s: %d" % kv for kv in sorted(onde.items())) or "nenhum"))
L("camadas (m_Layer) onde há colisor nosso — serve para saber a que camada devolver:")
for k, v in sorted(camadas.items(), key=lambda kv: -kv[1]): L("    %4d × %s" % (v, k))
L("cenas com guarnição FORA da lista do _aplicar: %s" % (", ".join(fora) or "nenhuma"))
L("cenas da lista que não estão na pasta: %s" % (", ".join(sorted(set(alvo) - {os.path.basename(p) for p in arqs})) or "nenhuma"))
L("cenas em BINÁRIO (não dá para ler fora do Unity): %s" % (", ".join(binarias) or "nenhuma — todas em YAML de texto"))
io.open(SAIDA, "w", encoding="utf-8", newline="\n").write("\n".join(S) + "\n")
