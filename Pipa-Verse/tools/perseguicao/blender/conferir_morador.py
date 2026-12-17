# Conferidor do morador correndo com a pipa (11/11/2026) — TODOS os quadros:
#  1) biomecânica (tools/animacao/biomecanica.py, Biomecanica) — todas as juntas  2) torção do antebraço (Twist) por junta
#  3) colisão braço/perna x corpo e x outro membro (tools/animacao/colisao.py)  4) pipa x corpo/rosto (paridade de raios)
#  5) mão x vareta (pele dos dedos/palma x vareta de 6 mm)  6) pés x chão (malha, z=0) e deslize do pé apoiado (mm/quadro)
#  7) distorção da malha do braço/mão (razão das arestas) comparada à corrida-base cmu_correr
import bpy, math
from mathutils import Vector
from mathutils.bvhtree import BVHTree
sc = bpy.context.scene
G = bpy.data.objects["Genies"]; CORPO = bpy.data.objects["Default"]; ROSTO = bpy.data.objects.get("unified-face")
PB = G.pose.bones; W = G.matrix_world
def PH(b): return W @ PB[b].head
P = PB
exec(compile(open("D:/Pipa Verse/Pipa-Verse/tools/animacao/colisao.py", encoding="utf-8").read(), "colisao.py", "exec"), globals())
_nsb = {"__name__": "bio", "bpy": bpy}; exec(compile(open("D:/Pipa Verse/Pipa-Verse/tools/animacao/biomecanica.py", encoding="utf-8").read(), "biomecanica.py", "exec"), _nsb)
def _malha_obj(o):
    dg = bpy.context.evaluated_depsgraph_get(); ev = o.evaluated_get(dg); me = ev.to_mesh(); M = o.matrix_world
    vs = [M @ v.co for v in me.vertices]; ps = [list(p.vertices) for p in me.polygons]; ev.to_mesh_clear(); return vs, ps
def _cruz(bvh, p, d):
    n = 0; o = p.copy()
    for _ in range(60):
        h = bvh.ray_cast(o, d, 5.0)
        if h[0] is None: break
        n += 1; o = h[0] + d * 1e-5
    return n
DIRS5 = (Vector((1, 0, 0)), Vector((-1, 0, 0)), Vector((0, 0, 1)), Vector((0.3, -1, 0.2)).normalized(), Vector((-0.2, 0.5, -1)).normalized())
def dentro(bvh, p): return sum(_cruz(bvh, p, d) % 2 for d in DIRS5) >= 3

