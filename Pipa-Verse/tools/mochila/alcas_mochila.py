# Tarefa 7 (05/10/2026): alças da mochila sobre o corpo do avatar Genies (Blender, ao vivo, para aprovação).
# Cada alça: topo da face das costas da mochila → por cima do ombro → desce pela frente do peito → por baixo da axila
# → volta pelas costas ao canto de baixo da mochila. Caminho guiado por pontos do tronco, projetado na superfície do
# TRONCO (sem os braços) com folga + meia espessura, suavizado (Catmull-Rom + relaxamento, re-projetando).
# Faixa de LARGURA × ESPESSURA, material da alça original. Pesos de pele copiados do corpo (deforma junto no jogo).
import bpy, bmesh, math
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
MOCHILA = globals().get("MOCHILA", "mochila_azul_laranja")
LARG, ESP, FOLGA = 0.032, 0.005, 0.004
OMBRO_MIN = 0.078                                  # distância mínima do centro do corpo no alto do ombro (m)
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; sc.frame_set(0)
P = lambda b: G.matrix_world @ G.pose.bones[b].head
CX = P("Hips").x
raiz = bpy.data.objects["VEST_" + MOCHILA]
pecas = [o for o in raiz.children if o.type == 'MESH' and not ("ALCA_ORIGINAL" in o.name) and not o.name.startswith("ALCA_")]
originais = [o for o in raiz.children if ("ALCA_ORIGINAL" in o.name)]
bag = [o.matrix_world @ v.co for o in pecas for v in o.data.vertices]
M = bpy.data.objects["Default"]
GRP = {g.index: g.name for g in M.vertex_groups}
DONO = [GRP[max(v.groups, key=lambda x: x.weight).group] if v.groups else "" for v in M.data.vertices]
dg = bpy.context.evaluated_depsgraph_get()
me = M.evaluated_get(dg).to_mesh(); vs = [M.matrix_world @ v.co for v in me.vertices]; fs = [tuple(p.vertices) for p in me.polygons]; M.evaluated_get(dg).to_mesh_clear()
BRACO = ("LeftArm", "LeftForeArm", "LeftHand", "RightArm", "RightForeArm", "RightHand")
# tronco = corpo sem os braços + rosto/pescoço (unified-face, outra malha): a alça não entra em nenhum dos dois
_F = bpy.data.objects["unified-face"]; _mf = _F.evaluated_get(dg).to_mesh()
_vf = [_F.matrix_world @ v.co for v in _mf.vertices]; _ff = [tuple(len(vs) + i for i in p.vertices) for p in _mf.polygons]; _F.evaluated_get(dg).to_mesh_clear()
tronco = BVHTree.FromPolygons(vs, [f for f in fs if not any(DONO[i].startswith(BRACO) for i in f)])          # guia o caminho
solido = BVHTree.FromPolygons(vs + _vf, [f for f in fs if not any(DONO[i].startswith(BRACO) for i in f)] + _ff)  # a faixa sai dele
braco_vs = [v for i, v in enumerate(vs) if DONO[i].startswith(BRACO)]
def na_pele(p, extra=0.0):
    loc, nrm, i, d = tronco.find_nearest(p)
    return loc + nrm * (FOLGA + ESP / 2 + extra), nrm
# face da mochila que encosta: menor y perto de (x, z)
def na_mochila(x, z):
    perto = [p for p in bag if abs(p.x - x) < 0.015 and abs(p.z - z) < 0.015]
    if not perto: perto = sorted(bag, key=lambda q: (q.x - x) ** 2 + (q.z - z) ** 2)[:20]
    p = min(perto, key=lambda q: q.y)
    return Vector((x, p.y - ESP / 2, z))
