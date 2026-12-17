# Correcoes de bugs graficos, parte 1 (03/10/2026). Roda via tools/bl.sh no arquivo aberto; salva COMO NOVO arquivo
# cenarios/novo_mapa/02_correcoes_0310.blend (o _portas nao e tocado).
#  F1 normais: faces viradas para dentro (triangulos sumidos no Unity por backface culling: triangulos coloridos nos terracos,
#     quadrados brancos das muretas) -> recalc por componente soldado; faces isoladas: regra de "para fora da casa".
#  F2 Guias_meio_fio: apaga as faces que duplicam o bloco de pedra (>=150 m2) e sobe o resto 3 mm (guias coplanares com calcadas).
#  F3 campinho/quadra: +1 cm (coplanares com o topo do bloco).
#  F8 morro na avenida (|x|<86, 57.5<y<72.5): z = min(z, -0.03) para nao furar o asfalto (grama sob os carros).
#  F5 vasos: flutuando -> cai no apoio (<= 0,8 m) ou desliza para dentro do patamar ate apoiar; vasos das casas recuadas
#     do patamar 13 acompanham o recuo da casa; vasos dentro de bloco -> empurrados para fora.
import bpy, bmesh, json, os, math, time, collections
import numpy as np
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree

T0 = time.time(); T = r"D:\Pipa Verse\Pipa-Verse\tools"
SAIDA = r"D:\Pipa Verse\Pipa-Verse\cenarios\novo_mapa\02_correcoes_0310.blend"
vl = bpy.context.view_layer; vl.update(); excl = set()


def walk(l):
    if l.exclude: excl.add(l.collection.name)
    for c in l.children: walk(c)


walk(vl.layer_collection)
def visivel(o): return not any(c.name in excl for c in o.users_collection)
log = []
# ---------------- F1 normais
PARTES = ("Casa_", "Degrau_", "Objeto_", "Guias_meio_fio", "inst24_1", "Trave_", "Corrimao", "Soltos_")
n_flip = 0; obj_flip = collections.Counter()
for o in bpy.data.objects:
    if o.type != 'MESH' or not visivel(o) or not o.name.startswith(PARTES): continue
    if "Escada" in o.name or o.data.name.startswith(("AbGLB", "CaixaGLB", "PlantaGLB", "PosteGLB")): continue
    me = o.data
    if len(me.polygons) == 0: continue
    bm = bmesh.new(); bm.from_mesh(me); bm.faces.ensure_lookup_table()
    antes = {}
    for f in bm.faces: antes[f.index] = (f.calc_center_median().copy(), f.normal.copy())
    bm2 = bm.copy(); bmesh.ops.remove_doubles(bm2, verts=bm2.verts, dist=0.0005); bmesh.ops.recalc_face_normals(bm2, faces=bm2.faces)
    chave = {}
    for f in bm2.faces: chave[tuple(round(v, 4) for v in f.calc_center_median())] = (f.normal.copy(), len(f.verts), sum(1 for e in f.edges if len(e.link_faces) > 1))
    # centro da casa (para faces isoladas)
    pai = o.parent; cx = cy = None
    if pai is not None and pai.get("planta_x0") is not None: cx = (pai["planta_x0"] + pai["planta_x1"]) / 2; cy = (pai["planta_y0"] + pai["planta_y1"]) / 2
    flips = []
    M3 = o.matrix_world.to_3x3()
    for f in bm.faces:
        c, n = antes[f.index]; k = tuple(round(v, 4) for v in c); info = chave.get(k)
        if info is None: continue
        n2, nv, nlig = info
        if nlig >= 2:                               # face ligada a outras: confia no recalc
            if n.dot(n2) < -0.5: flips.append(f)
        elif cx is not None:                        # face isolada (marca, placa, vidro): para fora da casa
            nw = (M3 @ n).normalized(); cw = o.matrix_world @ c
            if abs(nw.z) > 0.99: continue           # horizontais isoladas: deixa
            dirfora = Vector((cw.x - cx, cw.y - cy, 0));
            if dirfora.length > 0.3 and nw.dot(dirfora.normalized()) < -0.5: flips.append(f)
    if flips:
        bmesh.ops.reverse_faces(bm, faces=flips); bm.to_mesh(me); me.update(); n_flip += len(flips); obj_flip[o.name] = len(flips)
    bm.free(); bm2.free()