def conferir(acao="morador_correr_pipa", base="cmu_correr", pipa="Pipa_mao_morador", raio=0.003, passo=1, APOIO=None):
    out = {}
    ad = G.animation_data
    # repouso para a Biomecanica
    ad.action = None
    for pb in PB: pb.matrix_basis.identity()
    bpy.context.view_layer.update()
    bio = _nsb["Biomecanica"](G)
    V0 = [v.co.copy() for v in CORPO.data.vertices]
    braco = [i for i, dn in enumerate(_DONO) if dn.startswith(("RightArm", "RightForeArm", "RightHand", "RightShoulder"))]
    sb = set(braco)
    E = [(e.vertices[0], e.vertices[1], (V0[e.vertices[0]] - V0[e.vertices[1]]).length) for e in CORPO.data.edges if e.vertices[0] in sb or e.vertices[1] in sb]
    def razao(vs):
        m = 1.0
        for a, b, l0 in E:
            if l0 < 1e-6: continue
            r = (vs[a] - vs[b]).length / l0; m = max(m, r, 1 / max(r, 1e-6))
        return m
    # 1) biomecânica
    pior, fora = bio.conferir_acao(acao, passo=passo)
    out["biomecanica"] = _nsb["Biomecanica"].resumo(pior, fora)
    out["biomecanica_piores"] = {k: v for k, v in sorted(pior.items(), key=lambda x: -abs(x[1][0]))[:10]}
    # base para comparação da malha do braço
    ad.action = bpy.data.actions[base]; rb = 1.0
    for f in range(0, 23):
        sc.frame_set(f); bpy.context.view_layer.update(); rb = max(rb, razao(_malha()))
    out["malha_braco_razao_max_base"] = round(rb, 2)
    ad.action = bpy.data.actions[acao]; ob = bpy.data.objects[pipa]
    f0, f1 = map(int, ad.action.frame_range)
    me_p = bpy.data.objects["Pipa_modelo"].data; PV = [v.co.copy() for v in me_p.vertices][::5]
    col = {}; pip = (0.0, -1, ""); folga_cab = (9.0, -1); pe_z = {"Left": [], "Right": []}; desl = {"Left": [], "Right": []}
    rm = (1.0, -1); prev = {}; apoio_z = {}; abaixo = {}; mao_v = (0.0, -1); cont_p = []; cont_i = []
    idx_mao = [i for i, dn in enumerate(_DONO) if dn.startswith("RightHand")]
    for f in range(f0, f1 + 1, passo):
        sc.frame_set(f); bpy.context.view_layer.update()
        vs = _malha()
        # 3) colisões
        for mb, res in medir_todos().items():
            for alvo, (pen, _, n, _) in res.items():
                k = mb + "x" + alvo
                if pen > col.get(k, (0, 0))[0]: col[k] = (pen, f)
        # 4) pipa x corpo e rosto
        vsr, psr = _malha_obj(ROSTO) if ROSTO else ([], [])
        polys = [list(p.vertices) for p in CORPO.data.polygons]
        bvhc = BVHTree.FromPolygons(vs, polys); bvhr = BVHTree.FromPolygons(vsr, psr) if ROSTO else None
        Mp = ob.matrix_world
        cab = PH("Head")
        for v in PV:
            p = Mp @ v
            for nome, bv in (("corpo", bvhc), ("rosto", bvhr)):
                if bv is None: continue
                loc, nrm, idx, d = bv.find_nearest(p, 0.03)
                if loc is None: continue
                if nome == "corpo" and idx is not None and all(_DONO[i].startswith("RightHand") for i in CORPO.data.polygons[idx].vertices): continue
                if (p - loc).dot(nrm) < 0 and dentro(bv, p) and d > pip[0]: pip = (d, f, nome)
            loc, nrm, idx, d = bvhc.find_nearest(p, 0.5)
            if loc is not None and (p - cab).length < 0.35 and d < folga_cab[0]: folga_cab = (d, f)
        if bvhr:
            for v in PV:
                loc, nrm, idx, d = bvhr.find_nearest(Mp @ v, 0.5)
                if loc is not None and d < folga_cab[0]: folga_cab = (d, f)
        # 5) mão x pipa (pinça na ponta de baixo): pele da mão dentro do contorno/espessura da pipa = entrou;
        #    folga do polegar (lado +y) e do indicador (lado -y) até a pipa
        Mi = Mp.inverted(); pen_m = 0.0; fr_ = 9.0; tr_ = 9.0
        for i in idx_mao:
            q = Mi @ vs[i]
            mw = (0.26 * q.z / 0.40) if q.z < 0.40 else 0.26 * (0.62 - q.z) / 0.22
            if not (0.0 <= q.z <= 0.12 and abs(q.x) <= mw + 0.001): continue
            if -0.0015 <= q.y <= 0.0035: pen_m = max(pen_m, min(q.y + 0.0015, 0.0035 - q.y))
            elif q.y > 0.0035: tr_ = min(tr_, q.y - 0.0035)
            else: fr_ = min(fr_, -0.0015 - q.y)
        if pen_m > mao_v[0]: mao_v = (pen_m, f)
        cont_p.append(round(tr_ * 1000, 1)); cont_i.append(round(fr_ * 1000, 1))
        # 6) pés
        for l, ii in _PE.items():
            z = min(vs[i].z for i in ii); pe_z[l].append(round(z * 1000, 1))
            if APOIO and APOIO(l, f):
                apoio_z.setdefault(l, []).append(round(z * 1000, 1))
                b = PH(l + "ToeBase")
                if l in prev and prev[l][0] == f - passo:
                    d_ = Vector((b.x - prev[l][1].x, b.y - prev[l][1].y)).length; desl[l].append((f, round(d_ * 1000, 1)))
                prev[l] = (f, b)
            elif z < -0.0005: abaixo[l] = min(abaixo.get(l, 0), round(z * 1000, 1))
        # 7) malha do braço
        r_ = razao(vs)
        if r_ > rm[0]: rm = (r_, f)
    out["colisao_mm"] = {k: (round(v[0] * 1000, 1), v[1]) for k, v in col.items()}
    out["pipa_dentro_do_corpo_mm"] = (round(pip[0] * 1000, 1), pip[1], pip[2])
    out["pipa_folga_min_cabeca_rosto_mm"] = (round(folga_cab[0] * 1000, 1), folga_cab[1])
    out["mao_dentro_da_pipa_mm"] = (round(mao_v[0] * 1000, 2), mao_v[1])
    out["polegar_pipa_mm(min,max)"] = (min(cont_p), max(cont_p)); out["indicador_pipa_mm(min,max)"] = (min(cont_i), max(cont_i))
    out["pes_menor_z_mm"] = {l: (min(v), max(v)) for l, v in pe_z.items()}
    out["pe_apoio_malha_z_mm(min,max)"] = {l: (min(v), max(v)) for l, v in apoio_z.items()}
    out["pe_no_ar_abaixo_do_chao_mm"] = abaixo
    out["pes_apoio_deslize_mm_por_quadro"] = {l: max([x[1] for x in v] or [0]) for l, v in desl.items()}
    out["malha_braco_razao_max"] = (round(rm[0], 2), rm[1])
    return out
