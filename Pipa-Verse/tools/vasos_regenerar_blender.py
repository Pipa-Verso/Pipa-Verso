# Vasos refeitos (03/10/2026) a partir da CENA ATUAL do Unity (tools/vasos_unity.json, gerado de exp_resto: 612 potes com x,y,z,largura,tipo).
# Apaga todos os Vaso_* e plantas antigas; cria um Empty "Vaso_nnnn_<tipo>" por vaso, pivô na base, com a planta IKEA
# (AbGLB/PlantaGLB_*) como filho; z = telhado do prédio (se o manifesto o põe no telhado) ou chão (morro/bloco).
# Depois tools/organizar_por_predio_blender.py agrupa os do telhado/porta no prédio. Roda via tools/bl.sh.
import bpy, json, os, math, random, time, collections
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree

T0 = time.time(); random.seed(5)
RAIZ = r"D:\Pipa Verse\Pipa-Verse"; T = os.path.join(RAIZ, "tools")
exec(open(os.path.join(T, "predio_api.py"), encoding="utf-8").read())
M = {"vasos": json.load(open(os.path.join(T, "vasos_unity.json"), encoding="utf-8"))}   # cena ATUAL do Unity (exp_resto), não o manifesto
sc = bpy.context.scene; vl = bpy.context.view_layer
# modelos disponíveis
modelos = {}
for me in bpy.data.meshes:
    if me.name.startswith("PlantaGLB_"):
        k = me.name.replace("PlantaGLB_", "").replace("_lite", "").split(".")[0]
        if k not in modelos: modelos[k] = me
def largura(me):
    import numpy as np
    co = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3); return float(max(co[:, 0].max() - co[:, 0].min(), co[:, 1].max() - co[:, 1].min()))
LARG = {k: largura(m) for k, m in modelos.items()}
print("modelos:", {k: round(v, 2) for k, v in LARG.items()})
tipos = collections.Counter(v.get("tipo", "?") for v in M["vasos"]); print("tipos no manifesto:", tipos.most_common())
PREF = {"palmeirinha": ["dypsis", "yucca"], "arbusto": ["fejka", "monstera"], "folhagem": ["monstera", "strelitzia", "dypsis"], "cacto": ["yucca"], "flor": ["fejka", "strelitzia"]}
# apaga vasos antigos
antigos = [o for o in bpy.data.objects if (o.type == 'EMPTY' and o.name.startswith("Vaso_")) or (o.type == 'MESH' and o.data.name.startswith("PlantaGLB_"))]
for o in antigos: bpy.data.objects.remove(o)
col_v = bpy.data.collections.get("Mapa_Vasos") or bpy.data.collections.new("Mapa_Vasos")
if col_v.name not in sc.collection.children: sc.collection.children.link(col_v)
raiz = bpy.data.objects.get("Vasos")
if raiz is None:
    raiz = bpy.data.objects.new("Vasos", None); col_v.objects.link(raiz); raiz.parent = bpy.data.objects["Cidade_original"]
dg = bpy.context.evaluated_depsgraph_get()
arv = {n: BVHTree.FromObject(bpy.data.objects[n], dg) for n in ("Morro_miolo", "Morro_anel", "inst24_1_tri_pedra_fff4e0_1_1_n")}
def chao(x, y):
    m = None
    for t in arv.values():
        h = t.ray_cast(Vector((x, y, 600)), Vector((0, 0, -1)))
        if h[0] is not None and (m is None or h[0].z > m): m = h[0].z
    return m
P = predios(); n = 0; telhado = 0; usados = collections.Counter(); novos = []
for i, v in enumerate(M["vasos"]):
    x, y, zu, larg = float(v["x"]), float(v["y"]), float(v["z"]), float(v["largura"]); tipo = v["tipo"]
    z = zu   # altura da cena do Unity; só muda se cair num telhado/laje de prédio
    for p in P:   # no telhado de um prédio?
        if p["x0"] - 0.1 <= x <= p["x1"] + 0.1 and p["y0"] - 0.1 <= y <= p["y1"] + 0.1 and abs(zu - p["topo"]) < 0.6: z = p["topo"]; telhado += 1; break
        if p["x0"] - 0.1 <= x <= p["x1"] + 0.1 and p["y0"] - 0.1 <= y <= p["y1"] + 0.1 and zu > p["piso"] + 1.5:   # laje intermediária: usa a do manifesto
            z = zu; telhado += 1; break
    grupo = PREF.get(tipo, ["fejka", "monstera", "yucca"])
    chave = random.choice([k for k in grupo if k in modelos] or list(modelos))
    esc = max(0.7, min(2.2, larg / LARG[chave])) * random.uniform(0.92, 1.08)
    e = bpy.data.objects.new(f"Vaso_{i + 1:04d}_{tipo}", None); e.empty_display_type = 'PLAIN_AXES'; e.empty_display_size = 0.3; col_v.objects.link(e); e.parent = raiz
    ob = bpy.data.objects.new(f"Vaso_{i + 1:04d}_{chave}", modelos[chave]); col_v.objects.link(ob); ob.parent = e
    novos.append((e, ob, Matrix.Translation((x, y, z)), Matrix.Translation((x, y, z)) @ Matrix.Rotation(random.uniform(0, 2 * math.pi), 4, 'Z') @ Matrix.Scale(esc, 4)))
    usados[chave] += 1; n += 1
vl.update()
for e, ob, me_, mo_ in novos: e.matrix_world = me_
vl.update()
for e, ob, me_, mo_ in novos: ob.matrix_world = mo_
vl.update()
pts = collections.Counter((round(e.matrix_world.translation.x, 1), round(e.matrix_world.translation.y, 1)) for e, *_ in novos)
print(f"vasos criados: {n} (no telhado/laje: {telhado}); posições distintas: {len(pts)}; por modelo: {dict(usados)} ({time.time()-T0:.0f}s)")
bpy.ops.wm.save_mainfile(); print("salvo")
