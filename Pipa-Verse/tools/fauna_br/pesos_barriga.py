# Só a ILHA DO CORPO: pele da barriga entre as patas passa das pernas para a coluna (fade por distância ao osso da perna), suavizado.
import bpy, bmesh
OBJ_B = globals().get("OBJ_B", "Tatu"); LIM_B = globals().get("LIM_B", (0.07, -0.29, -0.04, 0.10))
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\barriga_lib.py", encoding="utf-8").read())
def ss(a, b, x): x = max(0, min(1, (x - a) / (b - a))); return x * x * (3 - 2 * x)
vg = {x.name: x for x in g.vertex_groups}
bm = bmesh.new(); bm.from_mesh(g.data); bm.verts.ensure_lookup_table(); vis = set(); ilhas = []
for v in bm.verts:
    if v.index in vis: continue
    pilha = [v]; il = []
    while pilha:
        a = pilha.pop()
        if a.index in vis: continue
        vis.add(a.index); il.append(a.index); pilha += [e.other_vert(a) for e in a.link_edges]
    ilhas.append(il)
corpo = max(ilhas, key=len)
viz = {i: [e.other_vert(bm.verts[i]).index for e in bm.verts[i].link_edges] for i in corpo}; bm.free()
ZONAS = globals().get("ZONAS", (-0.20, -0.10))
def alvo(y): return "torax" if y < ZONAS[0] else ("lombar" if y < ZONAS[1] else "pelve")
F = {}
for i in corpo:
    p = g.data.vertices[i].co
    FX = globals().get("FAIXA", (-0.31, -0.03, 0.035, 1.0, 0.014, 0.030))
    if FX[0] < p.y < FX[1] and FX[2] < p.z < FX[3]: F[i] = ss(FX[4], FX[5], dperna(p))   # 0 = perna, 1 = barriga
for _ in range(3):
    F = {i: (2 * f + sum(F.get(j, f) for j in viz[i])) / (2 + len(viz[i])) for i, f in F.items()}
n = 0
for i, f in F.items():
    if f <= 0.001: continue
    v = g.data.vertices[i]; ws = {g.vertex_groups[x.group].name: x.weight for x in v.groups}
    tira = sum(w for k, w in ws.items() if k in PERNAS) * f
    if tira <= 0: continue
    for k in list(ws):
        if k in PERNAS: ws[k] *= (1 - f)
    a = alvo(v.co.y); ws[a] = ws.get(a, 0) + tira; s = sum(ws.values())
    for k, w in ws.items():
        if w / s > 1e-4: vg[k].add([i], w / s, 'REPLACE')
        else: vg[k].remove([i])
    n += 1
print("barriga ajustada:", n, "pontos | medida:", medir(globals().get("ACAO_M", "tt_andar"))); bpy.ops.wm.save_mainfile()
