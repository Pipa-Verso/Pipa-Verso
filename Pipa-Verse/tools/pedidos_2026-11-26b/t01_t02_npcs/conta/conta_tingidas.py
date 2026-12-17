# -*- coding: utf-8 -*-
"""t01 (26/11/2026): conta, pelos dados do disco, as texturas tingidas (TingirRoupas) que os moradores pedem.

So leitura. Reproduz a chave do cache do TingirRoupas.Processar (albedo da peca | cor | tecido) e a do relevo
(normal | albedo | tecido | escala) para cada ficha (Resources/GeniesNpcs/<slug>.json + _visual.json), com as pecas do
catalogo BAIXO (o dos NPCs: MontadorAvatar.Montar(..., baixa=true)).
Uso: python -I conta_tingidas.py
"""
import json, os, re, sys, collections

ASSETS = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets"
NPCS = ASSETS + "/PipaVerse/Resources/GeniesNpcs"
PECAS = ASSETS + "/PipaVerse/Resources/AvatarProprio/Baixo/Pecas"
BAIXO = ASSETS + "/PipaVerse/AvatarProprio/Baixo"

# guid -> arquivo (materiais e texturas do catalogo baixo)
guid = {}
for pasta in ("Materiais", "Texturas"):
    for f in os.listdir(os.path.join(BAIXO, pasta)):
        if f.endswith(".meta"):
            t = open(os.path.join(BAIXO, pasta, f), encoding="utf-8", errors="ignore").read()
            m = re.search(r"guid: ([0-9a-f]{32})", t)
            if m: guid[m.group(1)] = os.path.join(BAIXO, pasta, f[:-5])

SHADER_LIT = "933532a4fcc9baf4fa0491de14d08ed7"   # conferido abaixo pelo nome no relatorio

GRUPOS = {"top": ["short", "polo", "shirt", "hoodie", "jacket", "sweater", "dress", "underwearTop", "tops", "top"],
          "baixo": ["pants", "shorts", "skirt", "bottoms", "underwearBottom"], "pe": ["shoes", "shoe", "boots"],
          "cabeca": ["hat", "cap"], "oculos": ["glasses"]}

def categoria(nome):
    i = nome.find("."); r = nome[i + 1:] if i >= 0 else nome
    j = r.find("-"); return r[:j] if j > 0 else r

def tecido_padrao(cat, nome):
    n = nome.lower(); tem = lambda *k: any(x in n for x in k)
    if cat in ("glasses", "earrings"): return None
    if cat in ("hoodie", "sweater"): return "trico" if tem("knit", "sweater", "cable", "cardigan") else "moletom"
    if cat == "jacket": return "couro" if tem("leather", "biker") else "jeans" if tem("denim", "jean") else "moletom"
    if cat in ("pants", "shorts"): return "jeans" if tem("denim", "jean") else "moletom" if tem("sweat", "jogger", "lounge") else "sarja"
    if cat == "skirt": return "jeans" if tem("denim", "jean") else "la"
    if cat == "shoes": return "couro" if tem("boot", "docs", "leather", "loafer", "uggs", "suede", "dress") else "lona"
    if cat in ("hat", "cap"): return "sarja"
    if cat in ("shirt", "short", "polo"): return "lona" if tem("button", "plaid", "flannel", "oxford", "polo") else "malha"
    return "malha"

def tintas(vis):
    out = []
    for s in vis or []:
        p = s.split("=")
        if len(p) != 2: continue
        v = p[1].strip(); tec = None
        if "@" in v: v, tec = v.split("@", 1); tec = tec.strip().lower(); v = v.strip()
        out.append((p[0].strip(), v, tec))
    return out

def achar(ts, cat):
    for t in ts:
        if t[0].lower() == cat.lower(): return t
    for t in ts:
        if t[0] in GRUPOS and cat.lower() in [c.lower() for c in GRUPOS[t[0]]]: return t
    return None

def mat_info(path):
    t = open(path, encoding="utf-8", errors="ignore").read()
    sh = re.search(r"m_Shader: \{fileID: \d+, guid: ([0-9a-f]+)", t)
    bm = re.search(r"- _BaseMap:\s*\n\s*m_Texture: \{fileID: \d+(?:, guid: ([0-9a-f]+))?", t)
    nm = re.search(r"- _BumpMap:\s*\n\s*m_Texture: \{fileID: \d+(?:, guid: ([0-9a-f]+))?", t)
    return (sh.group(1) if sh else None, bm.group(1) if bm and bm.group(1) else None, nm.group(1) if nm and nm.group(1) else None)

def pecas_da_ficha(js):
    ids = [a for a in json.loads(js)["equippedAssetIds"] if a.startswith("WardrobeGear/")]
    res = []
    for a in ids:
        f = os.path.join(PECAS, a.replace("/", "_") + ".asset")
        if not os.path.exists(f): continue
        t = open(f, encoding="utf-8").read()
        # partes (feminino) e partesMasculino: conta as duas (o corpo escolhe uma; a conta fica do lado de cima)
        for mg in re.findall(r"material: \{fileID: \d+, guid: ([0-9a-f]+)", t):
            if mg in guid: res.append((a, guid[mg]))
    return res

def chaves(slug):
    js = open(os.path.join(NPCS, slug + ".json"), encoding="utf-8").read()
    vp = os.path.join(NPCS, slug + "_visual.json")
    vis = json.load(open(vp, encoding="utf-8")).get("tintas") if os.path.exists(vp) else []
    ts = tintas(vis)
    alb, nrm = set(), set()
    for a, mat in pecas_da_ficha(js):
        sh, bm, nm = mat_info(mat)
        if sh != SHADER_LIT or bm is None or bm not in guid: continue      # pele/cabelo/olho: fosco, nao tingida
        tex = os.path.basename(guid[bm]); cat = categoria(tex)
        t = achar(ts, cat)
        tec = t[2] if t and t[2] else tecido_padrao(cat, tex)
        cor = t[1] if t and t[1] else None
        if tec is None and cor is None: continue
        alb.add((bm, cor or "-", tec))
        if nm and tec: nrm.add((nm, bm, tec))
    return alb, nrm

if __name__ == "__main__":
    fichas = sorted(f[:-5] for f in os.listdir(NPCS) if f.endswith(".json") and not f.endswith("_visual.json"))
    por = {s: chaves(s) for s in fichas}
    for s in fichas: print(f"{s:40s} tingidas {len(por[s][0])}  relevos {len(por[s][1])}")
    A = set().union(*[v[0] for v in por.values()]); N = set().union(*[v[1] for v in por.values()])
    print(f"TODAS as fichas: tingidas distintas {len(A)}, relevos distintos {len(N)}")
    json.dump({s: [sorted(map(list, v[0])), sorted(map(list, v[1]))] for s, v in por.items()},
              open(os.path.join(os.path.dirname(__file__), "chaves_por_ficha.json"), "w"), indent=0)
