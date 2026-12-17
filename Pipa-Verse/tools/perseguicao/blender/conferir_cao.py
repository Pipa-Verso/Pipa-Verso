# Conferidor do galope dos cães (11/11/2026) — TODOS os quadros da ação, na MALHA:
#  1) pata apoiada x chão (z = 0): menor ponto da malha da pata em cada quadro de apoio (mm); patas no ar nunca abaixo do chão
#  2) deslize da pata apoiada (mm por quadro, no mundo: o clipe é no lugar e o corpo anda V/60 por quadro)
#  3) vão entre as malhas das patas (pares FE×FD, TE×TD, FE×TE, FD×TD, FE×TD, FD×TE) — LEI patas separadas
#  4) juntas: lado da dobra (cotovelo atrás, joelho à frente, jarrete atrás) e ângulos internos x goniometria canina
#     (Jaegger, Marcellin-Little & Levine 2002, Labradores: cotovelo 36–166°, carpo 32–196°, joelho 42–162°, tarso 39–164°)
#  5) distorção da malha: arestas esticadas (>1,5) / esmagadas (<0,6) e faces viradas, por região — comparado ao galope do kit
#  6) pata/perna x tronco: vértice da pata/canela dentro do tronco (BVH com normal)
#  7) tremor: aceleração angular de cada osso (graus/quadro²) — picos
import bpy, math
from mathutils import Vector
from mathutils.kdtree import KDTree
from mathutils.bvhtree import BVHTree
sc = bpy.context.scene
LIM = {"cotovelo": (36, 166), "carpo": (32, 200), "joelho": (42, 162), "tarso": (39, 164)}

