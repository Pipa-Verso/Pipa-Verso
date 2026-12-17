# Item 10 (02/12): inventário dos membros esvaziados pelo i07b (Bairro_Parque/Calcada_externa + 9 Calcada_saida_*):
# visual (MeshFilter) e colisão (MeshCollider) de cada um, e quem mais na cena usa as mesmas malhas. Só lê.
import sys, os, re, pickle
sys.stdout.reconfigure(encoding="utf-8")
H = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, H)
import base
base.carregar(sys.argv[1] if len(sys.argv) > 1 else os.path.join(H, "..", "fonte.pkl"))
GO, MF, COL, G = base.GO, base.MF, base.COL, base.G
ASSETS = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/"

def caminho_guid(g):
    v = G.get(g) if g else None
    return v if isinstance(v, str) else (v[0] if v else None)

def tris(g, fid):
    p = caminho_guid(g)
    if not p or not p.endswith(".asset"): return "?"
    f = p if os.path.isabs(p) else ASSETS + p
    try:
        txt = open(f, encoding="utf-8", errors="replace").read()
    except OSError: return "?"
    m = re.search(r"m_IndexBuffer: ([0-9a-f]*)", txt); fmt = re.search(r"m_IndexFormat: (\d)", txt)
    if not m: return "?"
    return len(m.group(1)) // (8 if fmt and fmt.group(1) == "1" else 4) // 3

alvo = [k for k, g in GO.items() if g["nome"] == "Calcada_externa" or g["nome"].startswith("Calcada_saida_")]
usos_col = {}; usos_mf = {}
for c in COL:
    if c["cls"] == "64" and c.get("mesh"): usos_col.setdefault(c["mesh"], []).append(c["go"])
for go, m in MF.items(): usos_mf.setdefault(m, []).append(go)
for k in alvo:
    g = GO[k]; mf = MF.get(k)
    print(f"{g['nome']:22s} ativo={g['ativo']} go={k}")
    if mf: print(f"   visual  {caminho_guid(mf[1])}#{mf[0]} tri={tris(mf[1], mf[0])}  (usada por {len(usos_mf.get(mf, []))} MeshFilter)")
    for c in COL:
        if c["go"] != k: continue
        if c["cls"] == "64":
            m = c.get("mesh"); outros = [GO[o]["nome"] for o in usos_col.get(m, []) if o != k]
            print(f"   colisor MeshCollider en={c['en']} {caminho_guid(m[1]) if m else None}#{m[0] if m else ''} tri={tris(m[1], m[0]) if m else '?'}  outros usuários: {outros[:5]}")
        else: print(f"   colisor cls={c['cls']} en={c['en']}")
