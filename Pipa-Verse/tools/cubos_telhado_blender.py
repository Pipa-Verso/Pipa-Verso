# Remove os cubos coloridos de telhado (as caixas d'água cúbicas do protótipo) que ficaram dentro/ao lado das caixas novas.
# Critério por geometria: faces das partes da casa acima do topo dos blocos da casa, pequenas (<= 2,6 m), agrupadas por XY.
# Grupo com caixa nova a <= 1,4 m -> apaga; grupo sem caixa -> apaga e põe uma caixa nova no lugar (escala 0,75). Roda via tools/bl.sh.
import bpy, json, math, os, random, collections, time, numpy as np
from mathutils import Vector, Matrix

T0 = time.time(); random.seed(3)
RAIZ = r"D:\Pipa Verse\Pipa-Verse"; T = os.path.join(RAIZ, "tools")
B = {b["n"]: b for b in json.load(open(os.path.join(T, "blocos_colisao.json"), encoding="utf-8-sig"))}
me_c = bpy.data.meshes.get("CaixaGLB")
co = np.empty(len(me_c.vertices) * 3, np.float32); me_c.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
DIAM = max(co[:, 0].max() - co[:, 0].min(), co[:, 1].max() - co[:, 1].min())
caixas = [(o, o.matrix_world.translation.copy()) for o in bpy.data.objects if o.type == 'MESH' and o.data.name == "CaixaGLB"]
CX = np.array([[p.x, p.y, p.z] for _, p in caixas]) if caixas else np.zeros((0, 3))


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


n_cubos = 0; n_novas = 0; retirar = collections.defaultdict(set)
for col in bpy.data.collections["Casas"].children:
    e = next((o for o in col.objects if o.type == 'EMPTY'), None)
    if not e or not e.get("blocos"): continue
    bl = [B[b] for b in e["blocos"].split(",") if b in B]
    if not bl: continue
    topos = sorted({round(b["y"] + b["sy"] / 2, 2) for b in bl})           # níveis de telhado da casa (blocos empilhados)
    faces = []   # (x, y, z0, z1, ext, obj, f, vertical)
    for ob in col.objects:
        if ob.type != 'MESH' or ob.data.name == "CaixaGLB" or "Escada" in ob.name or "Interior" in ob.name or len(ob.data.polygons) == 0: continue
        lv, ls, lt, mi, co, uv = dados(ob.data)
        M = np.array(ob.matrix_world); cow = co @ M[:3, :3].T + M[:3, 3]
        nf = len(ob.data.polygons); fl = np.repeat(np.arange(nf), lt); P = cow[lv]
        mn = np.full((nf, 3), 9e9); mx = np.full((nf, 3), -9e9)
        for k in range(3): np.minimum.at(mn[:, k], fl, P[:, k]); np.maximum.at(mx[:, k], fl, P[:, k])
        ext = np.hypot(mx[:, 0] - mn[:, 0], mx[:, 1] - mn[:, 1]); alt = mx[:, 2] - mn[:, 2]
        for f in range(nf):
            if ext[f] > 2.6 or alt[f] > 2.6: continue
            if not any(mn[f, 2] >= tp - 0.05 and mn[f, 2] <= tp + 2.6 for tp in topos): continue
            faces.append(((mn[f, 0] + mx[f, 0]) / 2, (mn[f, 1] + mx[f, 1]) / 2, mn[f, 2], mx[f, 2], ext[f], ob, f, alt[f] > 0.3))
    grupos = []
    for fc in faces:
        for g in grupos:
            if abs(g["x"] - fc[0]) < 1.3 and abs(g["y"] - fc[1]) < 1.3: g["f"].append(fc); break
        else: grupos.append({"x": fc[0], "y": fc[1], "f": [fc]})
    for g in grupos:
        vert = sum(1 for fc in g["f"] if fc[7]); horiz = len(g["f"]) - vert
        z0 = min(fc[2] for fc in g["f"]); z1 = max(fc[3] for fc in g["f"])
        if len(g["f"]) < 4 or vert < 3 or horiz < 1 or z1 - z0 < 0.6 or z1 - z0 > 2.8: continue   # não é um cubo (mureta, borda, etc.)
        for fc in g["f"]: retirar[fc[5].name].add(fc[6])
        n_cubos += 1
        gx = np.mean([fc[0] for fc in g["f"]]); gy = np.mean([fc[1] for fc in g["f"]])
        perto = len(CX) and (np.hypot(CX[:, 0] - gx, CX[:, 1] - gy) < 1.4).any()
        if not perto:
            larg = max(max(fc[4] for fc in g["f"]), 1.2)
            ob = bpy.data.objects.new(col.name + "_CaixaDagua", me_c); col.objects.link(ob); ob.parent = e
            ob.matrix_world = Matrix.Translation((gx, gy, z0)) @ Matrix.Rotation(random.uniform(0, 2 * math.pi), 4, 'Z') @ Matrix.Scale(min(larg, 1.7) / DIAM, 4)
            n_novas += 1
for nome, fs in retirar.items():
    ob = bpy.data.objects[nome]; manter_faces(ob, set(range(len(ob.data.polygons))) - fs)
    if len(ob.data.polygons) == 0: bpy.data.objects.remove(ob)
print(f"cubos de telhado removidos: {n_cubos} (faces tiradas de {len(retirar)} objetos); caixas novas no lugar de cubos sem caixa: {n_novas} ({time.time()-T0:.1f}s)")
bpy.ops.wm.save_mainfile(); print("ok")
