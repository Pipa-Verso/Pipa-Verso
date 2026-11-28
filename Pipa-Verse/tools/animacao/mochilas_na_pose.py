# Traz as 6 mochilas/bolsas integradas no Unity (Resources/MochilasGenies/*.glb) para o golpes_genies.blend, presas no
# esqueleto Genies daqui (mesmos nomes de osso), e mede em TODOS os quadros da ação ACAO: menor distância de cada mochila
# aos braços/mãos do avatar e à pipa (pipa_loja_ref), e se entra no corpo. Deixa só MOSTRAR visível.
import bpy, os
from mathutils import Vector
from mathutils.bvhtree import BVHTree
ACAO = globals().get("ACAO", "segurar_pipa"); MOSTRAR = globals().get("MOSTRAR", "mochila_azul_laranja")
D = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Resources\MochilasGenies"
IDS = ["mochila_azul_laranja", "mochila_montblank", "mochila_converse", "mochila_kawaii", "mochila_liderpapel", "mochila_bat"]
sc = bpy.context.scene; G = bpy.data.objects["Genies"]
col = bpy.data.collections.get("MochilasNaPose") or bpy.data.collections.new("MochilasNaPose")
if col.name not in sc.collection.children: sc.collection.children.link(col)
for m in IDS:
    if any(o.get("mochila") == m for o in col.objects): continue
    antes = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=os.path.join(D, m + ".glb"))
    novos = [o for o in bpy.data.objects if o not in antes]
    for o in novos:
        for c in list(o.users_collection): c.objects.unlink(o)
        if o.type == 'MESH':
            col.objects.link(o); o["mochila"] = m
            mw = o.matrix_world.copy(); o.parent = G; o.matrix_world = mw
            for md in list(o.modifiers):
                if md.type == 'ARMATURE': md.object = G
    for o in novos:
        if o.type != 'MESH' and o.name in bpy.data.objects: bpy.data.objects.remove(o, do_unlink=True)
G.animation_data.action = bpy.data.actions[ACAO]
for o in col.objects: o.hide_set(o.get("mochila") != MOSTRAR)
M = bpy.data.objects["Default"]
GRP = {g.index: g.name for g in M.vertex_groups}
DONO = [GRP[max(v.groups, key=lambda x: x.weight).group] if v.groups else "" for v in M.data.vertices]
BRACO = ("LeftArm", "LeftForeArm", "LeftHand", "RightArm", "RightForeArm", "RightHand")
pipa = [bpy.data.objects.get("pipa_loja_ref")] + [o for o in bpy.data.objects if o.name.startswith("pipa_loja_vareta")]
pipa = [p for p in pipa if p is not None]
f0, f1 = map(int, bpy.data.actions[ACAO].frame_range)
res = {m: [9.0, 9.0, 0] for m in IDS}; PARTE = {m: set() for m in IDS}; FUNDO = {m: 0.0 for m in IDS}; REG = {m: set() for m in IDS}
DIRS = [Vector(d) for d in ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1))]
for fr in range(f0, f1 + 1, 2):
    sc.frame_set(fr); dg = bpy.context.evaluated_depsgraph_get()
    me = M.evaluated_get(dg).to_mesh(); vs = [M.matrix_world @ v.co for v in me.vertices]; fs = [tuple(p.vertices) for p in me.polygons]; M.evaluated_get(dg).to_mesh_clear()
    braco = BVHTree.FromPolygons(vs, [f for f in fs if any(DONO[i].startswith(BRACO) for i in f)])
    corpo = BVHTree.FromPolygons(vs, fs)
    pv, pf = [], []
    for p in pipa:
        mp = p.evaluated_get(dg).to_mesh(); b = len(pv); pv += [p.matrix_world @ v.co for v in mp.vertices]; pf += [tuple(b + i for i in q.vertices) for q in mp.polygons]; p.evaluated_get(dg).to_mesh_clear()
    arvp = BVHTree.FromPolygons(pv, pf) if pv else None
    for o in col.objects:
        m = o["mochila"]; mo = o.evaluated_get(dg).to_mesh(); ws = [o.matrix_world @ v.co for v in mo.vertices]; o.evaluated_get(dg).to_mesh_clear()
        for w in ws[::3]:
            res[m][0] = min(res[m][0], braco.find_nearest(w)[3])
            if arvp: res[m][1] = min(res[m][1], arvp.find_nearest(w)[3])
            loc, nrm, _, d = corpo.find_nearest(w)
            if loc is not None and (w - loc).dot(nrm) < -0.002:
                nb = sum(1 for dd in DIRS if (lambda h: h[0] is not None and h[1].dot(dd) > 0)(corpo.ray_cast(w + dd * 0.0005, dd, 0.6)))
                if nb >= 5: res[m][2] += 1; PARTE[m].add(o.name.split(".")[0] + '>' + DONO[fs[_][0]] if False else o.name.split(".")[0]); FUNDO[m] = max(FUNDO[m], d); REG[m].add(DONO[fs[corpo.find_nearest(w)[2]][0]].replace('Bind',''))
sc.frame_set(f0)
for m in IDS: print(f"{m}: menor distância ao braço/mão {res[m][0]*100:.1f} cm, à pipa {res[m][1]*100:.1f} cm, pontos dentro do corpo (amostra) {res[m][2]} {sorted(PARTE[m])} fundo {FUNDO[m]*100:.1f} cm em {sorted(REG[m])}")