log.append(f"F1 normais: {n_flip} faces viradas em {len(obj_flip)} objetos; ex: {obj_flip.most_common(8)}")
print(log[-1], f"({time.time()-T0:.0f}s)")
# ---------------- F2 Guias_meio_fio
g = bpy.data.objects.get("Guias_meio_fio")
if g:
    bm = bmesh.new(); bm.from_mesh(g.data); grandes = [f for f in bm.faces if f.calc_area() >= 150.0]
    bmesh.ops.delete(bm, geom=grandes, context='FACES'); bm.to_mesh(g.data); g.data.update(); bm.free()
    g.location.z += 0.003; log.append(f"F2 Guias_meio_fio: {len(grandes)} faces duplicadas do bloco apagadas; objeto +3 mm; restam {len(g.data.polygons)} faces")
    print(log[-1])
# ---------------- F3 campinho / quadra
for n in ("grama_obj12_dfc8bc_0_0", "obj15_9372b9", "obj18_1c2241"):
    o = bpy.data.objects.get(n)
    if o: o.location.z += 0.01; log.append(f"F3 {n}: +1 cm")
# ---------------- F8 morro na avenida
mo = bpy.data.objects["Morro_miolo"]; me = mo.data; nv = len(me.vertices); co = np.empty(nv * 3, np.float32); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
M = np.array(mo.matrix_world); W = co @ M[:3, :3].T + M[:3, 3]
sel = (W[:, 0] > -86) & (W[:, 0] < 86) & (W[:, 1] > 57.5) & (W[:, 1] < 72.5) & (W[:, 2] > -0.03)
Wn = W.copy(); Wn[sel, 2] = -0.03; Mi = np.linalg.inv(M); con = Wn @ Mi[:3, :3].T + Mi[:3, 3]; me.vertices.foreach_set("co", con.astype(np.float32).ravel()); me.update()
log.append(f"F8 morro: {int(sel.sum())} vertices da avenida rebaixados para -0,03"); print(log[-1])
vl.update()
# ---------------- F5 vasos (BVH da cidade sem vasos/plantas/mata)
dg = bpy.context.evaluated_depsgraph_get()
MOVEIS = ("PlantaGLB", "PosteGLB", "CaixaGLB", "Mata", "AbGLB")
vs = []; fs = []; base = 0
for o in bpy.data.objects:
    if o.type != 'MESH' or not len(o.data.polygons) or not visivel(o) or o.data.name.startswith(MOVEIS) or o.name.startswith(("Fios_", "Ramal_", "Vaso_")) or (o.parent and o.parent.name == "Mata"): continue
    m = o.data; n = len(m.vertices); c = np.empty(n * 3, np.float32); m.vertices.foreach_get("co", c); Wv = c.reshape(-1, 3) @ np.array(o.matrix_world)[:3, :3].T + np.array(o.matrix_world)[:3, 3]
    vs.extend(map(tuple, Wv)); m.calc_loop_triangles(); tl = np.empty(len(m.loop_triangles) * 3, np.int32); m.loop_triangles.foreach_get("vertices", tl); fs.extend((tl.reshape(-1, 3) + base).tolist()); base += n
bvh = BVHTree.FromPolygons(vs, fs)


def apoio(x, y, z_topo, raio=0.12, alcance=60):
    best = None
    for dx, dy in ((0, 0), (raio, 0), (-raio, 0), (0, raio), (0, -raio)):
        h = bvh.ray_cast(Vector((x + dx, y + dy, z_topo)), Vector((0, 0, -1)), alcance)
        if h[0] is not None and (best is None or h[0].z > best): best = h[0].z
    return best


cub = json.load(open(os.path.join(T, "cuboides_unity.json"), encoding="utf-8")); orig = {c["n"]: c for c in cub}
# recuo das casas: blocos_json (Blender) x cuboide original (Unity)
recuo = {}
for o in bpy.data.objects:
    bj = o.get("blocos_json")
    if not bj: continue
    bl = json.loads(bj); b = bl[0]; u = orig.get(b["n"])
    if u and (abs(u["x"] - b["x"]) > 0.05 or abs(u["z"] - b["z"]) > 0.05): recuo[o.name] = (b["x"] - u["x"], b["z"] - u["z"], (u["x"], u["z"], o["planta_x0"], o["planta_x1"], o["planta_y0"], o["planta_y1"]))
log.append(f"casas recuadas detectadas: {len(recuo)} {[(k, round(v[0], 2), round(v[1], 2)) for k, v in recuo.items()]}"); print(log[-1])
nomes = {c["n"]: i for i, c in enumerate(cub)}
for o in bpy.data.objects:
    bj = o.get("blocos_json")
    if bj:
        for b in json.loads(bj):
            if b["n"] in nomes: cub[nomes[b["n"]]] = b
            else: nomes[b["n"]] = len(cub); cub.append(b)
