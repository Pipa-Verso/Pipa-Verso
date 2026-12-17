# Item 4 (lote 01/12/2026, opção (a)): APAGA o quarto antigo da casa do jogador (Interior_casa da cidade). O quarto do jogador
# passou a ser um só, o da cena Quarto (Interior_prologo_crianca). Fica a garagem (Garagem_*), a parede com a porta
# (Parede_Porta, Porta / Sketchfab_model.001) e os pontos entrada/porta/luz_garagem.
#
# Edita o TEXTO da cena (sem abrir a cidade no Unity, que come a RAM): tira os blocos do GameObject, dos componentes e de toda a
# subárvore, e a linha do filho no m_Children do pai. Antes de gravar confere que nenhum outro bloco aponta para o que sai.
# Guarda tudo o que saiu em <saida>/<cena>.apagado.txt (dá para desfazer à mão). Só roda com o editor fora da cena (trava).
#
# Uso: python apagar_quarto_casa.py <cena.unity> casa|setor [--gravar]
#   casa  = a fonte/núcleo ReeloCity.unity: filhos de Interiores/Interior_casa/cena + Interior_casa/luz_quarto
#   setor = Perto_x_y.unity: raízes da cena com o nome da lista e a posição dentro do antigo quarto (x −803,4…−799,9, y 299…304,
#           z −743,8…−739,8; a casa fica a ~300 m de altura, longe de tudo)
import re, sys, os, collections

QUARTO = {
    "PipaRealista_Pipa_Parede", "Espelho", "Espelho_Moldura", "GuardaRoupa", "GuardaRoupa_Divisao", "GuardaRoupa_Puxador0",
    "GuardaRoupa_Puxador1", "Lapis", "Prateleira", "Bola", "Teto", "Banquinho", "Parede_Frente", "Parede_Fundo", "Parede_Direita",
    "Rodape_Frente", "Rodape_Fundo", "Rodape_Direita", "Mesa_Pe0", "Mesa_Pe1", "Mesa_Pe2", "Mesa_Pe3", "Mesa_Tampo", "Lampada_Teto",
    "Fio_Teto", "Piso", "Cama_Solteiro_Abajur", "Janela",
    # no setor a cama e a janela chegam com o nome do nó de dentro do glb
    "Sketchfab_model.003", "RootNode",
}
COMECO = ("Bau_", "Caderno_")

def do_quarto(nome): return nome in QUARTO or nome.startswith(COMECO)

cena, modo = sys.argv[1], sys.argv[2]
gravar = "--gravar" in sys.argv
saida = os.path.dirname(os.path.abspath(__file__))
raw = open(cena, "rb").read()
txt = raw.decode("utf-8")
cab = list(re.finditer(r"^--- !u!(\d+) &(-?\d+).*$", txt, flags=re.M))
blocos = {}   # fid -> (classe, ini, fim)
for i, m in enumerate(cab):
    fim = cab[i + 1].start() if i + 1 < len(cab) else len(txt)
    blocos[m.group(2)] = (m.group(1), m.start(), fim)
def corpo(fid): c, a, b = blocos[fid]; return txt[a:b]

nome, comps, trgo, gotr, pai, filhos, pos = {}, {}, {}, {}, {}, collections.defaultdict(list), {}
for fid, (c, a, b) in blocos.items():
    s = txt[a:b]
    if c == "1":
        m = re.search(r"m_Name: (.*)", s); nome[fid] = m.group(1).strip() if m else ""
        comps[fid] = re.findall(r"component: \{fileID: (-?\d+)\}", s)
    elif c in ("4", "224"):
        g = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", s); p = re.search(r"m_Father: \{fileID: (-?\d+)\}", s)
        if not g or not p: continue
        trgo[fid] = g.group(1); gotr[g.group(1)] = fid; pai[fid] = p.group(1); filhos[p.group(1)].append(fid)
        m = re.search(r"m_LocalPosition: \{x: ([-\d.e]+), y: ([-\d.e]+), z: ([-\d.e]+)\}", s)
        pos[fid] = tuple(float(v) for v in m.groups()) if m else (0, 0, 0)

def tr_por_caminho(*nomes):
    for t in [t for t, p in pai.items() if p == "0" or True]:
        pass
    alvos = [t for t in trgo if nome.get(trgo[t]) == nomes[-1]]
    for t in alvos:
        ok, u = True, t
        for n in reversed(nomes):
            if u == "0" or nome.get(trgo.get(u)) != n: ok = False; break
            u = pai.get(u, "0")
        if ok: return t
    return None

raizes = []   # transforms a apagar (cada um com a subárvore)
if modo == "casa":
    cena_t = tr_por_caminho("Interiores", "Interior_casa", "cena")
    sala_t = tr_por_caminho("Interiores", "Interior_casa")
    if cena_t is None or sala_t is None: sys.exit("ERRO: Interiores/Interior_casa/cena não achado")
    raizes = [t for t in filhos[cena_t] if do_quarto(nome[trgo[t]])]
    raizes += [t for t in filhos[sala_t] if nome[trgo[t]] == "luz_quarto"]
