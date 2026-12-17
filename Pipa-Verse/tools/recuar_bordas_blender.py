# Recuo das casas das beiras dos patamares (03/10/2026, Eduardo: "tem que ter passagem na frente; ninguém conseguiria entrar").
# Regra: toda casa fica a >= MARGEM m das beiras que descem (frente Y+ e lados X+/X- de cada patamar). Casas empurradas para
# dentro; se encostam em outra casa do mesmo piso, esta é empurrada também (cascata), até o fundo do patamar (Y- + 0,5).
# Escadarias de rua são obstáculos fixos. Move: Empty da casa (filhos vão junto), vasos no telhado, árvores atrás (até 8 m),
# blocos de colisão (json), aberturas.json. Postes que caírem dentro de casa vão para a frente dela. APLICA=False só mede.
import bpy, json, os, math, collections, time
from mathutils import Vector

T0 = time.time(); T = r"D:\Pipa Verse\Pipa-Verse\tools"
APLICA = True; MARGEM = 2.5; GAP = 0.05
B = json.load(open(os.path.join(T, "blocos_colisao.json"), encoding="utf-8-sig")); BD = {b["n"]: b for b in B}
AB = json.load(open(os.path.join(T, "aberturas.json"), encoding="utf-8"))
PAT = {13.0: (-40, 40, -110, -79.4), 9.0: (-85, 85, -79.5, -46), 6.0: (-85, 85, -46, 8), 3.0: (-85, 85, -14, 43)}
casas = {}
for col in bpy.data.collections["Casas"].children:
    e = next((o for o in col.objects if o.type == 'EMPTY'), None)
    if not e or not e.get("blocos"): continue
    bls = [BD[b] for b in e["blocos"].split(",") if b in BD]
    if not bls or max(max(b["sx"], b["sz"]) for b in bls) < 2.5: continue
    if not any(o.type == 'MESH' and ("Paredes" in o.name or "Tijolo" in o.name) for o in col.objects): continue   # degraus/veículos não
    piso = round(min(b["y"] - b["sy"] / 2 for b in bls), 1)
    if piso not in PAT or max(b["y"] + b["sy"] / 2 for b in bls) - piso < 2.2: continue
    casas[col.name] = dict(piso=piso, x0=min(b["x"] - b["sx"] / 2 for b in bls), x1=max(b["x"] + b["sx"] / 2 for b in bls),
                           y0=min(b["z"] - b["sz"] / 2 for b in bls), y1=max(b["z"] + b["sz"] / 2 for b in bls), e=e, bls=bls, dx=0.0, dy=0.0)
esc = []
for o in bpy.data.objects:
    if o.get("caminho_unity", "").startswith("EscadasBlender/") and o.type == 'MESH':
        pts = [o.matrix_world @ Vector(c) for c in o.bound_box]; esc.append((min(p.x for p in pts) - 1, max(p.x for p in pts) + 1, min(p.y for p in pts) - 1, max(p.y for p in pts) + 1))
def rect(c): return (c["x0"] + c["dx"], c["x1"] + c["dx"], c["y0"] + c["dy"], c["y1"] + c["dy"])
def sobrepoe(a, b, gap=GAP): return a[0] < b[1] + gap and a[1] > b[0] - gap and a[2] < b[3] + gap and a[3] > b[2] - gap
problemas = []
# 1) recuo pelas margens das beiras
for n, c in casas.items():
    X0, X1, Y0, Y1 = PAT[c["piso"]]
    if Y1 - c["y1"] < MARGEM: c["dy"] = -(MARGEM - (Y1 - c["y1"]))
    if c["x0"] - X0 < MARGEM: c["dx"] = MARGEM - (c["x0"] - X0)
    if X1 - c["x1"] < MARGEM: c["dx"] = -(MARGEM - (X1 - c["x1"]))
# 2) separacao de pares que se sobrepoem (eixo de menor penetracao), sempre afastando da beira; escadarias fixas
def dentro_pat(c, r):
    X0, X1, Y0, Y1 = PAT[c["piso"]]; return r[0] >= X0 + MARGEM - 1e-3 and r[1] <= X1 - MARGEM + 1e-3 and r[2] >= Y0 + 0.5 and r[3] <= Y1 - MARGEM + 1e-3
