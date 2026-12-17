# Verificação da Arena: (1) nada acima do gramado além das plataformas de duelo e da guarda do campo;
# (2) degraus de todas as escadas = 0,27 × 0,1875 (pela malha: alturas distintas dos pisos); (3) contagem por coleção.
import bpy, math, sys, collections
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\arena")
from arena_lib import CAMPO_A, CAMPO_B, PLAT, ESP, PISO
from mathutils import Vector
bpy.context.view_layer.update()
dentro = []
for o in bpy.data.objects:
    if o.type != 'MESH' or o.name.startswith(("Bib_", "Campo_grama", "Anel_", "Plataforma_", "Terreno", "Praca", "Calcada", "Rua_")): continue
    if o.users_collection and o.users_collection[0].name == "_Biblioteca": continue
    mw = o.matrix_world
    vv = o.data.vertices; st = max(1, len(vv) // 400); vs = [mw @ vv[i].co for i in range(0, len(vv), st)]
    n = sum(1 for v in vs if (v.x / CAMPO_A) ** 2 + (v.y / CAMPO_B) ** 2 < 0.97 and v.z > PLAT + 0.1)
    if n: dentro.append((o.name, n))
print("objetos com vértices sobre o gramado:", len(dentro))
for nome, n in dentro: print("   ", nome, n)
# escadas: espelhos medidos nas faces horizontais (alturas distintas)
ruins = []
for o in bpy.data.objects:
    if o.type == 'MESH' and "Escada" in o.name and not o.get("escada_agarrar") and "corrimao" not in o.name and "guarda" not in o.name.lower() and "patamar" not in o.name and "chegada" not in o.name and "Laje" not in o.name:
        zs = sorted(set(round((o.matrix_world @ p.center).z, 4) for p in o.data.polygons if abs(p.normal.z) > 0.99 and p.normal.z > 0))
        if len(zs) < 3: continue
        difs = [round(b - a, 4) for a, b in zip(zs, zs[1:])]
        fora = [d for d in difs[1:] if abs(d - ESP) > 0.002]
        if fora: ruins.append((o.name, fora[:4]))
        else: print(f"  {o.name:45s} {len(zs)} pisos, espelho {difs[-1]}")
print("escadas fora do padrão:", ruins)
cont = collections.Counter(o.users_collection[0].name for o in bpy.data.objects if o.users_collection)
print(dict(cont))
print("tris totais ~", sum(len(o.data.polygons) for o in bpy.data.objects if o.type == 'MESH' and not o.name.startswith("Bib_")))

# escadas de agarrar: centros dos degraus (tubos horizontais) medidos na malha
import statistics
for o in bpy.data.objects:
    if not o.get("escada_agarrar"): continue
    mw = o.matrix_world
    zs = sorted({round((mw @ v.co).z, 3) for v in o.data.vertices})
    # degraus: grupos de vértices de raio 0,015 em volta de topo − 0,25·m
    alvo = [o["topo"] - 0.25 * m for m in range(1, o["degraus"] + 1)]
    achou = sum(1 for z in alvo if any(abs(zz - (z + 0.015)) < 0.004 for zz in zs) and any(abs(zz - (z - 0.015)) < 0.004 for zz in zs))
    larg = max((mw @ v.co).x for v in o.data.vertices) - min((mw @ v.co).x for v in o.data.vertices)
    print(f"  {o.name:42s} degraus {achou}/{o['degraus']} a cada 0,25; afastamento {o['afasta']}; meia-largura {o['meia_largura']}; laterais até z {round(max(zs), 3)} (topo {o['topo']})")