ys = sorted(p.y for p in bag); y_meio = ys[len(ys) // 2]
ztop = max(p.z for p in bag if abs(p.x - CX) < 0.05 and p.y < y_meio)       # topo da metade virada para o corpo (sem a alça de mão)
zbot = min(p.z for p in bag)
yb = P("Spine2").y
# pontos de prender as alças pela largura desta mochila (na azul aprovada: 5,5 cm e 10 cm com 25 cm de largura)
LARG_BAG = max(p.x for p in bag) - min(p.x for p in bag)
X_TOPO, X_BAIXO = min(0.055, LARG_BAG * 0.22), min(0.10, LARG_BAG * 0.40)
_bvs, _bfs = [], []
for _o in pecas:
    _b = len(_bvs); _bvs += [_o.matrix_world @ v.co for v in _o.data.vertices]; _bfs += [tuple(_b + i for i in p.vertices) for p in _o.data.polygons]
arv_bag = BVHTree.FromPolygons(_bvs, _bfs)
CENTRO_BAG = sum(_bvs, Vector((0, 0, 0))) / len(_bvs)
def entrar_na_mochila(p, vizinho):
    """pontos que levam a ponta da alça 1,2 cm para DENTRO da mochila (costurada), pela normal da superfície"""
    loc, nrm, _, _ = arv_bag.find_nearest(p)
    para_centro = (CENTRO_BAG - loc).normalized()
    if (-nrm).dot(para_centro) < 0: nrm = -nrm                     # normal virada para dentro (painel novo): corrige
    dentro = (-nrm + (p - vizinho).normalized() * 0.5).normalized()
    return [loc + dentro * 0.006, loc + dentro * 0.012]
COSTURA = 0.002                                     # a ponta da alça entra 2 mm na mochila (costurada, nunca no ar)
def ponta_na_mochila(x, em_cima):
    """ponto da face da mochila virada para o corpo, na coluna x: 2 cm abaixo da borda de cima (ou 3 cm acima da de baixo),
    medido na superfície REAL naquela coluna (topo arredondado é mais baixo nos lados)"""
    col = [p for p in bag if abs(p.x - x) < 0.008 and p.y < y_meio]
    if len(col) < 5: col = sorted([p for p in bag if p.y < y_meio], key=lambda q: abs(q.x - x))[:60]
    z = (max(p.z for p in col) - 0.02) if em_cima else (min(p.z for p in col) + 0.03)
    faixa_ = [p for p in col if abs(p.z - z) < 0.01] or sorted(col, key=lambda q: abs(q.z - z))[:10]
    face = min(faixa_, key=lambda q: q.y)
    return Vector((x, face.y - ESP / 2 + COSTURA, z))
def caminho(l):
    s = 1.0 if l == "Left" else -1.0
    X = lambda dx: CX + s * dx
    guia = [ponta_na_mochila(X(X_TOPO), True)]
    for dx, z, dy in ((0.065, 1.11, +0.20), (0.075, 1.175, 0.0), (0.082, 1.11, -0.25), (0.09, 1.01, -0.25),
                      (0.115, 0.94, -0.22), (0.145, 0.905, 0.0), (0.125, 0.87, +0.22)):
        q = Vector((X(dx), yb + dy, z)) if dy else Vector((X(dx), yb, z + 0.3)) if z > 1.15 else Vector((X(dx + 0.15), yb, z))
        guia.append(na_pele(q)[0])
    guia.append(ponta_na_mochila(X(X_BAIXO), False))
    # Catmull-Rom denso pelos pontos guia
    def cr(p0, p1, p2, p3, u):
        return 0.5 * ((2 * p1) + (-p0 + p2) * u + (2 * p0 - 5 * p1 + 4 * p2 - p3) * u * u + (-p0 + 3 * p1 - 3 * p2 + p3) * u ** 3)
    pts = []
    for i in range(len(guia) - 1):
        p0 = guia[max(0, i - 1)]; p1 = guia[i]; p2 = guia[i + 1]; p3 = guia[min(len(guia) - 1, i + 2)]
        n = max(3, int((p2 - p1).length / 0.012))
        for k in range(n): pts.append(cr(p0, p1, p2, p3, k / n))
    pts.append(guia[-1])
    # relaxa e re-projeta (pontas presas na mochila); o trecho entre a mochila e as costas não é puxado para a pele
    for _ in range(25):
        novo = [pts[0]]
        for i in range(1, len(pts) - 1):
            m = (pts[i - 1] + pts[i + 1]) / 2
            q = pts[i].lerp(m, 0.5)
            pele, _ = na_pele(q)
            loc, nrm, _, d = tronco.find_nearest(q)
            # fica sempre por fora da pele (nunca entra); onde está longe (entre mochila e costas) fica solto
            if (q - loc).dot(nrm) < FOLGA + ESP / 2 or d < 0.03: q = pele
            # no alto do ombro a alça fica sobre o ombro, nunca escorrega para o pescoço
            if q.z > 1.08 and (q.x - CX) * s < OMBRO_MIN:
                q = Vector((CX + s * OMBRO_MIN, q.y, q.z)); q = na_pele(q)[0] if tronco.find_nearest(q)[3] < 0.03 else q
            novo.append(q)
        novo.append(pts[-1]); pts = novo
    ini = entrar_na_mochila(pts[0], pts[1]); fim = entrar_na_mochila(pts[-1], pts[-2])
    return ini[::-1] + pts + fim
def faixa(pts, nome, mat):
    """faixa lisa: referencial com normal da pele suavizada ao longo da alça; quando a borda encostaria na pele,
    o anel INTEIRO sai pela normal (a faixa não amassa), e esse afastamento é suavizado ao longo da alça"""
    n_pts = len(pts)
    nrm_pele = []
    for p in pts:
        loc, nrm, _, _ = tronco.find_nearest(p); nrm_pele.append(nrm)
    def suave_vec(vs, r):
        out = []
        for i in range(len(vs)):
            acc = Vector((0, 0, 0))
            for j in range(max(0, i - r), min(len(vs), i + r + 1)): acc += vs[j]
            out.append(acc.normalized() if acc.length > 1e-6 else vs[i])
        return out
    nrm_pele = suave_vec(nrm_pele, 4)
    quadro = []
    for i, p in enumerate(pts):
        t = (pts[min(n_pts - 1, i + 1)] - pts[max(0, i - 1)]).normalized()
        n = (nrm_pele[i] - t * nrm_pele[i].dot(t)).normalized(); b = t.cross(n).normalized()
        quadro.append((t, n, b))
    afasta = [0.0] * n_pts
    for _ in range(10):
        falta = []
        for i, p in enumerate(pts):
            t, n, b = quadro[i]; q = p + n * afasta[i]; pior = 0.0
            for sx in (-1, -0.5, 0, 0.5, 1):
                c = q + b * sx * LARG / 2 - n * ESP / 2
                loc, nrm, _, _ = solido.find_nearest(c)
                sd = (c - loc).dot(nrm)
                pior = max(pior, FOLGA - sd)
            falta.append(max(0.0, pior))
        dil = [max(falta[max(0, i - 3):i + 4]) for i in range(n_pts)]
        dil = [sum(dil[max(0, i - 3):i + 4]) / len(dil[max(0, i - 3):i + 4]) for i in range(n_pts)]
        afasta = [a + d for a, d in zip(afasta, dil)]
        for k in (0, 1, 2, n_pts - 3, n_pts - 2, n_pts - 1): afasta[k] = 0.0         # pontas presas na mochila
    bm = bmesh.new(); aneis = []
    for i, p in enumerate(pts):
        t, n, b = quadro[i]; q = p + n * afasta[i]
        aneis.append([bm.verts.new(q + b * sx * LARG / 2 + n * sy * ESP / 2) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))])
    for a, c in zip(aneis, aneis[1:]):
        for k in range(4): bm.faces.new((a[k], a[(k + 1) % 4], c[(k + 1) % 4], c[k]))
    bm.faces.new(aneis[0][::-1]); bm.faces.new(aneis[-1])
    mesh = bpy.data.meshes.new(nome); bm.normal_update(); bm.to_mesh(mesh); bm.free()
    for f in mesh.polygons: f.use_smooth = True
    ob = bpy.data.objects.new(nome, mesh); raiz.users_collection[0].objects.link(ob); ob.parent = raiz
    ob.matrix_parent_inverse = raiz.matrix_world.inverted()
    if mat: mesh.materials.append(mat)
    return ob