BX = np.array([[c["x"], c["z"], c["y"], c["sx"], c["sz"], c["sy"]] for c in cub if abs(c.get("yaw", 0)) < 1])


def bloco_em(x, y, z):
    ok = (np.abs(x - BX[:, 0]) <= BX[:, 3] / 2) & (np.abs(y - BX[:, 1]) <= BX[:, 4] / 2) & (z >= BX[:, 2] - BX[:, 5] / 2) & (z <= BX[:, 2] + BX[:, 5] / 2) & (BX[:, 3] < 60)
    i = np.nonzero(ok)[0]; return int(i[0]) if len(i) else None


def mover_vaso(v, dx, dy, dz):
    for ob in [v] + list(v.children_recursive): ob.matrix_world = Matrix.Translation((dx, dy, dz)) @ ob.matrix_world


def bounds_vaso(v):
    pts = [c.matrix_world @ Vector(b) for c in v.children_recursive if c.type == 'MESH' for b in c.bound_box]
    return min(p.x for p in pts), max(p.x for p in pts), min(p.y for p in pts), max(p.y for p in pts), min(p.z for p in pts)


cnt = collections.Counter(); detalhes = []
for v in [o for o in bpy.data.objects if o.type == 'EMPTY' and o.name.startswith("Vaso_") and visivel(o) and any(c.type == 'MESH' for c in o.children)]:
    x0, x1, y0, y1, z0 = bounds_vaso(v); cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
    # dentro de bloco?
    bi = bloco_em(cx, cy, z0 + 0.5)
    if bi is not None and BX[bi, 2] + BX[bi, 5] / 2 > z0 + 0.6:
        b = BX[bi]; cand = [(b[0] + b[3] / 2 + 0.4 - cx, 0), (b[0] - b[3] / 2 - 0.4 - cx, 0), (0, b[1] + b[4] / 2 + 0.4 - cy), (0, b[1] - b[4] / 2 - 0.4 - cy)]
        dx, dy = min(cand, key=lambda d: abs(d[0]) + abs(d[1])); mover_vaso(v, dx, dy, 0); cx += dx; cy += dy; cnt["fora_do_bloco"] += 1; detalhes.append((v.name, "fora do bloco", round(dx, 2), round(dy, 2)))
        vl.update(); x0, x1, y0, y1, z0 = bounds_vaso(v)
    ch = apoio(cx, cy, z0 + 0.25)
    if ch is not None and z0 - ch <= 0.12 and ch - z0 <= 0.25: continue
    # casa recuada perto? acompanha o recuo
    feito = False
    for nome, (ddx, ddy, (ux, uy, px0, px1, py0, py1)) in recuo.items():
        if px0 - ddx - 1.5 <= cx <= px1 - ddx + 1.5 and py0 - ddy - 1.5 <= cy <= py1 - ddy + 1.5:
            mover_vaso(v, ddx, ddy, 0); vl.update(); x0, x1, y0, y1, z0 = bounds_vaso(v); cx += ddx; cy += ddy; feito = True; cnt["recuo_casa"] += 1; detalhes.append((v.name, "recuo " + nome, round(ddx, 2), round(ddy, 2))); break
    ch = apoio(cx, cy, z0 + 0.25)
    if ch is not None and z0 - ch <= 0.8 and z0 - ch >= -0.25:
        if abs(z0 - ch) > 0.02: mover_vaso(v, 0, 0, ch - z0); cnt["caiu"] += 1; detalhes.append((v.name, "caiu", round(ch - z0, 2)))
        continue
    # desliza para dentro do patamar (-Y, depois X para o centro)
    for ddx, ddy in ((0, -0.1), (-0.1 if cx > 0 else 0.1, 0)):
        ok = False
        for k in range(1, 36):
            ch = apoio(cx + ddx * k, cy + ddy * k, z0 + 0.25)
            if ch is not None and -0.25 <= z0 - ch <= 0.6: ok = True; break
        if ok:
            mover_vaso(v, ddx * k, ddy * k, ch - z0); cnt["deslizou"] += 1; detalhes.append((v.name, "deslizou", round(ddx * k, 2), round(ddy * k, 2), round(ch - z0, 2))); break
    else:
        cnt["sem_solucao"] += 1; detalhes.append((v.name, "SEM SOLUCAO", round(cx, 1), round(cy, 1), round(z0, 2)))
vl.update()
log.append(f"F5 vasos: {dict(cnt)}"); print(log[-1])
for d in detalhes: print("  ", d)
bpy.ops.wm.save_as_mainfile(filepath=SAIDA, copy=False)
print("salvo em", bpy.data.filepath, f"({time.time()-T0:.0f}s)")
