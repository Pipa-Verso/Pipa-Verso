# P11 (25/11/2026) — roda DENTRO do Blender ao vivo (MCP): importa o moletom rec7sgn6 do asset do Unity para o arquivo de
# aprovação. Cria: Moletom_ORIGINAL (intocado, referência), Moletom_CORRIGIDO (cópia para remodelar), a pele base
# (AvatarBase_recmdZ4c4ENEO817_6, a mesma que o P07 mede) e o esqueleto (25 ossos da peça, pelas bindposes).
# Malha SOLDADA por posição (o Unity duplica vértices nas costuras de UV/normal); cada canto guarda o índice do vértice de
# origem no atributo "orig_v" (para exportar de volta exatamente o que não mudou).
import bpy, bmesh, sys, os, importlib, numpy as np
AQ = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-23\p11_manga_moletom"
if AQ not in sys.path: sys.path.insert(0, AQ)
import p11_asset; importlib.reload(p11_asset)
MAL = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\AvatarProprio\Malhas"
PECA = "WardrobeGear_rec7sgn6TKR4EGZHs_m_10"; PELE = "AvatarBase_recmdZ4c4ENEO817_6"


def colecao(nome):
    c = bpy.data.collections.get(nome)
    if c is None: c = bpy.data.collections.new(nome); bpy.context.scene.collection.children.link(c)
    return c


def criar(nome, a, col, nomes_ossos=None, soldar=True):
    nv = a["nv"]; pb = p11_asset.unity_para_blender(a["pos"])
    if soldar:
        chave = np.round(a["pos"], 6); _, prim, g = np.unique(chave, axis=0, return_index=True, return_inverse=True); g = g.ravel()
    else: prim = np.arange(nv); g = np.arange(nv)
    # pesos iguais dentro de cada grupo soldado?
    D = np.zeros((nv, len(a["bp"])))
    for k in range(4): np.add.at(D, (np.arange(nv), a["I"][:, k]), a["W"][:, k])
    difp = float(np.abs(D - D[prim][g]).max())
    tri = a["tri"]; faces = g[tri][:, [0, 2, 1]]; cantos = tri[:, [0, 2, 1]]
    ok = (faces[:, 0] != faces[:, 1]) & (faces[:, 1] != faces[:, 2]) & (faces[:, 0] != faces[:, 2])
    me = bpy.data.meshes.new(nome); me.from_pydata(pb[prim].tolist(), [], faces[ok].tolist()); me.update()
    assert len(me.polygons) == int(ok.sum()), (len(me.polygons), int(ok.sum()))
    cv = cantos[ok].ravel()                                   # vértice de origem de cada canto, na ordem dos loops
    assert all(me.loops[i].vertex_index == g[cv[i]] for i in range(0, len(cv), 97))
    if "uv" in a:
        uvl = me.uv_layers.new(name="UV0"); uvl.data.foreach_set("uv", a["uv"][cv][:, :2].ravel())
    at = me.attributes.new("orig_v", 'INT', 'CORNER'); at.data.foreach_set("value", cv.astype(np.int32))
    me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
    if "nrm" in a:
        nb_ = p11_asset.unity_para_blender(a["nrm"]); me.normals_split_custom_set(nb_[cv].tolist())
    ob = bpy.data.objects.new(nome, me); col.objects.link(ob)
    nomes = nomes_ossos or ["osso_%02d" % i for i in range(len(a["bp"]))]
    for n in nomes: ob.vertex_groups.new(name=n)
    Dg = D[prim]
    for b in range(D.shape[1]):
        for i in np.nonzero(Dg[:, b] > 0)[0]: ob.vertex_groups[b].add([int(i)], float(Dg[i, b]), 'REPLACE')
    return ob, {"nv_unity": nv, "nv_soldado": len(prim), "tri": int(ok.sum()), "tri_degenerados": int((~ok).sum()), "dif_pesos_solda": difp}


def rodar():
    rel = {}
    a = p11_asset.ler_asset(os.path.join(MAL, PECA + ".asset")); s = p11_asset.ler_asset(os.path.join(MAL, PELE + ".asset"))
    # nomes dos ossos: pela posição de ligação, no esqueleto do arquivo aprovado dos corpos (Esq_Menino_antes), se existir
    nomes = None; arm = bpy.data.objects.get("Esq_Menino_antes")
    if arm is not None:
        pos = {b.name: np.array(arm.matrix_world @ b.head_local) for b in arm.data.bones}
        nomes = []; po = p11_asset.unity_para_blender(a["po"]); pior = 0.0
        ks = list(pos); P = np.array([pos[k] for k in ks])
        for i in range(len(po)):
            d = np.linalg.norm(P - po[i], axis=1); j = int(np.argmin(d)); nomes.append(ks[j]); pior = max(pior, float(d[j]))
        rel["nomes_ossos"] = nomes; rel["pior_distancia_osso_m"] = pior
        if len(set(nomes)) != len(nomes) or pior > 0.003: rel["aviso_nomes"] = "nomes ambíguos; usando osso_NN"; nomes = None
    for nome in ("Moletom_ORIGINAL", "Moletom_CORRIGIDO", "Pele_base"):
        o = bpy.data.objects.get(nome)
        if o is not None: bpy.data.objects.remove(o, do_unlink=True)
    cO = colecao("P11_ORIGINAL"); cC = colecao("P11_CORRIGIDO"); cP = colecao("P11_CORPO")
    o1, r1 = criar("Moletom_ORIGINAL", a, cO, nomes); rel["moletom"] = r1
    o2, _ = criar("Moletom_CORRIGIDO", a, cC, nomes)
    o3, r3 = criar("Pele_base", s, cP, None); rel["pele"] = r3
    for o in (o1, o2, o3): o["p11_asset"] = PECA if o is not o3 else PELE
    return rel


result = rodar()