else:
    # as peças ficam soltas debaixo da raiz única "Perto_x_y" (posição local = mundo, a raiz fica na origem)
    for t in [c for r in filhos["0"] if pos[r] == (0.0, 0.0, 0.0) for c in filhos[r]]:
        x, y, z = pos[t]
        if do_quarto(nome[trgo[t]]) and -803.4 <= x <= -799.9 and 299 <= y <= 304 and -743.8 <= z <= -739.8: raizes.append(t)

apagar = set()
def juntar(t):
    g = trgo[t]
    apagar.add(g); apagar.update(comps.get(g, []))
    for c in filhos[t]: juntar(c)
for t in raizes: juntar(t)
apagar = {f for f in apagar if f in blocos}

# ninguém de fora pode apontar para o que sai (a não ser o m_Children do pai, que é ajustado)
refs = collections.Counter()
pais = {pai[t] for t in raizes}
for fid, (c, a, b) in blocos.items():
    if fid in apagar: continue
    s = txt[a:b]
    for f in re.findall(r"fileID: (-?\d+)", s):
        if f in apagar and not (fid in pais and f in raizes): refs[(fid, nome.get(trgo.get(fid, fid), fid), f)] += 1
# a raiz do setor (SetorConteudo) lista os renderizadores da cena: ajustada abaixo (lista e "inicio" da célula única)
setor_cont = sorted({fid for fid, _, _ in refs if "PipaVerse.Mundo.SetorConteudo" in corpo(fid)})
for k in list(refs):
    if k[0] in setor_cont: del refs[k]
for fid in setor_cont:
    m = re.search(r"\n  inicio: ([0-9a-f]*)\n", corpo(fid))
    if not m or len(m.group(1)) != 16: sys.exit("ERRO: SetorConteudo com mais de uma célula (inicio): ajuste manual")
print(f"{os.path.basename(cena)} ({modo}): {len(raizes)} raízes, {len(apagar)} blocos a apagar")
print("raízes:", sorted(nome[trgo[t]] for t in raizes))
if refs:
    print("ERRO: referências de fora para o que sai:"); [print(" ", k, n) for k, n in list(refs.items())[:30]]; sys.exit(1)
if not gravar: print("(simulação; use --gravar)"); sys.exit(0)

# monta o texto novo: tira os blocos e as linhas do filho nos pais
partes, desfeito, ultimo = [], [], 0
for fid, (c, a, b) in sorted(blocos.items(), key=lambda kv: kv[1][1]):
    if fid in apagar:
        partes.append(txt[ultimo:a]); desfeito.append(txt[a:b]); ultimo = b
partes.append(txt[ultimo:])
novo = "".join(partes)
for p in pais:
    for t in raizes:
        if pai[t] != p: continue
        linha = f"  - {{fileID: {t}}}\n"
        i = novo.find(f"--- !u!4 &{p}")
        if i < 0: i = novo.find(f"--- !u!224 &{p}")
        j = novo.find(linha, i); k = novo.find("\n---", i)
        if j < 0 or (k >= 0 and j > k): sys.exit(f"ERRO: filho {t} não achado no m_Children de {p}")
        novo = novo[:j] + novo[j + len(linha):]
        desfeito.append(f"# m_Children de {p}: {linha}")
for fid in setor_cont:
    i = novo.find(f"--- !u!114 &{fid}"); k = novo.find("\n---", i + 5); k = len(novo) if k < 0 else k
    bloco = novo[i:k]
    a = bloco.index("\n  renderers:\n") + len("\n  renderers:\n")
    linhas = bloco[a:].split("\n")
    lista = [l for l in linhas if l.startswith("  - {fileID: ")]
    resto = linhas[len(lista):]
    fica = [l for l in lista if re.search(r"fileID: (-?\d+)", l).group(1) not in apagar]
    ini_velho = re.search(r"\n  inicio: ([0-9a-f]*)\n", bloco).group(1)
    ini_novo = "00000000" + len(fica).to_bytes(4, "little").hex()
    if int.from_bytes(bytes.fromhex(ini_velho[8:]), "little") != len(lista): sys.exit("ERRO: inicio não bate com a lista de renderers")
    cab_r = bloco[:a].replace(f"\n  inicio: {ini_velho}\n", f"\n  inicio: {ini_novo}\n")
    bloco2 = (cab_r + "\n".join(fica + resto)) if fica else (cab_r[:-1] + " []\n" + "\n".join(l for l in resto if l))
    desfeito.append(f"# SetorConteudo {fid}: renderers {len(lista)} -> {len(fica)}, inicio {ini_velho} -> {ini_novo}\n")
    novo = novo[:i] + bloco2 + novo[k:]
novo = re.sub(r"  m_Children:\n(?!  - )", "  m_Children: []\n", novo)   # pai que ficou sem filho: lista vazia no YAML do Unity
open(os.path.join(saida, os.path.basename(cena) + ".apagado.txt"), "w", encoding="utf-8", newline="").write("".join(desfeito))
open(cena, "wb").write(novo.encode("utf-8"))
print(f"gravado: {len(raw)} -> {len(novo.encode('utf-8'))} bytes; o que saiu em {os.path.basename(cena)}.apagado.txt")