iter_ = 0; nomes = list(casas)
for iter_ in range(1, 301):
    mexeu = False
    for i, n in enumerate(nomes):
        c = casas[n]; r = rect(c)
        for m in nomes[i + 1:]:
            d = casas[m]
            if d["piso"] != c["piso"]: continue
            rd = rect(d)
            if not sobrepoe(r, rd): continue
            px = min(r[1], rd[1]) - max(r[0], rd[0]) + GAP; py = min(r[3], rd[3]) - max(r[2], rd[2]) + GAP
            if py <= px:   # separa em Y: quem esta mais atras (menor y) vai mais para tras
                tras, fr = (c, d) if (r[2] + r[3]) < (rd[2] + rd[3]) else (d, c)
                tras["dy"] -= py
            else:          # separa em X: quem esta mais perto do centro (x=0) vai para o centro
                cen, out = (c, d) if abs(r[0] + r[1]) < abs(rd[0] + rd[1]) else (d, c)
                cen["dx"] += -py * 0 + (px if (cen["x0"] + cen["x1"]) < 0 else -px)
            mexeu = True; r = rect(c)
    if not mexeu: break
for n, c in casas.items():
    r = rect(c)
    if abs(c["dx"]) > 1e-3 or abs(c["dy"]) > 1e-3:
        if not dentro_pat(c, r): problemas.append((n, "saiu do patamar", [round(v, 1) for v in r], "piso", c["piso"]))
        if abs(c["dx"]) > 8 or abs(c["dy"]) > 8: problemas.append((n, "movimento grande", round(c["dx"], 1), round(c["dy"], 1)))
    for ez in esc:
        if sobrepoe(r, ez, 0.0) and (abs(c["dx"]) > 1e-3 or abs(c["dy"]) > 1e-3): problemas.append((n, "em cima da escadaria", [round(v, 1) for v in ez]))
movidas = {n: c for n, c in casas.items() if abs(c["dx"]) > 1e-3 or abs(c["dy"]) > 1e-3}
print(f"casas em patamar: {len(casas)}; a recuar: {len(movidas)}; iterações {iter_}; problemas: {len(problemas)}")
for n, c in sorted(movidas.items(), key=lambda kv: (kv[1]["piso"], kv[0])): print(f"  {n:10s} piso {c['piso']:4.1f}  dx {c['dx']:+5.2f}  dy {c['dy']:+5.2f}")
for p in problemas: print("  PROBLEMA:", p)
if not APLICA or problemas:
    print("nada aplicado" if not APLICA else "nada aplicado por causa dos problemas")
else:
    nv = 0; narv = 0
    vasos = [o for o in bpy.data.objects if o.type == 'EMPTY' and o.name.startswith("Vaso_")]
    arvs = [o for o in bpy.data.objects if o.type == 'EMPTY' and o.name.startswith("arvore_arvore")]
    for n, c in movidas.items():
        d = Vector((c["dx"], c["dy"], 0)); e = c["e"]
        mw = e.matrix_world.copy(); mw.translation += d; e.matrix_world = mw
        for b in c["bls"]: b["x"] += c["dx"]; b["z"] += c["dy"]
        for a in AB:
            if a["casa"] == n: a["cx"] += c["dx"]; a["cy"] += c["dy"]
        for v in vasos:
            p = v.matrix_world.translation
            if c["x0"] - 0.3 <= p.x <= c["x1"] + 0.3 and c["y0"] - 0.3 <= p.y <= c["y1"] + 0.3 and p.z > c["piso"] + 2.0:
                m2 = v.matrix_world.copy(); m2.translation += d; v.matrix_world = m2; nv += 1
        for ob in arvs:
            p = ob.matrix_world.translation
            if c["x0"] - 3 <= p.x <= c["x1"] + 3 and c["y0"] - 8 <= p.y <= c["y0"] + 0.5 and abs(p.z - c["piso"]) < 3:
                m2 = ob.matrix_world.copy(); m2.translation += d; ob.matrix_world = m2; narv += 1
    bpy.context.view_layer.update()
    # postes dentro de casa movida -> frente da casa
    np_ = 0
    for po in [o for o in bpy.data.objects if o.name.startswith("Poste_") and o.get("topo") is not None]:
        x, y = po["poste_xy"]
        for n, c in movidas.items():
            r = rect(c)
            if r[0] - 0.5 <= x <= r[1] + 0.5 and r[2] - 0.5 <= y <= r[3] + 0.5:
                ny = r[3] + 1.2; m2 = po.matrix_world.copy(); m2.translation.y += ny - y; po.matrix_world = m2; po["poste_xy"] = [x, ny]; np_ += 1; break
    json.dump(B, open(os.path.join(T, "blocos_colisao.json"), "w", encoding="utf-8"), indent=0)
    json.dump(AB, open(os.path.join(T, "aberturas.json"), "w", encoding="utf-8"), indent=1)
    print(f"aplicado: {len(movidas)} casas; vasos de telhado {nv}; árvores {narv}; postes empurrados {np_} ({time.time()-T0:.0f}s)")
    bpy.ops.wm.save_mainfile(); print("salvo")
