# P11 (25/11/2026) — roda DENTRO do Blender ao vivo: aplica no Moletom_CORRIGIDO a forma e os pesos calculados pelo
# p11_forma.py (um .npz com a posição de cada vértice do Blender e a matriz de pesos), refaz as normais e cria as poses reais
# do jogo como malhas paradas para olhar a axila. Nada vai para Assets.
import bpy, sys, os, importlib, numpy as np
AQ = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-23\p11_manga_moletom"
if AQ not in sys.path: sys.path.insert(0, AQ)
import p11_asset, p11_menino; importlib.reload(p11_asset); importlib.reload(p11_menino)
MAL = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\AvatarProprio\Malhas"
ASSET = os.path.join(MAL, "WardrobeGear_rec7sgn6TKR4EGZHs_m_10.asset")


def aplicar(nome_obj, f_forma):
    ob = bpy.data.objects[nome_obj]; me = ob.data; z = np.load(f_forma); P = z["pos_blender"]; nv = len(me.vertices)
    assert len(P) == nv, (len(P), nv)
    co = np.zeros(nv * 3); me.vertices.foreach_get("co", co); co = co.reshape(nv, 3)
    d = np.linalg.norm(P - co, axis=1)
    me.vertices.foreach_set("co", P.ravel()); me.update()
    rel = {"vertices": nv, "mexeram_agora": int((d > 1e-6).sum()), "max_mm": float(d.max() * 1000)}
    if "D" in z.files:
        D = z["D"]; quem = np.where(z["peso_novo"])[0]; nb = D.shape[1]; assert nb == len(ob.vertex_groups)
        for i in quem:
            i = int(i)
            for g in ob.vertex_groups: g.remove([i])
            for b in np.nonzero(D[i] > 0)[0]: ob.vertex_groups[int(b)].add([i], float(D[i, b]), 'REPLACE')
        rel["pesos_novos"] = int(len(quem))
    return rel


def limitar_pesos(nome_obj, n=4):
    """Todo vértice com no máximo 4 ossos, somando 1 (o que o Unity usa). Só mexe em quem passa de 4 ou não soma 1."""
    ob = bpy.data.objects[nome_obj]; mud = 0
    for v in ob.data.vertices:
        gs = sorted(((g.weight, g.group) for g in v.groups if g.weight > 0), reverse=True)
        tot = sum(w for w, _ in gs[:n])
        if len(v.groups) > n or abs(sum(w for w, _ in gs) - 1) > 1e-5 or len(gs) != len(v.groups):
            for g in list(v.groups): ob.vertex_groups[g.group].remove([v.index])
            for w, gi in gs[:n]: ob.vertex_groups[gi].add([v.index], w / tot, 'REPLACE')
            mud += 1
    return mud


def normais(nome_obj, ref="Moletom_ORIGINAL"):
    """Normais por canto: vértice original que NÃO mexeu fica com a normal do asset; vértice novo ou que mexeu fica com a
    normal lisa da superfície nova. É a mesma regra do exportador para o Unity."""
    ob = bpy.data.objects[nome_obj]; me = ob.data; a = p11_asset.ler_asset(ASSET); nrm_a = p11_asset.unity_para_blender(a["nrm"])
    pos_a = p11_asset.unity_para_blender(a["pos"])
    nl = len(me.loops); nv = len(me.vertices)
    lv = np.zeros(nl, np.int32); me.loops.foreach_get("vertex_index", lv)
    ov = np.zeros(nl, np.int32); me.attributes["orig_v"].data.foreach_get("value", ov)
    co = np.zeros(nv * 3); me.vertices.foreach_get("co", co); co = co.reshape(nv, 3)
    if me.has_custom_normals:
        with bpy.context.temp_override(object=ob, active_object=ob, selected_objects=[ob]):
            bpy.ops.mesh.customdata_custom_splitnormals_clear()
    me.update(); vn = np.zeros(nv * 3); me.vertices.foreach_get("normal", vn); vn = vn.reshape(nv, 3)
    parado = (ov >= 0) & (np.linalg.norm(co[lv] - pos_a[np.maximum(ov, 0)], axis=1) < 1e-6)
    # transição: vértice parado encostado num que mexeu mistura as duas normais? Não: fica a do asset (ele não saiu do lugar).
    n = np.where(parado[:, None], nrm_a[np.maximum(ov, 0)], vn[lv])
    n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12)
    me.normals_split_custom_set(n.tolist()); me.update()
    return {"cantos": nl, "cantos_com_normal_do_asset": int(parado.sum()), "cantos_com_normal_nova": int((~parado).sum())}


def D_de(ob):
    nv = len(ob.data.vertices); D = np.zeros((nv, len(ob.vertex_groups)))
    for v in ob.data.vertices:
        for g in v.groups: D[v.index, g.group] = g.weight
    return D / np.maximum(D.sum(1, keepdims=True), 1e-12)


def posar(nome_obj, rot, A, nome_novo, col, cor=None, desloc=(0, 0, 0)):
    """Malha parada = o objeto na pose do quadro 'rot' (mesma conta do jogo: soma dos ossos por peso, transformações do quadro)."""
    ob = bpy.data.objects[nome_obj]; me = ob.data; nv = len(me.vertices)
    co = np.zeros(nv * 3); me.vertices.foreach_get("co", co); R = p11_asset.blender_para_unity(co.reshape(nv, 3)); D = D_de(ob)
    po = p11_asset.ler_asset(os.path.join(MAL, ob["p11_asset"] + ".asset"))["po"]
    Q = p11_menino.Corpo(R, D, po).posar(A)                  # modelo exato do jogo: forma menino + ossos do quadro
    velho = bpy.data.objects.get(nome_novo)
    if velho is not None:
        m_ = velho.data; bpy.data.objects.remove(velho, do_unlink=True)
        if m_.users == 0: bpy.data.meshes.remove(m_)
    m2 = me.copy(); m2.name = nome_novo
    if m2.has_custom_normals:
        o_tmp = bpy.data.objects.new("_tmp", m2); col.objects.link(o_tmp)
        with bpy.context.temp_override(object=o_tmp, active_object=o_tmp, selected_objects=[o_tmp]):
            bpy.ops.mesh.customdata_custom_splitnormals_clear()
        bpy.data.objects.remove(o_tmp, do_unlink=True)
    m2.vertices.foreach_set("co", p11_asset.unity_para_blender(Q).ravel()); m2.update()
    o2 = bpy.data.objects.new(nome_novo, m2); col.objects.link(o2); o2.location = desloc
    if cor: o2.color = cor
    return o2
