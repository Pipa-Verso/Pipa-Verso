# Recuo das beiras, versão 2 (03/10/2026): lê tudo das propriedades dos prédios (predio_api), move o prédio inteiro
# (Empty + filhos: paredes, aberturas, caixa, escadas, toldo, vasos, árvores, ramais). Regra: >= MARGEM m das beiras que
# descem (frente Y+ e lados X±). Separação de pares por eixo de menor penetração. Escadarias de rua fixas.
# No fim exporta blocos_colisao.json e desloca aberturas.json das casas movidas (para a fiação). APLICA=False só mede.
import bpy, json, os, time
from mathutils import Vector

T0 = time.time(); T = r"D:\Pipa Verse\Pipa-Verse\tools"
exec(open(os.path.join(T, "predio_api.py"), encoding="utf-8").read())
APLICA = True; MARGEM = 5.0; GAP = 0.05
PAT = {13.0: (-40, 40, -110, -79.4), 9.0: (-85, 85, -79.5, -46), 6.0: (-85, 85, -46, 8), 3.0: (-85, 85, -14, 43)}
P = [p for p in predios() if round(p["piso"], 1) in PAT]
for p in P: p["dx"] = 0.0; p["dy"] = 0.0; p["pat"] = PAT[round(p["piso"], 1)]
esc = []
for o in bpy.data.objects:
    if o.get("caminho_unity", "").startswith("EscadasBlender/") and o.type == 'MESH':
        pts = [o.matrix_world @ Vector(c) for c in o.bound_box]; esc.append((min(q.x for q in pts) - 1, max(q.x for q in pts) + 1, min(q.y for q in pts) - 1, max(q.y for q in pts) + 1))
def rect(p): return (p["x0"] + p["dx"], p["x1"] + p["dx"], p["y0"] + p["dy"], p["y1"] + p["dy"])
def sobrepoe(a, b, gap=GAP): return a[0] < b[1] + gap and a[1] > b[0] - gap and a[2] < b[3] + gap and a[3] > b[2] - gap
for p in P:
    X0, X1, Y0, Y1 = p["pat"]
    if Y1 - p["y1"] < MARGEM: p["dy"] = -(MARGEM - (Y1 - p["y1"]))
    if p["x0"] - X0 < MARGEM: p["dx"] = MARGEM - (p["x0"] - X0)
    if X1 - p["x1"] < MARGEM: p["dx"] = -(MARGEM - (X1 - p["x1"]))
for it in range(1, 301):
    mexeu = False
    for i, a in enumerate(P):
        r = rect(a)
        for b in P[i + 1:]:
            if b["pat"] != a["pat"]: continue
            rb = rect(b)
            if not sobrepoe(r, rb): continue
            px = min(r[1], rb[1]) - max(r[0], rb[0]) + GAP; py = min(r[3], rb[3]) - max(r[2], rb[2]) + GAP
            if py <= px:
                tras = a if (r[2] + r[3]) < (rb[2] + rb[3]) else b; tras["dy"] -= py
            else:
                cen = a if abs(r[0] + r[1]) < abs(rb[0] + rb[1]) else b; cen["dx"] += px if (cen["x0"] + cen["x1"]) < 0 else -px
            mexeu = True; r = rect(a)
    if not mexeu: break
problemas = []
for p in P:
    r = rect(p); X0, X1, Y0, Y1 = p["pat"]
    if abs(p["dx"]) < 1e-3 and abs(p["dy"]) < 1e-3: continue
    # unidades que já nasceram atravessando o degrau (parte em cima, parte embaixo) não contam no fundo
    if (r[2] < Y0 + 0.5 and p["y0"] >= Y0 + 0.5) or r[3] > Y1 - MARGEM + 1e-3 or r[0] < X0 + MARGEM - 1e-3 or r[1] > X1 - MARGEM + 1e-3: problemas.append((p["nome"], "fora do patamar", [round(v, 1) for v in r]))
    if abs(p["dx"]) > 8 or abs(p["dy"]) > 8: problemas.append((p["nome"], "movimento grande", round(p["dx"], 1), round(p["dy"], 1)))
    for ez in esc:
        if sobrepoe(r, ez, 0.0): problemas.append((p["nome"], "em cima da escadaria"))
mov = [p for p in P if abs(p["dx"]) > 1e-3 or abs(p["dy"]) > 1e-3]
print(f"prédios em patamar: {len(P)}; a recuar: {len(mov)}; iterações: {it}; problemas: {len(problemas)}")
for p in sorted(mov, key=lambda p: (p['piso'], p['nome'])): print(f"  {p['nome']:10s} piso {p['piso']:4.1f} dx {p['dx']:+5.2f} dy {p['dy']:+5.2f}")
for pr in problemas: print("  PROBLEMA:", pr)
if APLICA and not problemas:
    AB = json.load(open(os.path.join(T, "aberturas.json"), encoding="utf-8"))
    for p in mov:
        mover_predio(p, p["dx"], p["dy"])
        for a in AB:
            if a["casa"] == p["nome"]: a["cx"] += p["dx"]; a["cy"] += p["dy"]
    bpy.context.view_layer.update()
    json.dump(AB, open(os.path.join(T, "aberturas.json"), "w", encoding="utf-8"), indent=1)
    n = exportar_blocos_json(os.path.join(T, "blocos_colisao.json"))
    print(f"aplicado em {len(mov)} prédios; blocos exportados: {n} ({time.time()-T0:.0f}s)")
    bpy.ops.wm.save_mainfile(); print("salvo")
else: print("nada aplicado")
