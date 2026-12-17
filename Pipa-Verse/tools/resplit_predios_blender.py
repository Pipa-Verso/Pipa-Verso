# Re-divisão ESTRITA das peças dos prédios (03/10/2026). Eduardo: "tem parede de prédio de um lado bem distante de outro
# prédio agrupada junto". Cada malha de casa (Paredes/Pedras/Laje/Marcas/Liso/Metal/Madeira/Telhado/Vidros/Tijolo...) é
# separada em partes conexas; cada parte vai para o prédio cujo volume de blocos CONTÉM o centro dela (margem 0,35 m,
# z dentro do bloco + 0,6). Parte sem dono → Rua/Soltos_<tipo>. Depois as partes do mesmo prédio e mesmo tipo/material
# são unidas de novo num objeto só. Roda via tools/bl.sh. Lê tudo das propriedades dos prédios (predio_api).
import bpy, bmesh, os, math, time, collections, re
import numpy as np
from mathutils import Vector, Matrix

T0 = time.time(); T = r"D:\Pipa Verse\Pipa-Verse\tools"
exec(open(os.path.join(T, "predio_api.py"), encoding="utf-8").read())
src = open(os.path.join(T, "organizar_rapido_blender.py"), encoding="utf-8").read()
exec(src[src.index("def dados_malha(me):"):src.index("def colecao(nome, pai=None):")])   # dados_malha, componentes, recortar
vl = bpy.context.view_layer; vl.update(); sc = bpy.context.scene
P = predios(); col_rua = bpy.data.collections.get("Rua"); cid = bpy.data.objects["Cidade_original"]
PX = np.array([[b["x"], b["z"], b["y"] - b["sy"] / 2, b["y"] + b["sy"] / 2, b["sx"], b["sz"], math.radians(b["yaw"])] for p in P for b in p["blocos"]])
PI = np.array([i for i, p in enumerate(P) for b in p["blocos"]])
def dono(cx, cy, cz, m=0.35):
    dx = cx - PX[:, 0]; dz = cy - PX[:, 1]; a = PX[:, 6]
    lx = dx * np.cos(a) - dz * np.sin(a); lz = dx * np.sin(a) + dz * np.cos(a)
    ok = (np.abs(lx) <= PX[:, 4] / 2 + m) & (np.abs(lz) <= PX[:, 5] / 2 + m) & (cz >= PX[:, 2] - 0.6) & (cz <= PX[:, 3] + 0.6)
    if not ok.any(): return None
    folga = np.maximum(np.abs(lx) - PX[:, 4] / 2, np.abs(lz) - PX[:, 5] / 2); folga[~ok] = 9e9
    return int(PI[np.argmin(folga)])
TIPOS = ("Paredes", "Pedras", "Laje", "Marcas", "Liso", "Metal", "Madeira", "Telhado", "Vidros", "Tijolo", "Detalhe", "Concreto", "Pichacao", "Placa", "Parte", "Piso")
origem = [o for o in bpy.data.objects if o.type == 'MESH' and o.parent and o.parent.name.startswith("Casa_") and o.parent.get("planta_x0") is not None
          and any(f"_{t}" in o.name for t in TIPOS) and not o.data.name.startswith(("AbGLB_", "CaixaGLB", "PlantaGLB")) and "Escada" not in o.name and "Interior" not in o.name]
print("objetos de casa a redistribuir:", len(origem))
partes = collections.defaultdict(list)     # (predio_idx | None, tipo_nome) -> lista de malhas temporárias
n_comp = 0; mudou = 0; solto = 0
tmp_col = bpy.data.collections.new("tmp_resplit"); sc.collection.children.link(tmp_col)
for ob in origem:
    me = ob.data
    if len(me.polygons) == 0: bpy.data.objects.remove(ob); continue
    lv, ls, lt, co, uv = dados_malha(me); comp, mn, mx = componentes(lv, ls, lt, co)
    M = np.array(ob.matrix_world)
    mnw = mn @ M[:3, :3].T + M[:3, 3]; mxw = mx @ M[:3, :3].T + M[:3, 3]; ce = (mnw + mxw) / 2
    nome_tipo = ob.name.split("_", 2)[2] if ob.name.count("_") >= 2 else ob.name   # ex.: Paredes_fcb554, Laje, Metal_2a2d31
    nome_tipo = nome_tipo.split(".")[0]
    atual = next((i for i, p in enumerate(P) if p["e"] is ob.parent), None)
    grupos = collections.defaultdict(list)
    for k in range(len(mn)):
        d = dono(ce[k, 0], ce[k, 1], ce[k, 2]); grupos[d].append(k); n_comp += 1
        if d != atual: mudou += (d is not None); solto += (d is None)
    dd = (lv, ls, lt, co, uv)
    for d, ks in grupos.items():
        faces = np.nonzero(np.isin(comp, ks))[0]
        o = recortar(ob, dd, faces, "tmp", tmp_col); partes[(d, nome_tipo)].append(o)
    bpy.data.objects.remove(ob)
vl.update()
print(f"partes conexas: {n_comp}; mudaram de prédio: {mudou}; sem prédio (vão para Rua): {solto} ({time.time()-T0:.0f}s)")
# junta por (prédio, tipo)
n_obj = 0
for (d, tipo), lst in partes.items():
    bm = bmesh.new(); mats = []
    for o in lst:
        tmp = o.data.copy(); tmp.transform(o.matrix_world); base = len(mats)
        for m in o.data.materials:
            if m not in mats: mats.append(m)
        remap = {i: mats.index(m) for i, m in enumerate(o.data.materials)}
        for pol in tmp.polygons: pol.material_index = remap.get(pol.material_index, 0)
        bm.from_mesh(tmp); bpy.data.meshes.remove(tmp); bpy.data.objects.remove(o)
    me = bpy.data.meshes.new("m"); bm.to_mesh(me); bm.free()
    for m in mats: me.materials.append(m)
    if d is None:
        nome = f"Soltos_{tipo}"; col = col_rua; pai = cid
    else:
        nome = f"{P[d]['nome']}_{tipo}"; col = P[d]["col"]; pai = P[d]["e"]
    o = bpy.data.objects.new(nome, me); col.objects.link(o); o.parent = pai; o.matrix_world = Matrix.Identity(4); n_obj += 1
bpy.data.collections.remove(tmp_col)
for me in list(bpy.data.meshes):
    if me.users == 0: bpy.data.meshes.remove(me)
vl.update(); print(f"objetos novos: {n_obj} ({time.time()-T0:.0f}s)")
bpy.ops.wm.save_mainfile(); print("salvo")
