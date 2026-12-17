# Estima as texturas originais que as fichas dos NPCs puxam (peças do catálogo alto e baixo), pelo tamanho na build (lista do agente R).
import os, re, json, glob, collections
A = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse"
lista = r"D:/Pipa Verse/Pipa-Verse/tools/web/lista_imagens_gltf.txt"
tam = {}
for l in open(lista, encoding="utf-8"):
    c = l.rstrip("\n").split("\t")
    if c[0] == "grupo": continue
    tam[c[1].replace("Assets/PipaVerse/", "")] = (float(c[7].replace(",", ".")), c[5])
guid2path = {}
for pasta in ["AvatarProprio", "Personagens", "Resources/AvatarProprio"]:
    for m in glob.glob(os.path.join(A, pasta, "**/*.meta"), recursive=True):
        g = re.search(r"guid: ([0-9a-f]{32})", open(m, encoding="utf-8", errors="ignore").read(2000))
        if g: guid2path[g.group(1)] = os.path.relpath(m[:-5], A).replace("\\", "/")
def entradas(cat):
    t = open(cat, encoding="utf-8", errors="ignore").read()
    r = {}
    for m in re.finditer(r"- id: (\S+)\n(?:    .*\n)*?    caminho: (\S+)", t):
        r[m.group(1)] = m.group(2)
        r[m.group(1).split("/", 1)[-1]] = m.group(2)
    return r
alto = entradas(os.path.join(A, "Resources/AvatarProprio/Catalogo.asset"))
baixo = entradas(os.path.join(A, "Resources/AvatarProprio/Baixo/Catalogo.asset"))
cacheTex = {}
def texturas_peca(caminho):
    if caminho in cacheTex: return cacheTex[caminho]
    f = os.path.join(A, "Resources", caminho + ".asset")
    out = set()
    if os.path.exists(f):
        for g in set(re.findall(r"material: \{fileID: 2100000, guid: ([0-9a-f]{32})", open(f, encoding="utf-8", errors="ignore").read())):
            mp = guid2path.get(g)
            if not mp: continue
            for tg in re.findall(r"m_Texture: \{fileID: 2800000, guid: ([0-9a-f]{32})", open(os.path.join(A, mp), encoding="utf-8", errors="ignore").read()):
                tp = guid2path.get(tg)
                if tp: out.add(tp)
    cacheTex[caminho] = out
    return out
ids = collections.Counter()
for j in glob.glob(os.path.join(A, "Resources/GeniesNpcs/*.json")):
    try: d = json.load(open(j, encoding="utf-8-sig"))
    except Exception: continue
    for i in d.get("equippedAssetIds", []): ids[i] += 1
print("fichas", len(glob.glob(os.path.join(A, "Resources/GeniesNpcs/*.json"))), "peças distintas", len(ids))
for nome, cat, fallback in (("ALTO", alto, None), ("BAIXO (cai no alto se faltar)", baixo, alto)):
    texs = set(); falt = 0; noAlto = 0
    for i in ids:
        c = cat.get(i) or cat.get(i.split("/", 1)[-1])
        if c is None and fallback: c = fallback.get(i) or fallback.get(i.split("/", 1)[-1]); noAlto += c is not None
        if c is None: falt += 1; continue
        texs |= texturas_peca(c)
    mb = sum(tam.get(t, (0, ""))[0] for t in texs); semTam = sum(1 for t in texs if t not in tam)
    por = collections.defaultdict(float)
    for t in texs: por[os.path.dirname(t)] += tam.get(t, (0, ""))[0]
    print(f"{nome}: {len(texs)} texturas, {mb:.1f} MB (sem tamanho na lista: {semTam}), peças sem entrada {falt}, caíram no alto {noAlto}")
    for k, v in sorted(por.items(), key=lambda x: -x[1])[:6]: print(f"   {v:7.1f} MB  {k}")
