# t17 rodada17 — utilidades: matrizes do esqueleto por quadro <-> ação (location/rotation_quaternion/scale de TODOS os ossos)
import bpy
from mathutils import Matrix
sc = bpy.context.scene
G = bpy.data.objects['Genies']
ORDEM = []
def _ordem():
    if ORDEM: return ORDEM
    def rec(b):
        ORDEM.append(b.name)
        for c in b.children: rec(c)
    for b in G.data.bones:
        if b.parent is None: rec(b)
    return ORDEM
def basis_de(Ms):
    """Ms {osso: matriz no espaço da armadura} -> {osso: matrix_basis}"""
    out = {}
    for n in _ordem():
        b = G.data.bones[n]; R = b.matrix_local
        if b.parent is None: out[n] = R.inverted() @ Ms[n]
        else:
            P = b.parent; out[n] = (Ms[P.name] @ P.matrix_local.inverted() @ R).inverted() @ Ms[n]
    return out
def gravar_acao(nome, quadros):
    """quadros: lista (frame, {osso: matriz armadura}) -> ação nova com chaves em todo quadro"""
    old = bpy.data.actions.get(nome)
    if old: bpy.data.actions.remove(old)
    a = bpy.data.actions.new(nome); a.use_fake_user = True
    G.animation_data_create(); G.animation_data.action = a
    for pb in G.pose.bones: pb.rotation_mode = 'QUATERNION'
    bas = [(f, basis_de(Ms)) for f, Ms in quadros]
    for n in _ordem():
        L = [(f, B[n].decompose()) for f, B in bas]
        qs = []; prev = None
        for f, d in L:
            q = d[1].copy()
            if prev is not None and prev.dot(q) < 0: q.negate()
            qs.append(q); prev = q
        for path, k, vals in (('location', 3, [d[0] for f, d in L]), ('rotation_quaternion', 4, qs), ('scale', 3, [d[2] for f, d in L])):
            for i in range(k):
                fc = a.fcurve_ensure_for_datablock(G, f'pose.bones["{n}"].{path}', index=i, group_name=n)
                co = []
                for (f, d), v in zip(L, vals): co += [f, v[i]]
                fc.keyframe_points.add(len(L)); fc.keyframe_points.foreach_set('co', co)
                for kp in fc.keyframe_points: kp.interpolation = 'LINEAR'
                fc.update()
    return a
def matrizes(obj, f):
    sc.frame_set(f); bpy.context.view_layer.update()
    return {pb.name: (obj.matrix_world @ pb.matrix).copy() for pb in obj.pose.bones}
