# Exporta uma mochila aprovada para o Unity (tarefa 7, 05/10/2026): Resources/MochilasGenies/<id>.glb com o esqueleto
# Genies + o corpo da mochila (rígido, preso 100% ao osso Spine2Bind) + as duas alças (pesos da pele mais próxima do corpo,
# então deformam junto). As peças foram feitas sobre o avatar POSADO (reacao_cambalear_APROVADA quadro 0): aqui cada
# vértice volta para o esqueleto em REPOUSO (inverso da deformação), e confere que posado de novo cai no mesmo lugar.
# No jogo o RoupasGenies.Vestir religa os ossos pelo nome no avatar do jogador. MOCHILA global.
import bpy, os
from mathutils import Vector, Matrix
MOCHILA = globals()["MOCHILA"]
SAIDA = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Resources\MochilasGenies"
os.makedirs(SAIDA, exist_ok=True)
sc = bpy.context.scene; G = bpy.data.objects["Genies"]
G.animation_data.action = bpy.data.actions["reacao_cambalear_APROVADA"]; sc.frame_set(0); bpy.context.view_layer.update()
AW = G.matrix_world
DEF = {}
for pb in G.pose.bones:
    b = pb.bone
    if b.use_deform: DEF[b.name] = (AW @ pb.matrix) @ (AW @ b.matrix_local).inverted()
raiz = bpy.data.objects["VEST_" + MOCHILA]
corpo_obs = [o for o in raiz.children if o.type == 'MESH' and "ALCA_ORIGINAL" not in o.name and not o.name.startswith("ALCA_")]
alca_obs = [o for o in raiz.children if o.type == 'MESH' and o.name.startswith("ALCA_" + MOCHILA)]
# pesos da pele: vértice do corpo (posado) mais próximo
M = bpy.data.objects["Default"]; dg = bpy.context.evaluated_depsgraph_get()
me = M.evaluated_get(dg).to_mesh(); pele = [M.matrix_world @ v.co for v in me.vertices]; M.evaluated_get(dg).to_mesh_clear()
from mathutils.kdtree import KDTree
kd = KDTree(len(pele))
for i, p in enumerate(pele): kd.insert(p, i)
kd.balance()
GRP = {g.index: g.name for g in M.vertex_groups}
def pesos_pele(p):
    acc = {}
    for (co, i, d) in kd.find_n(p, 4):
        wd = 1.0 / max(d, 1e-4)
        for g in M.data.vertices[i].groups:
            nome = GRP[g.group]
            if nome in DEF and g.weight > 0.01: acc[nome] = acc.get(nome, 0.0) + g.weight * wd
    top = sorted(acc.items(), key=lambda x: -x[1])[:4]; s = sum(w for _, w in top)
    return [(n, w / s) for n, w in top]
def para_repouso(p, pesos):
    D = Matrix(((0, 0, 0, 0), (0, 0, 0, 0), (0, 0, 0, 0), (0, 0, 0, 0)))
    for n, w in pesos: D = D + DEF[n] * w
    return D.inverted() @ p

