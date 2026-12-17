# Troca todas as caixas d'água (pedaços com material tri_pintado_textura_0dbff2ed, agrupados por posição) pelo modelo
# Elementos Cenario/Caixa dagua/extraido/source/Caixa D´água.glb (cilindro 2,2 m x 1,43 m, texturas embutidas).
# Cada caixa nova fica na mesma base e com o diâmetro original, giro aleatório, pendurada na mesma casa. Roda via tools/bl.sh.
import bpy, math, os, random, time, collections
import numpy as np
from mathutils import Vector, Matrix

T0 = time.time(); random.seed(20261002)
RAIZ = r"D:\Pipa Verse\Pipa-Verse"; PASTA = os.path.join(RAIZ, "tools", "fila_blender")
GLB = os.path.join(RAIZ, "Elementos Cenario", "Caixa dagua", "extraido", "source", "Caixa D´água.glb")
vl = bpy.context.view_layer
for me in list(bpy.data.meshes):
    if me.name.startswith("CaixaGLB") and me.users == 0: bpy.data.meshes.remove(me)
antes = set(bpy.data.objects)
w = bpy.context.window_manager.windows[0]; a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; r = [x for x in a.regions if x.type == 'WINDOW'][0]
with bpy.context.temp_override(window=w, area=a, region=r):
    bpy.ops.import_scene.gltf(filepath=GLB)
vl.update()
novos = [o for o in bpy.data.objects if o not in antes]
me_c = None
for o in novos:
    if o.type == 'MESH':
        me_c = o.data.copy(); me_c.transform(o.matrix_world); me_c.name = "CaixaGLB"
for o in novos: bpy.data.objects.remove(o)
co = np.empty(len(me_c.vertices) * 3, np.float32); me_c.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
cx, cy = (co[:, 0].min() + co[:, 0].max()) / 2, (co[:, 1].min() + co[:, 1].max()) / 2
me_c.transform(Matrix.Translation((-cx, -cy, -co[:, 2].min())))
co = np.empty(len(me_c.vertices) * 3, np.float32); me_c.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
DIAM = max(co[:, 0].max() - co[:, 0].min(), co[:, 1].max() - co[:, 1].min()); ALT = co[:, 2].max()
me_c.polygons.foreach_set("use_smooth", [True] * len(me_c.polygons))
print(f"modelo: diâmetro {DIAM:.2f} m, altura {ALT:.2f} m, {len(me_c.polygons)} tris, materiais {[m.name for m in me_c.materials]}")

# caixas existentes
cx = []
for o in bpy.data.objects:
    if o.type != 'MESH' or not any(m and "0dbff2ed" in m.name for m in o.data.materials) or len(o.data.polygons) == 0: continue
    pts = [o.matrix_world @ Vector(v) for v in o.bound_box]
    x0, x1 = min(p.x for p in pts), max(p.x for p in pts); y0, y1 = min(p.y for p in pts), max(p.y for p in pts); z0, z1 = min(p.z for p in pts), max(p.z for p in pts)
    cx.append((o, (x0 + x1) / 2, (y0 + y1) / 2, z0, z1, max(x1 - x0, y1 - y0)))
grupos = []
for c in cx:
    for g in grupos:
        if math.hypot(g["x"] - c[1], g["y"] - c[2]) < 1.0: g["o"].append(c); break
    else: grupos.append({"x": c[1], "y": c[2], "o": [c]})
n = 0; pulados = []
for g in grupos:
    d = max(c[5] for c in g["o"]); z0 = min(c[3] for c in g["o"])
    if d < 0.4 or d > 6.0: pulados.append((round(g["x"], 1), round(g["y"], 1), round(d, 1))); continue
    xs = np.mean([c[1] for c in g["o"]]); ys = np.mean([c[2] for c in g["o"]])
    s = d / DIAM
    pai = g["o"][0][0].parent; col = g["o"][0][0].users_collection[0]
    nome = (pai.name if pai else "Objeto") + "_CaixaDagua"
    for c in g["o"]: bpy.data.objects.remove(c[0])
    ob = bpy.data.objects.new(nome, me_c); col.objects.link(ob)
    ob.parent = pai; ob.matrix_world = Matrix.Translation((xs, ys, z0)) @ Matrix.Rotation(random.uniform(0, 2 * math.pi), 4, 'Z') @ Matrix.Scale(s, 4)
    n += 1
for me in list(bpy.data.meshes):
    if me.users == 0: bpy.data.meshes.remove(me)
print(f"caixas trocadas: {n}; grupos pulados (tamanho fora do padrão): {pulados} ({time.time()-T0:.1f}s)")
bpy.ops.wm.save_mainfile()
sp = a.spaces.active; rv = sp.region_3d
def foto(nome, loc, dist, dirv):
    rv.view_location = Vector(loc); rv.view_distance = dist; rv.view_rotation = Vector(dirv).normalized().to_track_quat('Z', 'Y')
    with bpy.context.temp_override(window=w, area=a, region=r): bpy.ops.render.opengl(view_context=True)
    bpy.data.images["Render Result"].save_render(os.path.join(PASTA, nome))
g = grupos[3]; foto("cx_perto.png", (g["x"], g["y"], min(c[3] for c in g["o"]) + 0.7), 7, (0.7, -0.6, 0.4))
foto("cx_bairro.png", (0, -30, 8), 110, (0.3, 0.8, 0.7))
print("ok")
