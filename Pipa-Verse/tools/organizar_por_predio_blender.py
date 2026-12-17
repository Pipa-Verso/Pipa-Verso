# Organização definitiva por prédio (03/10/2026). Regra do Eduardo: cada prédio é UM grupo com tudo que é dele.
# Para cada Casa_* (Empty raiz no pé do prédio):
#   - planta e pisos gravados como propriedades do Empty: planta_x0/x1/y0/y1, piso, topo (a partir dos blocos de colisão,
#     que ficam listados em "blocos" e também como "blocos_json" = cópia local dos cubóides). Nunca mais depender de JSON externo.
#   - vasos cujo pé está no telhado da casa (z > piso+2) ou no chão a <= 1,2 m das paredes viram filhos do Empty (coleção da casa).
#   - árvores com o tronco a <= 3 m das paredes viram filhas também.
#   - ramais de fiação da casa (Ramal_<casa>_*) viram filhos.
#   - unidades sem parede (degraus, carros, muretas) saem de "Casas" e vão para "Rua" renomeadas Degrau_*/Veiculo_*.
# Pivô do Empty = centro da planta no piso. Roda via tools/bl.sh. Depois: tools/predio_api.py tem as funções que leem só do Blender.
import bpy, json, os, math, time, collections
from mathutils import Vector, Matrix

T0 = time.time(); T = r"D:\Pipa Verse\Pipa-Verse\tools"
B = {b["n"]: b for b in json.load(open(os.path.join(T, "blocos_colisao.json"), encoding="utf-8-sig"))}
vl = bpy.context.view_layer; vl.update()
sc = bpy.context.scene
col_casas = bpy.data.collections["Casas"]; col_rua = bpy.data.collections.get("Rua") or bpy.data.collections.new("Rua")
cid = bpy.data.objects["Cidade_original"]


def mover_para(ob, col, pai):
    mw = ob.matrix_world.copy()
    for c in list(ob.users_collection): c.objects.unlink(ob)
    col.objects.link(ob); ob.parent = pai; ob.matrix_world = mw


def reparent_preservando(ob, pai):
    mw = ob.matrix_world.copy(); ob.parent = pai; ob.matrix_world = mw


predios = []; nao_predios = 0
for col in list(col_casas.children):
    e = next((o for o in col.objects if o.type == 'EMPTY' and o.parent is cid), None) or next((o for o in col.objects if o.type == 'EMPTY'), None)
    if not e or not e.get("blocos"): continue
    bls = [B[b] for b in e["blocos"].split(",") if b in B]
    tem_parede = any(o.type == 'MESH' and ("Paredes" in o.name or "Tijolo" in o.name) for o in col.objects)
    alto = bls and (max(b["y"] + b["sy"] / 2 for b in bls) - min(b["y"] - b["sy"] / 2 for b in bls)) >= 2.2 and max(max(b["sx"], b["sz"]) for b in bls) >= 2.5
    if not (bls and tem_parede and alto):
        nome = ("Veiculo_" if any(o.type == 'MESH' and len(o.data.polygons) > 400 for o in col.objects) else "Degrau_") + col.name.replace("Casa_", "")
        for o in list(col.objects): mover_para(o, col_rua, cid if o is e else o.parent)
        e.name = nome; bpy.data.collections.remove(col); nao_predios += 1; continue
    x0 = min(b["x"] - b["sx"] / 2 for b in bls); x1 = max(b["x"] + b["sx"] / 2 for b in bls); y0 = min(b["z"] - b["sz"] / 2 for b in bls); y1 = max(b["z"] + b["sz"] / 2 for b in bls)
    piso = min(b["y"] - b["sy"] / 2 for b in bls); topo = max(b["y"] + b["sy"] / 2 for b in bls)
    # pivô no centro da planta, no piso, sem mexer nos filhos
    filhos = [c for c in e.children]; mws = [c.matrix_world.copy() for c in filhos]
    e.matrix_world = Matrix.Translation(((x0 + x1) / 2, (y0 + y1) / 2, piso)); vl.update()
    for c, m in zip(filhos, mws): c.matrix_world = m
    e["planta_x0"], e["planta_x1"], e["planta_y0"], e["planta_y1"], e["piso"], e["topo"] = float(x0), float(x1), float(y0), float(y1), float(piso), float(topo)
    e["blocos_json"] = json.dumps([{k: b[k] for k in ("n", "x", "y", "z", "sx", "sy", "sz", "yaw")} for b in bls])
    predios.append((col, e, x0, x1, y0, y1, piso, topo))
vl.update()
print(f"prédios: {len(predios)}; unidades sem parede movidas para Rua: {nao_predios}")


def dist_planta(x, y, x0, x1, y0, y1): return math.hypot(max(x0 - x, 0, x - x1), max(y0 - y, 0, y - y1))


# vasos: posicao = a da PLANTA (filho), nao do Empty (os Empties estavam empilhados em pontos errados)
vasos = [o for o in bpy.data.objects if o.type == 'EMPTY' and o.name.startswith("Vaso_")]
n_v = 0; sem_dono = 0; n_piv = 0
mws = {v: [(c, c.matrix_world.copy()) for c in v.children if c.type == 'MESH'] for v in vasos}
for v, lst in mws.items():
    if lst and (v.matrix_world.translation - lst[0][1].translation).length > 0.05:
        v.matrix_world = Matrix.Translation(lst[0][1].translation); n_piv += 1
vl.update()
for v, lst in mws.items():
    for c, m in lst: c.matrix_world = m
vl.update()
print("pivôs de vaso corrigidos pela planta:", n_piv)
for v in vasos:
    p = v.matrix_world.translation; melhor = None
    for col, e, x0, x1, y0, y1, piso, topo in predios:
        d = dist_planta(p.x, p.y, x0, x1, y0, y1)
        if d <= 0.05 and p.z > piso + 2.0: melhor = (0.0, col, e); break           # no telhado
        if d <= 1.2 and abs(p.z - piso) < 1.5 and (melhor is None or d < melhor[0]): melhor = (d, col, e)
    if melhor:
        col, e = melhor[1], melhor[2]
        for c in list(v.children): mover_para(c, col, c.parent)
        mover_para(v, col, e); n_v += 1
    else: sem_dono += 1
# árvores
n_a = 0
for a in [o for o in bpy.data.objects if o.type == 'EMPTY' and o.name.startswith("arvore_arvore")]:
    p = a.matrix_world.translation; melhor = None
    for col, e, x0, x1, y0, y1, piso, topo in predios:
        d = dist_planta(p.x, p.y, x0, x1, y0, y1)
        if d <= 3.0 and abs(p.z - piso) < 3 and (melhor is None or d < melhor[0]): melhor = (d, col, e)
    if melhor:
        for c in list(a.children_recursive): mover_para(c, melhor[1], c.parent)
        mover_para(a, melhor[1], melhor[2]); n_a += 1
# ramais
n_r = 0
col_f = bpy.data.collections.get("Fiacao")
if col_f:
    for r in list(col_f.objects):
        if not r.name.startswith("Ramal_"): continue
        nome = "_".join(r.name.split("_")[1:3])
        for col, e, *_ in predios:
            if col.name == nome: mover_para(r, col, e); n_r += 1; break
vl.update()
print(f"vasos agrupados no prédio: {n_v} (sem dono, ficam em Vasos: {sem_dono}); árvores: {n_a}; ramais: {n_r} ({time.time()-T0:.0f}s)")
bpy.ops.wm.save_mainfile(); print("salvo")
