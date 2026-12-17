# Troca todos os vasos de planta (Empties Vaso_nnnn com pote/terra/planta) pelos modelos IKEA de
# Elementos Cenario/Vasos de plantas/*.glb. Cada vaso novo: mesmo pé, escala pela largura do vaso antigo (0,7–2,2x),
# giro aleatório, variedade por tipo do vaso antigo; os modelos pesados são decimados (<= 7 mil tris) para o viewport.
# Mantém o Empty Vaso_nnnn como grupo do vaso. Roda via tools/bl.sh.
import bpy, glob, math, os, random, time, collections
import numpy as np
from mathutils import Vector, Matrix

T0 = time.time(); random.seed(2026)
RAIZ = r"D:\Pipa Verse\Pipa-Verse"; PASTA = os.path.join(RAIZ, "tools", "fila_blender")
vl = bpy.context.view_layer; sc = bpy.context.scene
w = bpy.context.window_manager.windows[0]; a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; r = [x for x in a.regions if x.type == 'WINDOW'][0]
for me in list(bpy.data.meshes):
    if me.name.startswith("PlantaGLB_") and me.users == 0: bpy.data.meshes.remove(me)

# ---------------------------------------------------------------- modelos
modelos = {}
for arq in sorted(glob.glob(os.path.join(RAIZ, "Elementos Cenario", "Vasos de plantas", "*.glb"))):
    chave = os.path.basename(arq).replace("i_kea_", "").split("_")[0]
    antes = set(bpy.data.objects)
    with bpy.context.temp_override(window=w, area=a, region=r):
        bpy.ops.import_scene.gltf(filepath=arq)
    vl.update()
    novos = [o for o in bpy.data.objects if o not in antes]
    import bmesh
    bm = bmesh.new(); mats = []
    for o in novos:
        if o.type != 'MESH': continue
        tmp = o.data.copy(); tmp.transform(o.matrix_world)
        base = len(mats)
        for m in o.data.materials: mats.append(m)
        for p in tmp.polygons: p.material_index += base
        bm.from_mesh(tmp); bpy.data.meshes.remove(tmp)
    me = bpy.data.meshes.new("PlantaGLB_" + chave); bm.to_mesh(me); bm.free()
    for m in mats: me.materials.append(m)
    for o in novos: bpy.data.objects.remove(o)
    # base em z=0 e centro XY em 0
    co = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
    me.transform(Matrix.Translation((-(co[:, 0].min() + co[:, 0].max()) / 2, -(co[:, 1].min() + co[:, 1].max()) / 2, -co[:, 2].min())))
    # decimar se pesado
    if len(me.polygons) > 7000:
        tmp = bpy.data.objects.new("tmp_dec", me); sc.collection.objects.link(tmp)
        mod = tmp.modifiers.new("dec", 'DECIMATE'); mod.ratio = 7000.0 / len(me.polygons)
        dg = bpy.context.evaluated_depsgraph_get(); novo = bpy.data.meshes.new_from_object(tmp.evaluated_get(dg)); novo.name = me.name + "_lite"
        for m in me.materials: novo.materials.append(m)
        bpy.data.objects.remove(tmp); bpy.data.meshes.remove(me); me = novo
    co = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
    larg = max(co[:, 0].max() - co[:, 0].min(), co[:, 1].max() - co[:, 1].min()); alt = co[:, 2].max()
    me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
    modelos[chave] = {"me": me, "larg": larg, "alt": alt}
    print(f"  modelo {chave}: largura {larg:.2f} m, altura {alt:.2f} m, {len(me.polygons)} tris")
for me in list(bpy.data.meshes):
    if me.users == 0 and not me.name.startswith("PlantaGLB_"): bpy.data.meshes.remove(me)
chaves = list(modelos)
PREF = {"palmeirinha": ["dypsis", "yucca"], "arbusto": ["fejka", "monstera"], "folhagem": ["monstera", "strelitzia", "dypsis"], "cacto": ["yucca"], "terra": ["fejka", "monstera", "yucca"]}

