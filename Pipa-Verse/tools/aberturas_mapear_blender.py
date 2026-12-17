# Mapeia TODAS as janelas e portas da cidade (03/10/2026) -> tools/aberturas.json
# Janela = caixa de vidro (material vidro_*), faces soltas agrupadas por contato. Porta = caixa fina de madeira/liso com
# 1,8–2,6 m de altura, 0,7–1,6 m de largura, base no piso de um bloco da casa, sem vidro dentro.
# Cada abertura: casa, tipo, centro, largura, altura, eixo fino (x|y), direcao para fora (+1/-1), piso.
# Classe da casa: loja (tools/toldos_lojas.json), predio (altura > 5,5 m) ou casa. Roda via tools/bl.sh.
import bpy, json, os, math, collections, time
import numpy as np

T0 = time.time(); RAIZ = r"D:\Pipa Verse\Pipa-Verse"; T = os.path.join(RAIZ, "tools")
B = {b["n"]: b for b in json.load(open(os.path.join(T, "blocos_colisao.json"), encoding="utf-8-sig"))}
LOJAS = {L["casa"] for L in json.load(open(os.path.join(T, "toldos_lojas.json"), encoding="utf-8"))} | {"Casa_G121", "Casa_G122"}


def caixas_faces(ob):
    me = ob.data; nf = len(me.polygons)
    if nf == 0: return None
    M = np.array(ob.matrix_world)
    co = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3) @ M[:3, :3].T + M[:3, 3]
    lv = np.empty(len(me.loops), np.int32); me.loops.foreach_get("vertex_index", lv); lt = np.empty(nf, np.int32); me.polygons.foreach_get("loop_total", lt)
    fl = np.repeat(np.arange(nf), lt); P = co[lv]
    mn = np.full((nf, 3), 9e9, np.float32); mx = np.full((nf, 3), -9e9, np.float32)
    for k in range(3): np.minimum.at(mn[:, k], fl, P[:, k]); np.maximum.at(mx[:, k], fl, P[:, k])
    return mn, mx


def agrupar(mn, mx, folga=0.03):
    """união de faces cujas caixas se tocam (folga); devolve rótulo por face"""
    n = len(mn); pai = np.arange(n)
    def ach(a):
        while pai[a] != a: pai[a] = pai[pai[a]]; a = pai[a]
        return a
    for i in range(n):
        toca = np.nonzero((mn[i] <= mx + folga).all(1) & (mx[i] >= mn - folga).all(1))[0]
        ri = ach(i)
        for j in toca:
            if j > i:
                rj = ach(j)
                if rj != ri: pai[rj] = ri
    return np.array([ach(i) for i in range(n)])


def caixas_grupos(mn, mx, lab):
    out = {}
    for g in np.unique(lab):
        s = lab == g; out[int(g)] = (mn[s].min(0), mx[s].max(0), int(s.sum()))
    return out


