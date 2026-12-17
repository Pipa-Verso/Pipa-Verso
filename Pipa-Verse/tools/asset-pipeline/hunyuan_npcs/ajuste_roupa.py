"""Encaixe de roupa do ArtForge (casca de parede dupla) no corpo Genies em pose de bind.

Deformação suave, sem mexer ponto a ponto:
  1. escala uniforme + posição (largura dos ombros, gola no pescoço);
  2. cada ponto da roupa é "tronco" ou "braço E/D" pelo osso dominante do ponto
     mais próximo do corpo;
  3. a manga gira em torno do ombro até o eixo dela alinhar com o do braço;
  4. em fatias ao longo do eixo (tronco: altura; braço: comprimento) e 16 setores
     ao redor dele, calcula quanto a parede de DENTRO precisa abrir para ficar
     a FOLGA do corpo; o campo é suavizado e aplicado como alargamento radial
     (só abre, nunca fecha) — as duas paredes andam juntas, a forma fica.
"""
import bpy
import bmesh
import numpy as np
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree

FOLGA = 0.008
SETORES = 16


def _pontos(obj, avaliado=True):
    if avaliado:
        dg = bpy.context.evaluated_depsgraph_get()
        me = obj.evaluated_get(dg).to_mesh()
        P = np.array([obj.matrix_world @ v.co for v in me.vertices])
        obj.evaluated_get(dg).to_mesh_clear()
        return P
    return np.array([obj.matrix_world @ v.co for v in obj.data.vertices])


def regioes_corpo(corpo):
    """Rótulo por vértice do corpo: 0 tronco, 1 braço esquerdo, 2 braço direito, 3 outro (cabeça/pernas)."""
    nomes = {g.index: g.name for g in corpo.vertex_groups}
    lab = np.full(len(corpo.data.vertices), 3)
    for v in corpo.data.vertices:
        if not v.groups:
            continue
        g = max(v.groups, key=lambda x: x.weight)
        n = nomes[g.group]
        if n.startswith(('LeftArm', 'LeftForeArm', 'LeftHand')):
            lab[v.index] = 1
        elif n.startswith(('RightArm', 'RightForeArm', 'RightHand')):
            lab[v.index] = 2
        elif n.startswith(('Spine', 'Hips', 'Neck', 'LeftShoulder', 'RightShoulder', 'LeftUpLeg', 'RightUpLeg')):
            lab[v.index] = 0
    return lab


def _eixo_pca(P):
    c = P.mean(0)
    u, s, vt = np.linalg.svd(P - c, full_matrices=False)
    return c, vt[0]


def _base(eixo):
    a = np.array([0, 0, 1.0]) if abs(eixo[2]) < 0.9 else np.array([1.0, 0, 0])
    u = np.cross(eixo, a); u /= np.linalg.norm(u)
    w = np.cross(eixo, u)
    return u, w