mat = originais[0].data.materials[0] if originais and originais[0].data.materials else None
# material com textura: a alça nova não tem o mapeamento da textura; usa a COR MÉDIA medida nas alças originais
def _img(m):
    return next((n.image for n in m.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image), None) if m and m.node_tree else None
if mat is not None and _img(mat) is not None:
    import numpy as np
    img = _img(mat); w, h = img.size; px = np.array(img.pixels[:]).reshape(h, w, 4); cores = []
    for oa in originais:
        uvl = oa.data.uv_layers.active
        if uvl is None: continue
        for f in oa.data.polygons:
            cores += [px[int(uvl.data[li].uv.y * h) % h, int(uvl.data[li].uv.x * w) % w, :3] for li in f.loop_indices]
    cor = np.median(np.array(cores), axis=0) if cores else np.array([0.05, 0.05, 0.05])
    nome_m = "ALCA_COR_" + MOCHILA
    m2 = bpy.data.materials.get(nome_m) or bpy.data.materials.new(nome_m); m2.use_nodes = True
    bsdf = m2.node_tree.nodes.get("Principled BSDF")
    lin = [c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in (float(x) for x in cor)]   # textura sRGB → cor linear
    bsdf.inputs["Base Color"].default_value = (lin[0], lin[1], lin[2], 1.0)
    bsdf.inputs["Roughness"].default_value = 0.8
    print("cor da alça (mediana das originais):", [round(float(x), 3) for x in cor])
    mat = m2
for l in ("Left", "Right"):
    velho = bpy.data.objects.get(f"ALCA_{MOCHILA}_{l}")
    if velho: bpy.data.objects.remove(velho, do_unlink=True)
    pts = caminho(l)
    ob = faixa(pts, f"ALCA_{MOCHILA}_{l}", mat)
    # conferências: nada da alça dentro do tronco; distância ao braço
    dentro = 0; minb = 9
    for v in ob.data.vertices:
        w = ob.matrix_world @ v.co; loc, nrm, _, d = tronco.find_nearest(w)
        if (w - loc).dot(nrm) < 0: dentro += 1
    for p in pts: minb = min(minb, min((p - q).length for q in braco_vs[::4]))
    comp = sum((b - a).length for a, b in zip(pts, pts[1:]))
    print(l, "pontos", len(pts), "comprimento", round(comp, 2), "m; vértices dentro do tronco", dentro, "; menor distância ao braço", round(minb * 100, 1), "cm")
