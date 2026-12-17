# P11 (25/11/2026) — roda DENTRO do Blender ao vivo: tira de um objeto do moletom os vetores no espaço/ordem do Unity.
# NÃO grava nada em Assets: só um .npz em tools/.../medidas/ para o medidor (p11_medir.py) e, depois da aprovação, para o
# gerador do arquivo que o Unity importa (p11_gerar_unity.py).
# Regra de separação dos vértices (o Unity precisa de 1 vértice por posição+UV+normal):
#   - canto de vértice ORIGINAL (atributo de vértice p11_solda0 >= 0): usa o vértice de origem do canto (atributo "orig_v"):
#     a separação do asset original fica exatamente como era;
#   - canto de vértice NOVO (criado pelos loops novos): 1 vértice por (vértice soldado, UV).
# Saída (.npz): pos, W(4), I(4), tri, uv(2), orig (índice no asset original ou -1), solda (índice do vértice no Blender),
#               nrm (normal lisa do Blender por vértice soldado, no espaço do Unity), mexeu (vértice original que saiu do lugar).
import bpy, sys, os, importlib, numpy as np
AQ = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-23\p11_manga_moletom"
if AQ not in sys.path: sys.path.insert(0, AQ)
import p11_asset; importlib.reload(p11_asset)


def marcar_origem(ob):
    """Antes de qualquer edição: cada vértice guarda o próprio índice (p11_solda0). Vértice criado depois fica com -1."""
    me = ob.data
    if "p11_solda0" not in me.attributes:
        at = me.attributes.new("p11_solda0", 'INT', 'POINT'); at.data.foreach_set("value", np.arange(len(me.vertices), dtype=np.int32))
    return len(me.vertices)


def vetores(ob):
    me = ob.data; nv = len(me.vertices); nl = len(me.loops); npol = len(me.polygons)
    assert all(len(p.vertices) == 3 for p in me.polygons), "malha tem de estar triangulada"
    co = np.zeros(nv * 3); me.vertices.foreach_get("co", co); co = co.reshape(nv, 3)
    lv = np.zeros(nl, np.int32); me.loops.foreach_get("vertex_index", lv)
    uv = np.zeros(nl * 2); me.uv_layers["UV0"].data.foreach_get("uv", uv); uv = uv.reshape(nl, 2)
    ov = np.zeros(nl, np.int32); me.attributes["orig_v"].data.foreach_get("value", ov)
    s0 = np.zeros(nv, np.int32); me.attributes["p11_solda0"].data.foreach_get("value", s0)
    vn = np.zeros(nv * 3); me.vertices.foreach_get("normal", vn); vn = vn.reshape(nv, 3)
    nb = len(ob.vertex_groups); D = np.zeros((nv, nb))
    for v in me.vertices:
        for g in v.groups: D[v.index, g.group] = g.weight
    ls = np.zeros(npol, np.int32); me.polygons.foreach_get("loop_start", ls)
    return dict(co=co, lv=lv, uv=uv, ov=ov, s0=s0, vn=vn, D=D, ls=ls)


def exportar(nome_obj, arquivo, asset_ref=None):
    ob = bpy.data.objects[nome_obj]; z = vetores(ob); nv = len(z["co"])
    a = p11_asset.ler_asset(asset_ref) if asset_ref else None
    novo = z["s0"] < 0
    chaves = {}; split_de_loop = np.zeros(len(z["lv"]), np.int64); S = []      # S: (solda, uv, orig)
    for l in range(len(z["lv"])):
        v = int(z["lv"][l])
        k = ("n", v, round(float(z["uv"][l, 0]), 6), round(float(z["uv"][l, 1]), 6)) if novo[v] else ("o", int(z["ov"][l]))
        i = chaves.get(k)
        if i is None:
            i = len(S); chaves[k] = i; S.append((v, z["uv"][l].copy(), -1 if novo[v] else int(z["ov"][l])))
        split_de_loop[l] = i
    solda = np.array([s[0] for s in S]); uvs = np.array([s[1] for s in S]); orig = np.array([s[2] for s in S])
    pos = p11_asset.blender_para_unity(z["co"][solda]); nrm = p11_asset.blender_para_unity(z["vn"][solda])
    tri = split_de_loop.reshape(-1, 3)[:, [0, 2, 1]]                              # troca de mão: inverte a ordem
    D = z["D"][solda]; D = D / D.sum(1, keepdims=True)
    I = np.argsort(-D, axis=1)[:, :4]; W = np.take_along_axis(D, I, 1); W = W / W.sum(1, keepdims=True)
    rel = {"vertices_blender": nv, "vertices_unity": len(S), "triangulos": len(tri), "novos_blender": int(novo.sum()),
           "ossos_por_vertice_max": int((z["D"] > 1e-6).sum(1).max()), "peso_cortado_max": float(1 - np.sort(D, 1)[:, -4:].sum(1).min())}
    mexeu = np.zeros(len(S), bool)
    if a is not None:
        o = orig >= 0
        # coerência: o vértice de origem de cada canto original tem o MESMO UV do asset
        rel["uv_dif_max_originais"] = float(np.abs(uvs[o] - a["uv"][orig[o], :2]).max()) if o.any() else 0.0
        d = np.linalg.norm(pos[o] - a["pos"][orig[o]], axis=1); mexeu[o] = d > 1e-6
        rel["originais_que_mexeram"] = int(mexeu.sum()); rel["maior_deslocamento_mm"] = float(d.max() * 1000) if o.any() else 0.0
        rel["originais_presentes"] = int(len(np.unique(orig[o]))); rel["originais_no_asset"] = int(a["nv"])
        Da = np.zeros((a["nv"], len(a["bp"])))
        for k in range(4): np.add.at(Da, (np.arange(a["nv"]), a["I"][:, k]), a["W"][:, k])
        rel["pesos_dif_max_originais"] = float(np.abs(D[o] - Da[orig[o]]).max())
    os.makedirs(os.path.dirname(arquivo), exist_ok=True)
    np.savez(arquivo, pos=pos, W=W, I=I, tri=tri, uv=uvs, orig=orig, solda=solda, nrm=nrm, mexeu=mexeu)
    return rel