def _campo(Pc, Pr, origem, eixo, passo=0.01, folga=FOLGA, sigma_t=2.0, sigma_s=1.5):
    """Fator de abertura por (fatia, setor): corpo Pc, roupa (parede de dentro) Pr."""
    u, w = _base(eixo)

    def cil(P):
        d = P - origem
        t = d @ eixo
        r = d - np.outer(t, eixo)
        ang = np.arctan2(r @ w, r @ u)
        return t, np.linalg.norm(r, axis=1), ang

    tc, rc, ac = cil(Pc)
    tr, rr, ar = cil(Pr)
    t0, t1 = tr.min(), tr.max()
    nt = max(int((t1 - t0) / passo) + 1, 2)
    F = np.ones((nt, SETORES))
    ic = np.clip(((tc - t0) / passo).astype(int), -1, nt)
    ir = np.clip(((tr - t0) / passo).astype(int), 0, nt - 1)
    sc = ((ac + np.pi) / (2 * np.pi) * SETORES).astype(int) % SETORES
    sr = ((ar + np.pi) / (2 * np.pi) * SETORES).astype(int) % SETORES
    for i in range(nt):
        for s in range(SETORES):
            mc = (ic == i) & (sc == s)
            mr = (ir == i) & (sr == s)
            if not mc.any() or not mr.any():
                continue
            corpo_max = rc[mc].max()
            roupa_min = np.percentile(rr[mr], 5)  # parede de dentro
            if roupa_min > 1e-4:
                F[i, s] = max(1.0, (corpo_max + folga) / roupa_min)
    # suaviza (gaussiana separável; o setor é circular) mantendo o máximo local razoável
    def suav(M, sig, eixo_, circ):
        k = np.arange(-3 * int(np.ceil(sig)), 3 * int(np.ceil(sig)) + 1)
        g = np.exp(-0.5 * (k / sig) ** 2); g /= g.sum()
        if circ:
            return sum(g[j] * np.roll(M, k[j], axis=eixo_) for j in range(len(k)))
        Mp = np.pad(M, [(len(k) // 2, len(k) // 2) if a == eixo_ else (0, 0) for a in range(2)], mode='edge')
        return sum(g[j] * np.take(Mp, range(j, j + M.shape[eixo_]), axis=eixo_) for j in range(len(k)))
    # dilata (máximo na vizinhança 5 fatias x 3 setores) e só então suaviza:
    # assim a suavização não deixa o corpo escapar onde precisava abrir
    D = F.copy()
    for di in (-2, -1, 1, 2):
        D = np.maximum(D, np.roll(np.pad(F, ((2, 2), (0, 0)), mode='edge'), di, axis=0)[2:-2])
    D = np.maximum(D, np.maximum(np.roll(D, 1, axis=1), np.roll(D, -1, axis=1)))
    G = np.maximum(suav(suav(D, sigma_t, 0, False), sigma_s, 1, True), 1.0)

    def aplicar(P):
        t, r, a = cil(P)
        fi = np.clip((t - t0) / passo, 0, nt - 1)
        i0 = np.floor(fi).astype(int); i1 = np.minimum(i0 + 1, nt - 1); ft = fi - i0
        fs = (a + np.pi) / (2 * np.pi) * SETORES - 0.5
        s0 = np.floor(fs).astype(int) % SETORES; s1 = (s0 + 1) % SETORES; fsx = fs - np.floor(fs)
        f = ((1 - ft) * ((1 - fsx) * G[i0, s0] + fsx * G[i0, s1]) + ft * ((1 - fsx) * G[i1, s0] + fsx * G[i1, s1]))
        d = P - origem
        tt = d @ eixo
        rv = d - np.outer(tt, eixo)
        return origem + np.outer(tt, eixo) + rv * f[:, None], f
    return aplicar


def encaixar(corpo, roupa, ombro_largura_alvo, z_gola, contexto=None, log=print):
    """Encaixa a roupa (objeto recém-importado, sem transformações estranhas) no corpo em bind."""
    Pc = _pontos(corpo)
    labc = regioes_corpo(corpo)
    # 1) escala uniforme e posição
    roupa.location = (0, 0, 0); roupa.rotation_mode = 'XYZ'; roupa.rotation_euler = (0, 0, 0); roupa.scale = (1, 1, 1)
    bpy.context.view_layer.update()
    R = _pontos(roupa, False)
    zr0, zr1 = R[:, 2].min(), R[:, 2].max()
    faixa = R[(R[:, 2] > zr1 - 0.25 * (zr1 - zr0)) & (R[:, 2] < zr1 - 0.15 * (zr1 - zr0))]
    largura_ombro_roupa = faixa[:, 0].max() - faixa[:, 0].min()
    s = ombro_largura_alvo / largura_ombro_roupa
    tronco = Pc[labc == 0]
    fat = tronco[np.abs(tronco[:, 2] - (z_gola - 0.2)) < 0.02]
    cx, cy = (fat[:, 0].max() + fat[:, 0].min()) / 2, (fat[:, 1].max() + fat[:, 1].min()) / 2
    M = Matrix.Translation((cx, cy, z_gola - zr1 * s)) @ Matrix.Scale(s, 4)
    me = roupa.data
    for v in me.vertices:
        v.co = M @ v.co
    me.update()
    log(f'escala uniforme {s:.4f}')
    # 2) partes da roupa pelo corpo mais próximo
    bm = bmesh.new()
    dg = bpy.context.evaluated_depsgraph_get()
    bm.from_object(corpo, dg); bm.transform(corpo.matrix_world)
    bvh = BVHTree.FromBMesh(bm)
    bm.verts.ensure_lookup_table(); bm.faces.ensure_lookup_table()
    R = np.array([v.co[:] for v in me.vertices])
    labr = np.zeros(len(R), int)
    for i, p in enumerate(R):
        loc, nrm, f, d = bvh.find_nearest(Vector(p))
        if f is None:
            continue
        vs = [vv.index for vv in bm.faces[f].verts]
        labr[i] = np.bincount(labc[vs], minlength=4).argmax()
    bm.free()
    labr[labr == 3] = 0
    log('pontos por parte (tronco, braco E, braco D): ' + str(np.bincount(labr, minlength=3)[:3].tolist()))
    # 3) manga alinhada ao braço (rotação em volta do ombro, com transição)
    for lado in (1, 2):
        mr = labr == lado
        if mr.sum() < 50:
            continue
        braco = Pc[labc == lado]
        cb, eb = _eixo_pca(braco)
        cr, er = _eixo_pca(R[mr])
        if eb @ (cb - tronco.mean(0)) < 0: eb = -eb
        if er @ (cr - tronco.mean(0)) < 0: er = -er
        # ombro: ponto do braço mais perto do tronco
        ombro = braco[np.argmin((braco - cb) @ eb)]
        q = Vector(er).rotation_difference(Vector(eb))
        Rm = np.array(q.to_matrix())
        ang = np.degrees(q.angle)
        # peso: 1 na manga, cai a 0 em ~4 cm para dentro do tronco
        dist_ombro = (R - ombro) @ eb
        peso = np.clip((dist_ombro + 0.04) / 0.06, 0, 1) * (np.isin(labr, [lado]) | (dist_ombro > -0.04))
        rot = (R - ombro) @ Rm.T + ombro
        R = R + (rot - R) * peso[:, None]
        log(f'manga {"E" if lado == 1 else "D"}: girada {ang:.1f} graus para o eixo do braco')
    # 4) folga: tronco (eixo vertical) e braços (eixo do braço)
    novo = R.copy()
    eixo_t = np.array([0, 0, 1.0]); origem_t = np.array([cx, cy, 0.0])
    m0 = labr == 0
    ap = _campo(tronco, R[m0], origem_t, eixo_t)
    novo[m0], f0 = ap(R[m0])
    log(f'tronco: abertura max {f0.max():.3f}, media {f0.mean():.3f}')
    for lado in (1, 2):
        mr = labr == lado
        if mr.sum() < 50:
            continue
        braco = Pc[labc == lado]
        cb, eb = _eixo_pca(braco)
        ap = _campo(braco, R[mr], cb, eb)
        novo[mr], fb = ap(R[mr])
        log(f'braco {lado}: abertura max {fb.max():.3f}')
    for i, v in enumerate(me.vertices):
        v.co = Vector(novo[i])
    me.update()
    # conferência: quanto do corpo ainda fica fora da roupa (raio do corpo para fora)
    return labr
