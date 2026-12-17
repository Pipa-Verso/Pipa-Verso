# Prepara um bicho: junta as malhas da coleção num objeto (sem esqueleto), solda costuras, reduz, põe na altura real,
# frente para −Y (cabeça = lado com a parte mais alta à frente), chão z=0, centro entre as patas. Original fica oculto.
import bpy, bmesh, math
from mathutils import Vector, Matrix
NOME = globals().get("NOME_B", "Capivara"); ALTURA = globals().get("ALTURA_B", 0.63); ALVO_V = globals().get("ALVO_V", 14000)
src = bpy.data.collections[NOME]; nc = NOME + "_jogo"
col = bpy.data.collections.get(nc) or bpy.data.collections.new(nc)
if col.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col)
for o in list(col.objects): bpy.data.objects.remove(o, do_unlink=True)
dg = bpy.context.evaluated_depsgraph_get(); copias = []
for o in src.all_objects:
    if o.type != 'MESH' or o.hide_get() or len(o.data.vertices) < 50: continue
    me = bpy.data.meshes.new_from_object(o.evaluated_get(dg)); c = bpy.data.objects.new(o.name + "_c", me); c.matrix_world = o.matrix_world.copy(); col.objects.link(c); copias.append(c)
bpy.ops.object.select_all(action='DESELECT')
for c in copias: c.select_set(True)
bpy.context.view_layer.objects.active = copias[0]; bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
if len(copias) > 1: bpy.ops.object.join()
g = bpy.context.active_object; g.name = NOME; g.data.name = NOME
v0 = len(g.data.vertices); bm = bmesh.new(); bm.from_mesh(g.data); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0002 * max(g.dimensions)); bm.to_mesh(g.data); bm.free(); v1 = len(g.data.vertices)
while len(g.data.uv_layers) > 1: g.data.uv_layers.remove(g.data.uv_layers[-1])
if v1 > ALVO_V * 1.1:
    d = g.modifiers.new("Reduzir", 'DECIMATE'); d.ratio = ALVO_V / v1; d.use_collapse_triangulate = True; bpy.ops.object.modifier_apply(modifier="Reduzir")
v2 = len(g.data.vertices)
vs = [v.co for v in g.data.vertices]; mn = Vector([min(v[i] for v in vs) for i in range(3)]); mx = Vector([max(v[i] for v in vs) for i in range(3)])
# eixo do comprimento: x ou y (o maior); cabeça = ponta com o ponto mais alto perto dela
eixo = 0 if (mx.x - mn.x) > (mx.y - mn.y) else 1; L = mx[eixo] - mn[eixo]
alto_min = max(v.z for v in vs if v[eixo] < mn[eixo] + 0.2 * L); alto_max = max(v.z for v in vs if v[eixo] > mx[eixo] - 0.2 * L)
cabeca_no_max = alto_max > alto_min
ang = {(0, True): math.radians(-90), (0, False): math.radians(90), (1, True): math.pi, (1, False): 0.0}[(eixo, cabeca_no_max)]
g.data.transform(Matrix.Rotation(ang, 4, 'Z'))
vs = [v.co for v in g.data.vertices]; zmin = min(v.z for v in vs); h = max(v.z for v in vs) - zmin; s = ALTURA / h
pe = [v for v in vs if v.z < zmin + 0.04 * h]; yc = (min(v.y for v in pe) + max(v.y for v in pe)) / 2; xc = (min(v.x for v in vs) + max(v.x for v in vs)) / 2
g.data.transform(Matrix.Scale(s, 4) @ Matrix.Translation(Vector((-xc, -yc, -zmin))))
g.location = (0, 0, 0); g.rotation_euler = (0, 0, 0); g.scale = (1, 1, 1)
vs = [v.co for v in g.data.vertices]
print(f"{NOME}: vértices {v0} → soldado {v1} → reduzido {v2}; eixo {'xy'[eixo]}, cabeça no {'máx' if cabeca_no_max else 'mín'}; escala {s:.4f}; tamanho {[round(max(v[i] for v in vs) - min(v[i] for v in vs), 3) for i in range(3)]}; materiais {[m.name for m in g.data.materials]}")
for c in bpy.data.collections: c.hide_viewport = (c != col)   # só o bicho preparado na tela
bpy.ops.wm.save_mainfile()
OVERLAYS = False; SHADING = 'MATERIAL'
for v in ("lado", "tres4", "cima"):
    COL = nc; VISTA = v; NOME_F = f"{NOME}_prep_{v}"; NOME = NOME_F if False else NOME
    globals()["NOME"] = f"{NOME}_prep_{v}"; OBJS = [g.name]
    exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\foto.py", encoding="utf-8").read())
    globals()["NOME"] = g.name; NOME = g.name