def conferir(raca, acao, V=8.0, fps=60, so_distorcao=False):
    arm = bpy.data.objects[raca + "_gamerig"]; g = [c for c in arm.children if c.type == 'MESH'][0]
    ac = bpy.data.actions[acao]; arm.animation_data.action = ac
    f0, f1 = int(ac.frame_range[0]), int(ac.frame_range[1]); N = f1 - f0 + 1
    U = V / fps
    W = g.matrix_world; Winv_arm = arm.matrix_world.inverted()
    dom = [g.vertex_groups[max(v.groups, key=lambda e: e.weight).group].name if v.groups else "" for v in g.data.vertices]
    def reg(n):
        if n.startswith(("DEF-front_toe", "DEF-f_", "DEF-front_foot")): return "pata_F"
        if n.startswith(("DEF-toe", "DEF-r_", "DEF-foot")): return "pata_T"
        if n.startswith("DEF-front_shin"): return "antebraco"
        if n.startswith("DEF-front_thigh"): return "braco"
        if n.startswith("DEF-shoulder"): return "escapula"
        if n.startswith("DEF-shin"): return "perna_T"
        if n.startswith(("DEF-thigh", "DEF-pelvis")): return "coxa"
        if n in ("DEF-spine.003", "DEF-spine.002", "DEF-spine.001", "DEF-spine"): return "rabo"
        if n.startswith(("DEF-spine.00", "DEF-breast")): return "tronco"
        if n.startswith("DEF-ear"): return "orelha"
        return "cabeca"
    R = [reg(n) for n in dom]
    lado = lambda n: "E" if n.endswith(".L") or ".L." in n else ("D" if n.endswith(".R") or ".R." in n else "")
    PATA = {}
    for i, n in enumerate(dom):
        if R[i] in ("pata_F", "pata_T"):
            k = ("F" if R[i] == "pata_F" else "T") + lado(n)
            PATA.setdefault(k, []).append(i)
    PATA_BAIXA = {k: [i for i in ii if not dom[i].startswith(("DEF-front_foot.%s" % ("L" if k[1] == "E" else "R"),)) or dom[i].endswith(".001")] for k, ii in PATA.items()}
    V0 = [v.co.copy() for v in g.data.vertices]
    E0 = [(e.vertices[0], e.vertices[1], (V0[e.vertices[0]] - V0[e.vertices[1]]).length) for e in g.data.edges]
    tronco_faces = [p.index for p in g.data.polygons if all(R[i] == "tronco" for i in p.vertices)]
    membros_baixos = [i for i, r in enumerate(R) if r in ("pata_F", "pata_T")]
    PB = arm.pose.bones
    out = {"acao": acao, "quadros": N}
    contato = {k: [] for k in PATA}; no_ar_min = {k: (9.0, -1) for k in PATA}
    desl = {k: [] for k in PATA}; prev = {}
    vao = {}; pares = [("FE", "FD"), ("TE", "TD"), ("FE", "TE"), ("FD", "TD"), ("FE", "TD"), ("FD", "TE")]
    dobra_err = []; amp = {}; fora_lim = []
    dist = {}; rmax = {}; viradas_max = (0, -1); dentro = (0, -1, "")
    rots = {n: [] for n in [b.name for b in arm.data.bones if b.name.startswith(("DEF-front_", "DEF-thigh", "DEF-shin", "DEF-foot", "DEF-toe", "DEF-spine", "DEF-shoulder"))]}
    def ang_sag(u, v):
        u = Vector((0, u.y, u.z)).normalized(); v = Vector((0, v.y, v.z)).normalized()
        return math.degrees(math.atan2(u.cross(v).x, u.dot(v)))
    # sinal da flexão de cada junta pelo repouso (lado para onde a junta já é dobrada)
    arm.animation_data.action = None
    for pb in PB: pb.matrix_basis.identity()
    bpy.context.view_layer.update()
    def juntas():
        J = {}
        for l, s in (("E", "L"), ("D", "R")):
            om = PB["DEF-front_thigh.%s" % s].head; co = PB["DEF-front_shin.%s" % s].head; pu = PB["DEF-front_foot.%s" % s].head; bo = PB["DEF-front_toe.%s" % s].head
            qu = PB["DEF-thigh.%s" % s].head; jo = PB["DEF-shin.%s" % s].head; ja = PB["DEF-foot.%s" % s].head; bt = PB["DEF-toe.%s" % s].head
            J["cotovelo" + l] = ang_sag(co - om, pu - co); J["carpo" + l] = ang_sag(pu - co, bo - pu)
            J["joelho" + l] = ang_sag(jo - qu, ja - jo); J["tarso" + l] = ang_sag(ja - jo, bt - ja)
        return J
    J0 = juntas()
    SINAL = {}
    for k, v in J0.items():
        # no repouso cotovelo/joelho/jarrete já estão dobrados para o lado da flexão; o carpo está em extensão (pata em pé)
        # flexão (pelo sentido anatômico): cotovelo = antebraço gira para a frente; carpo = pata dobra para trás (palmar);
        # joelho = canela gira para trás; jarrete = metatarso gira para a frente. ang_sag mede o giro em +X (= para trás).
        SINAL[k] = {"cotovelo": -1.0, "carpo": 1.0, "joelho": 1.0, "tarso": -1.0}[k[:-1]]
    arm.animation_data.action = ac
    for f in range(f0, f1 + 1):
        sc.frame_set(f); bpy.context.view_layer.update()
        dg = bpy.context.evaluated_depsgraph_get(); ev = g.evaluated_get(dg); me = ev.to_mesh()
        co = [W @ v.co for v in me.vertices]
        # 5) distorção por região + faces viradas
        c = {}
        for a, b, l0 in E0:
            if l0 < 1e-6: continue
            r = (co[a] - co[b]).length / l0
            if r > 1.5 or r < 0.6: k = R[a]; c[k] = c.get(k, 0) + 1
            rr = max(r, 1 / max(r, 1e-6))
            if rr > rmax.get(R[a], (0, 0))[0]: rmax[R[a]] = (round(rr, 2), f)
        for k, v in c.items():
            if v > dist.get(k, (0, 0))[0]: dist[k] = (v, f)
        vir = 0
        for p in g.data.polygons:
            b = dom[p.vertices[0]]
            if not b: continue
            M = (PB[b].matrix @ arm.data.bones[b].matrix_local.inverted()).to_3x3()
            if (M @ p.normal).normalized().dot(me.polygons[p.index].normal) < math.cos(math.radians(100)): vir += 1
        if vir > viradas_max[0]: viradas_max = (vir, f)
        if not so_distorcao:
            # 1) e 2) chão e deslize
            for k, ii in PATA.items():
                mz = min(co[i].z for i in ii)
                baixos = [i for i in ii if co[i].z < mz + 0.003]
                if mz < 0.0025:
                    contato[k].append((f, round(mz * 1000, 2)))
                    cen = sum((co[i] for i in baixos), Vector()) / len(baixos); cen.y -= U * (f - f0)
                    if k in prev and prev[k][0] == f - 1:      # os MESMOS vértices que tocavam no quadro anterior
                        p0 = prev[k][1]; ids = prev[k][2]
                        c1 = sum((co[i] for i in ids), Vector()) / len(ids); c1.y -= U * (f - f0)
                        desl[k].append((f, round(Vector((c1.x - p0.x, c1.y - p0.y)).length * 1000, 1)))
                    # mesmo grupo de vértices nos dois quadros (os que estavam embaixo antes)
                    prev[k] = (f, cen, baixos)
                else:
                    if mz < no_ar_min[k][0]: no_ar_min[k] = (mz, f)
            # deslize medido pelos MESMOS vértices (os que tocavam no quadro anterior)
            # 3) vão entre patas
            P = {k: [co[i] for i in ii] for k, ii in PATA.items()}
            for a, b in pares:
                kd = KDTree(len(P[b])); [kd.insert(x, i) for i, x in enumerate(P[b])]; kd.balance()
                d = min(kd.find(x)[2] for x in P[a])
                if d < vao.get((a, b), (9, 0))[0]: vao[(a, b)] = (d, f)
            # 4) juntas
            J = juntas()
            for k, v in J.items():
                flex = (v * SINAL[k]); interno = 180 - flex
                if interno < -90: interno += 360
                lo, hi = amp.get(k[:-1], (999, -999)); amp[k[:-1]] = (min(lo, interno), max(hi, interno))
                lim = LIM[k[:-1]]
                if not (lim[0] <= interno <= lim[1]): fora_lim.append((f, k, round(interno)))
            # 6) pata dentro do tronco
            if tronco_faces:
                bvh = BVHTree.FromPolygons([co[i] for i in range(len(co))], [list(g.data.polygons[i].vertices) for i in tronco_faces])
                def _cz(p, dd):
                    n = 0; o = p.copy()
                    for _ in range(40):
                        h = bvh.ray_cast(o, dd, 3.0)
                        if h[0] is None: break
                        n += 1; o = h[0] + dd * 1e-5
                    return n
                for i in membros_baixos:
                    loc, nrm, idx, d = bvh.find_nearest(co[i], 0.03)
                    if loc is not None and (co[i] - loc).dot(nrm) < -0.002 and sum(_cz(co[i], dd) % 2 for dd in (Vector((1, 0, 0)), Vector((-1, 0, 0)), Vector((0, 0, 1)), Vector((0, 1, 0.3)).normalized(), Vector((0, -1, 0.3)).normalized())) >= 3:
                        pen = -(co[i] - loc).dot(nrm)
                        if pen > dentro[0]: dentro = (pen, f, dom[i])
            for n in rots:
                rots[n].append((arm.matrix_world @ PB[n].matrix).to_quaternion())
        ev.to_mesh_clear()
    out["distorcao_por_regiao(max arestas >1,5 ou <0,6; quadro)"] = dict(sorted(dist.items(), key=lambda x: -x[1][0]))
    out["faces_viradas_max(quadro)"] = viradas_max
    out["razao_aresta_max_por_regiao(quadro)"] = dict(sorted(rmax.items(), key=lambda x: -x[1][0]))
    if so_distorcao: return out
    out["contato_mm (quadro, menor z da malha) por pata"] = contato
    out["no_ar_menor_z_mm"] = {k: (round(v[0] * 1000, 1), v[1]) for k, v in no_ar_min.items()}
    out["deslize_mm_por_quadro"] = desl
    out["vao_cm"] = {f"{a}x{b}": (round(d * 100, 1), f) for (a, b), (d, f) in vao.items()}
    out["juntas_interno_graus(min,max)"] = {k: (round(a), round(b)) for k, (a, b) in amp.items()}
    out["juntas_fora_do_limite"] = fora_lim[:20]
    out["pata_dentro_do_tronco_mm"] = (round(dentro[0] * 1000, 1), dentro[1], dentro[2])
    # 7) tremor
    pico = (0, "", -1)
    for n, qs in rots.items():
        a = [q for q in qs]
        for i in range(1, len(a) - 1):
            q0, q1, q2 = a[i - 1], a[i], a[i + 1]
            w1 = q0.rotation_difference(q1).angle; w2 = q1.rotation_difference(q2).angle
            w1 = min(w1, 2 * math.pi - w1); w2 = min(w2, 2 * math.pi - w2)
            acc = abs(math.degrees(w2 - w1))
            if acc > pico[0]: pico = (round(acc, 1), n, f0 + i)
    out["tremor_pico_graus_q2"] = pico
    return out