# ---------------------------------------------------------------- vasos existentes: junta pares pote/terra no mesmo lugar
vasos = [o for o in bpy.data.objects if o.name.startswith("Vaso_") and o.type == 'EMPTY']
from mathutils import kdtree
kd = kdtree.KDTree(len(vasos))
for i, o in enumerate(vasos): p = o.matrix_world.translation; kd.insert(Vector((p.x, p.y, 0)), i)
kd.balance()
usados = set(); unidades = []
for i, o in enumerate(vasos):
    if i in usados: continue
    p = o.matrix_world.translation; grupo = [j for (co_, j, d) in kd.find_range(Vector((p.x, p.y, 0)), 0.35) if j not in usados]
    for j in grupo: usados.add(j)
    unidades.append([vasos[j] for j in grupo])
print("vasos (unidades):", len(unidades), "de", len(vasos), "empties")
n = 0; tipos_usados = collections.Counter()
for grupo in unidades:
    objs = [c for e in grupo for c in e.children if c.type == 'MESH']
    pts = [c.matrix_world @ Vector(v) for c in objs for v in c.bound_box]
    if not pts: continue
    larg = max(max(p.x for p in pts) - min(p.x for p in pts), max(p.y for p in pts) - min(p.y for p in pts)); z0 = min(p.z for p in pts)
    cxp = (max(p.x for p in pts) + min(p.x for p in pts)) / 2; cyp = (max(p.y for p in pts) + min(p.y for p in pts)) / 2
    tipo = next((t for t in PREF if any(t in e.name for e in grupo)), "terra")
    chave = random.choice([k for k in PREF[tipo] if k in modelos] or chaves)
    m = modelos[chave]
    s = max(0.7, min(2.2, larg / m["larg"])) * random.uniform(0.92, 1.08)
    e = grupo[0]; col = e.users_collection[0]
    for g2 in grupo[1:]:
        for c in list(g2.children): bpy.data.objects.remove(c)
        bpy.data.objects.remove(g2)
    for c in list(e.children): bpy.data.objects.remove(c)
    e.matrix_world = Matrix.Translation((cxp, cyp, z0))
    ob = bpy.data.objects.new(e.name + "_" + chave, m["me"]); col.objects.link(ob); ob.parent = e
    ob.matrix_world = Matrix.Translation((cxp, cyp, z0)) @ Matrix.Rotation(random.uniform(0, 2 * math.pi), 4, 'Z') @ Matrix.Scale(s, 4)
    n += 1; tipos_usados[chave] += 1
for me in list(bpy.data.meshes):
    if me.users == 0: bpy.data.meshes.remove(me)
print(f"vasos trocados: {n}; por modelo: {dict(tipos_usados)}; tris no viewport: {sum(len(o.data.polygons) for o in bpy.data.objects if o.type == 'MESH' and o.data.name.startswith('PlantaGLB_'))} ({time.time()-T0:.1f}s)")
bpy.ops.wm.save_mainfile()
sp = a.spaces.active; rv = sp.region_3d
def foto(nome, loc, dist, dirv):
    rv.view_location = Vector(loc); rv.view_distance = dist; rv.view_rotation = Vector(dirv).normalized().to_track_quat('Z', 'Y')
    with bpy.context.temp_override(window=w, area=a, region=r): bpy.ops.render.opengl(view_context=True)
    bpy.data.images["Render Result"].save_render(os.path.join(PASTA, nome))
e = unidades[20][0]; p = e.matrix_world.translation
foto("vs_perto.png", (p.x, p.y, p.z + 0.6), 5, (0.7, -0.6, 0.4))
foto("vs_rua.png", (0, 45, 3), 60, (0.1, 0.9, 0.35))
foto("vs_bairro.png", (0, -30, 8), 110, (0.3, 0.8, 0.7))
print("ok")
