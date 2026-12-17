# 11/11/2026 — poses de teste do braço (cotovelo, punho, ombro) no esqueleto plano *Bind, só para medir e fotografar.
# Cada pose gira, em volta da junta do PRÓPRIO esqueleto (o pivô que o jogo usa), todos os ossos que vêm depois dela.
# Mede: razão das arestas do braço (esticamento), triângulos virados e pares de triângulos da pele que se atravessam
# (pele entrando na pele), comparando com o repouso.
import bpy, numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

POSES = {   # (junta, eixo, graus)
    'cotovelo_90': [('cotovelo', 'flex', 90)],
    'cotovelo_130': [('cotovelo', 'flex', 130)],
    'punho_flex_60': [('punho', 'flex', 60)],
    'punho_ext_50': [('punho', 'flex', -50)],
    'braco_baixo_35': [('ombro', 'aduz', 35)],
    'braco_frente_80': [('ombro', 'flex', 80)],
}


def ossos_depois(arm, lado, junta):
    nomes = [b.name for b in arm.data.bones if b.name.startswith(lado)]
    if junta == 'ombro': return [n for n in nomes if 'Arm' in n or 'Hand' in n]
    if junta == 'cotovelo': return [n for n in nomes if 'ForeArm' in n or 'Hand' in n]
    return [n for n in nomes if 'Hand' in n]


def zerar(arm):
    for pb in arm.pose.bones: pb.matrix_basis.identity()
    bpy.context.view_layer.update()


def posar(arm, nome, lado='Left'):
    zerar(arm); bo = arm.data.bones
    S = bo[lado + 'ArmTwist1Bind'].head_local; E = bo[lado + 'ForeArmTwist1Bind'].head_local; W = bo[lado + 'HandBind'].head_local
    M1 = bo[lado + 'HandMiddle1Bind'].head_local
    frente = Vector((0, -1, 0))
    T = Matrix.Identity(4)
    for junta, tipo, g in POSES[nome]:
        if junta == 'ombro':
            piv = S; d = (E - S).normalized()
            k = d.cross(frente).normalized() if tipo == 'flex' else Vector((0, 1 if lado == 'Left' else -1, 0))
        elif junta == 'cotovelo':
            piv = E; d = (W - E).normalized(); k = d.cross(frente).normalized()
        else:
            piv = W; d = (M1 - W).normalized(); n = d.cross(Vector((0, 1, 0))).normalized()
            if lado == 'Right': n = Vector((-n.x, n.y, n.z))
            k = d.cross(n).normalized(); g = -g      # + = para o lado da palma (mesmo sentido dos dedos em maos_poses)
        R = Matrix.Translation(piv) @ Matrix.Rotation(np.radians(g), 4, k) @ Matrix.Translation(-piv)
        nomes = sorted(ossos_depois(arm, lado, junta), key=lambda nm: len(arm.pose.bones[nm].parent_recursive))
        alvo = {nm: R @ arm.pose.bones[nm].matrix.copy() for nm in nomes}   # captura antes (filhos já seguem o pai)
        for nm in nomes:
            arm.pose.bones[nm].matrix = alvo[nm]
            bpy.context.view_layer.update()


def medir(obj, arm, nome, lado='Left'):
    me = obj.data; n = len(me.vertices)
    x = np.zeros(n * 3); me.shape_keys.key_blocks['Digo'].data.foreach_get('co', x); R0 = x.reshape(-1, 3)
    gis = {g.index for g in obj.vertex_groups if g.name.startswith(lado) and ('Arm' in g.name or 'Hand' in g.name)}
    hv = np.array([any(g.group in gis and g.weight > 0.05 for g in v.groups) for v in me.vertices])
    ed = np.array([e.vertices[:] for e in me.edges]); ed = ed[hv[ed].any(1)]
    me.calc_loop_triangles(); tri_all = np.array([t.vertices[:] for t in me.loop_triangles])
    sel = hv[tri_all].any(1); tri = tri_all[sel]
    nr = lambda X: np.cross(X[tri[:, 1]] - X[tri[:, 0]], X[tri[:, 2]] - X[tri[:, 0]])
    L0 = np.linalg.norm(R0[ed[:, 0]] - R0[ed[:, 1]], axis=1); N0 = nr(R0)
    posar(arm, nome, lado)
    e = obj.evaluated_get(bpy.context.evaluated_depsgraph_get())
    X = np.array([tuple(v.co) for v in e.data.vertices])
    r = np.linalg.norm(X[ed[:, 0]] - X[ed[:, 1]], axis=1) / L0
    vir = int(((nr(X) * N0).sum(1) <= 0).sum())
    # pele atravessando pele: pares de triângulos do braço que se cruzam sem dividir vértice
    bvh = BVHTree.FromPolygons([Vector(v) for v in X], [tuple(t) for t in tri])
    pares = [(a, b) for a, b in bvh.overlap(bvh) if a < b and not (set(tri[a]) & set(tri[b]))]
    zerar(arm)
    return dict(min=round(float(r.min()), 3), max=round(float(r.max()), 3), p1=round(float(np.percentile(r, 1)), 3),
                p99=round(float(np.percentile(r, 99)), 3), virados=vir, cruzados=len(pares))
