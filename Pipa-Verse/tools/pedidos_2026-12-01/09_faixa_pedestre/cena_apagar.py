# Item 9 (lote 01/12) — apaga da ReeloCity.unity (TEXTO do YAML, Unity fechado — lei 02/12) as 4 faixas velhas dos bairros:
#   ReeloCityBairros/Bairro_Arena/Mobiliario/Faixas_pedestre, Bairro_Parque/Faixas_pedestres,
#   Bairro_Praca/Sinalizacao_horizontal, Bairro_Centro/Faixas_pedestre.001
# Tira o documento do GameObject e de cada componente dele, e a linha do Transform no m_Children do pai. Recusa se: não achar
# exatamente 1 objeto no caminho, tiver filhos, for de prefab, ou se alguma outra parte da cena citar os fileIDs que saem.
# Uso: python cena_apagar.py [--aplicar]   (cópia de antes em antes/ReeloCity.unity)
import os, re, sys, shutil, hashlib
AQUI = os.path.dirname(os.path.abspath(__file__))
CENA = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Cenas\ReeloCity.unity"
ALVOS = ["ReeloCityBairros/Bairro_Arena/Mobiliario/Faixas_pedestre", "ReeloCityBairros/Bairro_Parque/Faixas_pedestres",
         "ReeloCityBairros/Bairro_Praca/Sinalizacao_horizontal", "ReeloCityBairros/Bairro_Centro/Faixas_pedestre.001"]
MALHAS = {"87643a2d1080fe2418aee2023e77fc63", "0f284d5ac7b42824db2a29ea6876b9ea", "80eb85c2ee6dbe94c902200308f9181c", "4fea52974e221d54892a75eee5141fab"}
dados = open(CENA, "rb").read()
h0 = hashlib.md5(dados).hexdigest()
txt = dados.decode("utf-8")
# documentos: (classe, id, início, fim)
cab = [(m.start(), int(m.group(1)), int(m.group(2)), m.group(3)) for m in re.finditer(r"^--- !u!(\d+) &(-?\d+)( stripped)?\r?$", txt, re.M)]
docs = {}
for k, (ini, cls, fid, st) in enumerate(cab):
    fim = cab[k + 1][0] if k + 1 < len(cab) else len(txt); docs[fid] = (cls, ini, fim, bool(st))
def corpo(fid): c, a, b, _ = docs[fid]; return txt[a:b]
nome_go = {}; trans_go = {}; go_trans = {}; pai = {}; filhos = {}
for fid, (cls, a, b, st) in docs.items():
    if cls == 1 and not st:
        m = re.search(r"^  m_Name: (.*)$", txt[a:b], re.M); nome_go[fid] = m.group(1).strip() if m else ""
    elif cls in (4, 224) and not st:
        c = txt[a:b]; g = int(re.search(r"m_GameObject: \{fileID: (-?\d+)\}", c).group(1)); trans_go[fid] = g; go_trans[g] = fid
        pai[fid] = int(re.search(r"m_Father: \{fileID: (-?\d+)\}", c).group(1))
        filhos[fid] = [int(x) for x in re.findall(r"^  - \{fileID: (-?\d+)\}", c.split("m_Children:")[1].split("m_Father")[0], re.M)] if "m_Children:" in c else []
def caminho(t):
    p = []
    while t and t in trans_go: p.append(nome_go.get(trans_go[t], "?")); t = pai.get(t, 0)
    return "/".join(reversed(p))
sai = []; relat = []; ok = True
for alvo in ALVOS:
    folha = alvo.split("/")[-1]
    achados = [t for t, g in trans_go.items() if nome_go.get(g) == folha and caminho(t) == alvo]
    if len(achados) != 1: relat.append("%s: achados %d -> RECUSA" % (alvo, len(achados))); ok = False; continue
    t = achados[0]; g = trans_go[t]; cg = corpo(g)
    comps = [int(x) for x in re.findall(r"component: \{fileID: (-?\d+)\}", cg)]
    if filhos[t]: relat.append("%s: tem filhos -> RECUSA" % alvo); ok = False; continue
    if re.search(r"m_PrefabInstance: \{fileID: [1-9]", cg): relat.append("%s: de prefab -> RECUSA" % alvo); ok = False; continue
    guids = set(re.findall(r"guid: ([0-9a-f]{32})", "".join(corpo(c) for c in comps)))
    relat.append("%s: GO %d, componentes %s (classes %s), guids %s, pai %d" % (alvo, g, comps, [docs[c][0] for c in comps], sorted(guids), pai[t]))
    if not (guids & MALHAS): relat.append("   RECUSA: malha não é a Recortes/Bairro_* esperada"); ok = False; continue
    sai.append((alvo, g, t, comps, pai[t]))
ids_sai = {x for _, g, t, comps, _ in sai for x in [g] + comps}
# ninguém mais cita esses fileIDs (fora dos próprios documentos e da linha m_Children do pai)
for fid in ids_sai:
    ref = [o for o, (c, a, b, st) in docs.items() if o not in ids_sai and re.search(r"fileID: %d\}" % fid, txt[a:b])]
    pais = {p for _, _, t, _, p in sai}
    ref = [o for o in ref if not (o in pais and fid in [t for _, _, t, _, _ in sai])]
    if ref: relat.append("RECUSA: fileID %d citado por %s" % (fid, ref[:5])); ok = False
print("\n".join(relat)); print("md5 antes", h0)
if not ok: sys.exit("RECUSADO (nada alterado)")
cortes = sorted([(docs[f][1], docs[f][2]) for f in ids_sai])
partes = []; pos = 0
for a, b in cortes: partes.append(txt[pos:a]); pos = b
novo = "".join(partes) + txt[pos:]
for alvo, g, t, comps, p in sai:
    # tira "  - {fileID: t}" do m_Children do pai (o documento do pai foi deslocado: procura de novo)
    m = re.search(r"^--- !u!4 &%d\r?$" % p, novo, re.M); a = m.start(); b = novo.find("\n--- !u!", a + 1)
    c = novo[a:b]; c2, n = re.subn(r"^  - \{fileID: %d\}\r?\n" % t, "", c, count=1, flags=re.M)
    assert n == 1, (alvo, "linha no m_Children do pai não achada")
    novo = novo[:a] + c2 + novo[b:]
print("documentos tirados:", len(cortes), "| bytes %d -> %d" % (len(txt), len(novo)))
if "--aplicar" in sys.argv:
    copia = os.path.join(AQUI, "antes", "ReeloCity.unity")
    if not os.path.exists(copia): shutil.copyfile(CENA, copia)
    if hashlib.md5(open(CENA, "rb").read()).hexdigest() != h0: sys.exit("RECUSADO: a cena mudou durante a conta")
    open(CENA, "wb").write(novo.encode("utf-8")); print("GRAVADO md5", h0, "->", hashlib.md5(open(CENA, "rb").read()).hexdigest())