col = bpy.data.collections.get("Exportar") or bpy.data.collections.new("Exportar")
if col.name not in sc.collection.children: sc.collection.children.link(col)
for o in list(col.objects): bpy.data.objects.remove(o, do_unlink=True)
novos = []
def montar(nome, fontes, pesos_de):
    """junta as fontes numa malha nova no repouso, com grupos de vértices e modificador de armadura"""
    vs, fs, mats, fmat, uvs = [], [], [], [], []
    for o in fontes:
        base = len(vs); W = o.matrix_world
        mi = {}
        for k, m in enumerate(o.data.materials):
            if m not in mats: mats.append(m)
            mi[k] = mats.index(m)
        vs += [W @ v.co for v in o.data.vertices]
        uv = o.data.uv_layers.active.data if o.data.uv_layers.active else None
        for p in o.data.polygons:
            fs.append([base + i for i in p.vertices]); fmat.append(mi.get(p.material_index, 0))
            uvs.append([tuple(uv[li].uv) if uv else (0.0, 0.0) for li in p.loop_indices])
    pesos = [pesos_de(p) for p in vs]
    rest = [para_repouso(p, w) for p, w in zip(vs, pesos)]
    mesh = bpy.data.meshes.new(nome); mesh.from_pydata([tuple(p) for p in rest], [], fs)
    for m in mats: mesh.materials.append(m)
    for p, k in zip(mesh.polygons, fmat): p.material_index = k; p.use_smooth = True
    lay = mesh.uv_layers.new(name="UVMap")
    for p, uvf in zip(mesh.polygons, uvs):
        for li, u in zip(p.loop_indices, uvf): lay.data[li].uv = u
    ob = bpy.data.objects.new(nome, mesh); col.objects.link(ob)
    for (i, w) in enumerate(pesos):
        for n, wt in w:
            g = ob.vertex_groups.get(n) or ob.vertex_groups.new(name=n); g.add([i], wt, 'REPLACE')
    ob.parent = G; ob.matrix_parent_inverse = G.matrix_world.inverted()
    mod = ob.modifiers.new("Armature", 'ARMATURE'); mod.object = G
    novos.append((ob, vs))
    return ob
OSSO_CORPO = "HipsBind" if MOCHILA == "mochila_bat" else "Spine2Bind"          # bolsa transversal fica no quadril
ob_c = montar(MOCHILA + "_corpo", corpo_obs, lambda p: [(OSSO_CORPO, 1.0)])
# glTFast falha ao importar malha com esqueleto e vários materiais (vários primitivos com os mesmos pesos):
# o corpo vira uma malha por material
if len(ob_c.data.materials) > 1:
    import bmesh
    alvo_c = dict(novos)[ob_c]; novos[:] = [(o, v) for o, v in novos if o is not ob_c]
    for k, mat in enumerate(ob_c.data.materials):
        bm = bmesh.new(); bm.from_mesh(ob_c.data)
        orig = bm.verts.layers.int.new("orig")
        for v in bm.verts: v[orig] = v.index
        bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index != k], context='FACES')
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
        bm.verts.ensure_lookup_table(); manter = [v[orig] for v in bm.verts]
        me_k = bpy.data.meshes.new(f"{MOCHILA}_corpo_{k}"); bm.to_mesh(me_k); bm.free()
        me_k.materials.clear(); me_k.materials.append(mat)
        for p in me_k.polygons: p.material_index = 0
        ob_k = bpy.data.objects.new(f"{MOCHILA}_corpo_{k}", me_k); col.objects.link(ob_k)
        g = ob_k.vertex_groups.new(name=OSSO_CORPO); g.add(list(range(len(me_k.vertices))), 1.0, 'REPLACE')
        ob_k.parent = G; ob_k.matrix_parent_inverse = G.matrix_world.inverted()
        ob_k.modifiers.new("Armature", 'ARMATURE').object = G
        novos.append((ob_k, [alvo_c[i] for i in manter]))
    bpy.data.objects.remove(ob_c, do_unlink=True)
for a in alca_obs: montar(MOCHILA + "_" + a.name.split("_")[-1].lower(), [a], pesos_pele)
bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get()
for ob, alvo in novos:
    me = ob.evaluated_get(dg).to_mesh(); err = max((ob.matrix_world @ v.co - q).length for v, q in zip(me.vertices, alvo)); ob.evaluated_get(dg).to_mesh_clear()
    print(ob.name, "vértices", len(alvo), "erro posado de volta (mm):", round(err * 1000, 2))
# exporta: só o esqueleto e estas peças
for o in sc.objects: o.select_set(False)
G.select_set(True)
for ob, _ in novos: ob.select_set(True)
bpy.context.view_layer.objects.active = G
destino = os.path.join(SAIDA, MOCHILA + ".glb")
G.data.pose_position = 'REST'
try:
    bpy.ops.export_scene.gltf(filepath=destino, export_format='GLB', use_selection=True, export_skins=True,
                              export_animations=False, export_apply=False, export_yup=True)
finally:
    G.data.pose_position = 'POSE'
print("GLB", destino, os.path.getsize(destino) // 1024, "KB")
for ob, _ in novos: ob.hide_set(True)