aberturas = []; stats = collections.Counter()
for col in bpy.data.collections["Casas"].children:
    e = next((o for o in col.objects if o.type == 'EMPTY'), None)
    if not e or not e.get("blocos"): continue
    bl = [B[b] for b in e["blocos"].split(",") if b in B]
    if not bl or max(max(b["sx"], b["sz"]) for b in bl) < 2.5: continue
    piso = min(b["y"] - b["sy"] / 2 for b in bl); topo = max(b["y"] + b["sy"] / 2 for b in bl); H = topo - piso
    if H < 2.2: continue
    pisos = sorted({round(b["y"] - b["sy"] / 2, 2) for b in bl} | {round(b["y"] + b["sy"] / 2, 2) for b in bl})
    cx, cy = float(np.mean([b["x"] for b in bl])), float(np.mean([b["z"] for b in bl]))
    classe = "loja" if col.name in LOJAS else ("predio" if H > 5.5 else "casa")
    janelas = []
    for ob in col.objects:
        if ob.type != 'MESH' or "Vidros" not in ob.name: continue
        r = caixas_faces(ob)
        if r is None: continue
        mn, mx = r; lab = agrupar(mn, mx)
        for g, (a, b_, nfc) in caixas_grupos(mn, mx, lab).items():
            d = b_ - a
            if d[2] < 0.3 or max(d[0], d[1]) < 0.3: continue
            fino = 0 if d[0] < d[1] else 1; larg = float(d[1 - fino]); alt = float(d[2]); c = (a + b_) / 2
            fora = 1 if (c[fino] - (cx, cy)[fino]) >= 0 else -1
            janelas.append({"casa": col.name, "classe": classe, "tipo": "janela", "cx": float(c[0]), "cy": float(c[1]), "cz": float(c[2]), "largura": larg, "altura": alt, "eixo": "xy"[fino], "fora": fora, "espessura": float(d[fino]), "faces": nfc})
    portas = []
    for ob in col.objects:
        if ob.type != 'MESH' or not any(k in ob.name for k in ("Madeira", "Liso", "Metal")) or "Escada" in ob.name: continue
        r = caixas_faces(ob)
        if r is None: continue
        mn, mx = r; lab = agrupar(mn, mx)
        for g, (a, b_, nfc) in caixas_grupos(mn, mx, lab).items():
            d = b_ - a
            if not (1.8 <= d[2] <= 2.7): continue
            fino = 0 if d[0] < d[1] else 1
            if d[fino] > 0.3 or not (0.7 <= d[1 - fino] <= 1.7): continue
            if not any(abs(a[2] - p) < 0.3 for p in pisos): continue
            c = (a + b_) / 2
            if any(abs(j["cx"] - c[0]) < 0.6 and abs(j["cy"] - c[1]) < 0.6 and abs(j["cz"] - c[2]) < 1.2 for j in janelas): continue   # é uma janela alta
            fora = 1 if (c[fino] - (cx, cy)[fino]) >= 0 else -1
            portas.append({"casa": col.name, "classe": classe, "tipo": "porta", "cx": float(c[0]), "cy": float(c[1]), "cz": float(c[2]), "largura": float(d[1 - fino]), "altura": float(d[2]), "eixo": "xy"[fino], "fora": fora, "espessura": float(d[fino]), "faces": nfc, "obj": ob.name, "mat": ob.data.materials[0].name if ob.data.materials else ""})
    # portas duplicadas no mesmo lugar (dois materiais): fica a mais larga
    portas.sort(key=lambda p: -p["largura"]); unicas = []
    for p in portas:
        if not any(abs(p["cx"] - q["cx"]) < 0.5 and abs(p["cy"] - q["cy"]) < 0.5 and abs(p["cz"] - q["cz"]) < 0.8 for q in unicas): unicas.append(p)
    aberturas += janelas + unicas
    stats[(classe, "janelas")] += len(janelas); stats[(classe, "portas")] += len(unicas); stats[(classe, "casas")] += 1
json.dump(aberturas, open(os.path.join(T, "aberturas.json"), "w", encoding="utf-8"), indent=1)
print("aberturas:", len(aberturas), dict(stats))
print("larguras janela:", collections.Counter(round(a["largura"], 1) for a in aberturas if a["tipo"] == "janela").most_common(6), "| alturas:", collections.Counter(round(a["altura"], 1) for a in aberturas if a["tipo"] == "janela").most_common(6))
print("portas por material:", collections.Counter(a["mat"][:22] for a in aberturas if a["tipo"] == "porta").most_common(8), "| larguras:", collections.Counter(round(a["largura"], 1) for a in aberturas if a["tipo"] == "porta").most_common(5))
print("casas sem porta:", [c for c in {a["casa"] for a in aberturas} if not any(a["tipo"] == "porta" and a["casa"] == c for a in aberturas)][:15])
print(f"{time.time()-T0:.0f}s")
