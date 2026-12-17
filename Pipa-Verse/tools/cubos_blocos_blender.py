# Remove os cubos coloridos de telhado usando os blocos de colisão do Unity: blocos pequenos (<= 3,5 m, altura <= 3,2 m)
# apoiados sobre outro bloco são as "casinhas de caixa d'água" do protótipo. Apaga só faces cujos VÉRTICES estão todos
# dentro do volume do bloco (margem 0,15 m), para não remover faces grandes apenas porque o centroide caiu no cubo.
# Se não houver caixa nova a <= 1,6 m, põe uma caixa no lugar. Roda via tools/bl.sh.
import bpy, json, math, os, random, collections, time, numpy as np
from mathutils import Vector, Matrix

T0 = time.time(); random.seed(4)
RAIZ = r"D:\Pipa Verse\Pipa-Verse"; T = os.path.join(RAIZ, "tools")
BL = [b for b in json.load(open(os.path.join(T, "blocos_colisao.json"), encoding="utf-8-sig")) if b["n"] != "Cuboid_0" and max(b["sx"], b["sz"]) < 15 and b["sy"] < 30]
def apoiado(b):
    base = b["y"] - b["sy"] / 2
    return any(o is not b and abs(o["y"] + o["sy"] / 2 - base) < 0.3 and abs(o["x"] - b["x"]) <= o["sx"] / 2 + 0.5 and abs(o["z"] - b["z"]) <= o["sz"] / 2 + 0.5 for o in BL)
cubos = [b for b in BL if max(b["sx"], b["sz"]) <= 3.5 and b["sy"] <= 3.2 and apoiado(b)]
print("cubos (blocos pequenos sobre telhado):", len(cubos))
casa_do_bloco = {}
for col in bpy.data.collections["Casas"].children:
    e = next((o for o in col.objects if o.type == 'EMPTY'), None)
    if e and e.get("blocos"):
        for b in e["blocos"].split(","): casa_do_bloco[b] = (col, e)
me_c = bpy.data.meshes.get("CaixaGLB")
co = np.empty(len(me_c.vertices) * 3, np.float32); me_c.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
DIAM = max(co[:, 0].max() - co[:, 0].min(), co[:, 1].max() - co[:, 1].min())
caixas = np.array([[o.matrix_world.translation.x, o.matrix_world.translation.y] for o in bpy.data.objects if o.type == 'MESH' and o.data.name == "CaixaGLB"])


def dados(me):
    nf = len(me.polygons)
    lv = np.empty(len(me.loops), np.int32); me.loops.foreach_get("vertex_index", lv)
    ls = np.empty(nf, np.int32); me.polygons.foreach_get("loop_start", ls); lt = np.empty(nf, np.int32); me.polygons.foreach_get("loop_total", lt)
    mi = np.empty(nf, np.int32); me.polygons.foreach_get("material_index", mi)
    co = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
    uv = None
    if me.uv_layers:
        uv = np.empty(len(me.loops) * 2, np.float32); me.uv_layers[0].data.foreach_get("uv", uv); uv = uv.reshape(-1, 2)
    return lv, ls, lt, mi, co, uv


def manter_faces(ob, manter):
    lv, ls, lt, mi, co, uv = dados(ob.data); me = ob.data
    manter = np.array(sorted(manter), dtype=np.int64)
    loops = np.concatenate([np.arange(s, s + t) for s, t in zip(ls[manter], lt[manter])]) if len(manter) else np.zeros(0, np.int32)
    vids = lv[loops]; uniq, inv = np.unique(vids, return_inverse=True)
    novo = bpy.data.meshes.new(me.name + "_s")
    novo.vertices.add(len(uniq)); novo.vertices.foreach_set("co", co[uniq].ravel())
    novo.loops.add(len(loops)); novo.loops.foreach_set("vertex_index", inv.astype(np.int32))
    novo.polygons.add(len(manter))
    if len(manter):
        novo.polygons.foreach_set("loop_start", np.concatenate([[0], np.cumsum(lt[manter])[:-1]]).astype(np.int32))
        novo.polygons.foreach_set("material_index", mi[manter])
    if uv is not None:
        l = novo.uv_layers.new(name="UV"); l.data.foreach_set("uv", uv[loops].ravel())
    for m in me.materials: novo.materials.append(m)
    novo.update(); novo.validate(); ob.data = novo
    if me.users == 0: bpy.data.meshes.remove(me)


def faces_totalmente_dentro(lv, ls, lt, vw, b, a, z0, z1):
    """Máscara das faces com TODOS os vértices dentro do bloco de colisão."""
    sel = np.ones(len(ls), dtype=bool)
    for canto in range(int(lt.max())):
        valid = lt > canto
        ids = lv[ls[valid] + canto]; p = vw[ids]
        dx = p[:, 0] - b["x"]; dz = p[:, 1] - b["z"]
        lx = dx * math.cos(a) - dz * math.sin(a); lz = dx * math.sin(a) + dz * math.cos(a)
        dentro = ((np.abs(lx) <= b["sx"] / 2 + 0.15) & (np.abs(lz) <= b["sz"] / 2 + 0.15)
                  & (p[:, 2] >= z0 - 0.05) & (p[:, 2] <= z1 + 0.15))
        sel[valid] &= dentro
    return sel


# vértices e índices das faces de todos os objetos de casa em cache
cache = []
for col in bpy.data.collections["Casas"].children:
    for ob in col.objects:
        if ob.type != 'MESH' or ob.data.name == "CaixaGLB" or len(ob.data.polygons) == 0 or ob.data.name.startswith("PlantaGLB_"): continue
        lv, ls, lt, _, co, _ = dados(ob.data)
        M = np.array(ob.matrix_world); vw = co @ M[:3, :3].T + M[:3, 3]
        cache.append((ob, lv, ls, lt, vw))
retirar = collections.defaultdict(set); n_caixas = 0; n_vazios = 0
for b in cubos:
    a = math.radians(b["yaw"]); z0 = b["y"] - b["sy"] / 2; z1 = b["y"] + b["sy"] / 2
    tot = 0
    for ob, lv, ls, lt, vw in cache:
        sel = faces_totalmente_dentro(lv, ls, lt, vw, b, a, z0, z1)
        if sel.any(): retirar[ob.name].update(np.nonzero(sel)[0].tolist()); tot += int(sel.sum())
    if tot == 0: n_vazios += 1
    perto = len(caixas) and (np.hypot(caixas[:, 0] - b["x"], caixas[:, 1] - b["z"]) < 1.6).any()
    if not perto and b["n"] in casa_do_bloco:
        col, e = casa_do_bloco[b["n"]]
        ob = bpy.data.objects.new(col.name + "_CaixaDagua", me_c); col.objects.link(ob); ob.parent = e
        ob.matrix_world = Matrix.Translation((b["x"], b["z"], z0)) @ Matrix.Rotation(random.uniform(0, 2 * math.pi), 4, 'Z') @ Matrix.Scale(min(b["sx"], b["sz"], 2.0) * 0.8 / DIAM, 4)
        n_caixas += 1
n_faces = sum(len(v) for v in retirar.values())
for nome, fs in retirar.items():
    ob = bpy.data.objects[nome]; manter_faces(ob, set(range(len(ob.data.polygons))) - fs)
    if len(ob.data.polygons) == 0: bpy.data.objects.remove(ob)
print(f"cubos: {len(cubos)}; faces apagadas: {n_faces} em {len(retirar)} objetos; cubos sem geometria: {n_vazios}; caixas novas no lugar: {n_caixas} ({time.time()-T0:.1f}s)")
bpy.ops.wm.save_mainfile(); print("ok")
