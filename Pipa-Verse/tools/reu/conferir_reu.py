# 2B-reu: CONFERÊNCIA de todas as leis em TODOS os quadros da ação do réu (relatório em tools/reu/conferencia_reu.json)
#  - Biomecanica (tools/animacao/biomecanica.py) — todas as juntas
#  - torção do antebraço por junta (Twist ¼ ½ ¾: cada junta ≤ 36°)
#  - colisao.py (membro × corpo, membro × outro membro) na MALHA do jogo (pele + roupas, só Armature)
#  - pé × chão na malha (z=0 real): sola sem entrar e contato ≤ 8 mm nos pés plantados
#  - pedra / meada / linha × corpo e × mãos (nada entra em nada)
#  - distorção da malha (razão das arestas pose/repouso) por junta
#  - tremor (aceleração angular quadro a quadro dos ossos do corpo)
import bpy, json, math, time, os, sys, importlib
from mathutils import Vector, Matrix, Quaternion
from mathutils.bvhtree import BVHTree
B_ = "D:/Pipa Verse/Pipa-Verse/tools/reu/"
exec(open(B_ + "lib_reu.py", encoding="utf-8").read())
ACAO = globals().get("ACAO", "reu_completo")
SAIDA = globals().get("SAIDA", B_ + "conferencia_reu.json")
sys.path.insert(0, "D:/Pipa Verse/Pipa-Verse/tools/animacao")
import biomecanica; importlib.reload(biomecanica)

def malha_corpo_unica():
    """CORPO para o colisao.py: cópia unida da pele + roupas do jogo, com os mesmos grupos e só o Armature"""
    velho = bpy.data.objects.get("reu_medida_corpo")
    if velho: bpy.data.objects.remove(velho, do_unlink=True)
    import bmesh
    partes = [o for o in AV if any(k in o.data.materials[0].name for k in ("pele", "roupa"))]
    me = bpy.data.meshes.new("reu_medida_corpo"); bm = bmesh.new(); grupos = []
    nomes = []
    for o in partes:
        for vg in o.vertex_groups:
            if vg.name not in nomes: nomes.append(vg.name)
    ob = bpy.data.objects.new("reu_medida_corpo", me); bpy.context.scene.collection.objects.link(ob)
    vgs = {n: ob.vertex_groups.new(name=n) for n in nomes}
    verts = []; polys = []; pesos = []
    for o in partes:
        base = len(verts); g = {vg.index: vg.name for vg in o.vertex_groups}
        for v in o.data.vertices:
            verts.append(o.matrix_world @ v.co); pesos.append([(g[x.group], x.weight) for x in v.groups])
        polys += [tuple(base + i for i in p.vertices) for p in o.data.polygons]
    me.from_pydata([G.matrix_world.inverted() @ v for v in verts], [], polys); me.update()
    ob.parent = G; ob.matrix_parent_inverse.identity()
    for i, pw in enumerate(pesos):
        for n, w in pw: vgs[n].add([i], w, 'REPLACE')
    md = ob.modifiers.new("Armature", 'ARMATURE'); md.object = G
    ob.hide_render = True; ob.display_type = 'WIRE'; ob.hide_set(True)
    return ob

def _conferir_iter(passo_col=1, passo_dist=2, saida=None):
    rel = {"acao": ACAO}
    modo("rapido")
    G.animation_data.action = None; zerar()
    bio = biomecanica.Biomecanica(G)
    act = bpy.data.actions[ACAO]; G.animation_data.action = act
    if len(act.slots): G.animation_data.action_slot = act.slots[0]
    q0, q1 = map(int, act.frame_range)
    pior, fora = bio.conferir_acao(ACAO, passo=1)
    G.animation_data.action = act
    if len(act.slots): G.animation_data.action_slot = act.slots[0]
    rel["biomecanica"] = dict(resumo=biomecanica.Biomecanica.resumo(pior, fora), fora=fora[:40], n_fora=len(fora),
                              pior={k: v for k, v in pior.items()})
    # ---- torção por junta e tremor (só esqueleto)
    corpo_ossos = ["Hips", "Spine", "Spine1", "Spine2", "Neck", "Head", "LeftArm", "LeftForeArm", "LeftHand", "RightArm", "RightForeArm",
                   "RightHand", "LeftUpLeg", "LeftLeg", "LeftFoot", "RightUpLeg", "RightLeg", "RightFoot", "LeftShoulder", "RightShoulder"]
    tor = {"Left": 0.0, "Right": 0.0}; tor_q = {}; hist = {n: [] for n in corpo_ossos}; posh = []
    for f in range(q0, q1 + 1):
        sc.frame_set(f)
        for l in ("Left", "Right"):
            cad = [l + "ForeArm", l + "ForeArmTwist1Bind", l + "ForeArmTwist2Bind", l + "ForeArmTwist3Bind"]
            ax = (P(l + "Hand") - P(l + "ForeArm")).normalized()
            for a, b in zip(cad[:-1], cad[1:]):
                q = (Wm(a).to_3x3().normalized().inverted() @ Wm(b).to_3x3().normalized()).to_quaternion()
                r0 = (G.data.bones[a].matrix_local.to_3x3().normalized().inverted() @ G.data.bones[b].matrix_local.to_3x3().normalized()).to_quaternion()
                d = r0.inverted() @ q; ang = abs(math.degrees(2 * math.atan2(math.sqrt(d.x ** 2 + d.y ** 2 + d.z ** 2), abs(d.w))))
                if ang > tor[l]: tor[l] = ang; tor_q[l] = f
            # mão em relação ao último Twist (o resto do giro)
            a, b = l + "ForeArmTwist3Bind", l + "Hand"
            q = (Wm(a).to_3x3().normalized().inverted() @ Wm(b).to_3x3().normalized()).to_quaternion()
            r0 = (G.data.bones[a].matrix_local.to_3x3().normalized().inverted() @ G.data.bones[b].matrix_local.to_3x3().normalized()).to_quaternion()
            d = r0.inverted() @ q
            tw = abs(math.degrees(2 * math.atan2(d.y, d.w)))
            tw = min(tw, 360 - tw)
            if tw > tor.get(l + "_mao", 0): tor[l + "_mao"] = tw; tor_q[l + "_mao"] = f
        for n in corpo_ossos: hist[n].append(Wm(n).to_quaternion())
        posh.append({n: P(n) for n in ("Hips", "Head", "LeftHand", "RightHand", "LeftFoot", "RightFoot")})
        yield f
    rel["torcao_por_junta_graus"] = {k: round(v, 1) for k, v in tor.items()}; rel["torcao_quadro"] = tor_q
    trem = {}
    for n, qs in hist.items():
        mx = (0, 0)
        for i in range(1, len(qs) - 1):
            a, b, c = qs[i - 1], qs[i], qs[i + 1]
            v1 = (a.rotation_difference(b)).angle; v2 = (b.rotation_difference(c)).angle
            v1 = min(v1, 2 * math.pi - v1); v2 = min(v2, 2 * math.pi - v2)
            acc = abs(math.degrees(v2 - v1))
            if acc > mx[0]: mx = (acc, q0 + i)
        trem[n] = (round(mx[0], 2), mx[1])
    rel["tremor_aceleracao_graus_q2"] = trem
    # ---- malha: colisão, pé×chão, objetos, distorção
    CORPO_ = malha_corpo_unica()
    g = dict(globals()); g.update(CORPO=CORPO_, P=G.pose.bones, W=G.matrix_world, PH=lambda b: G.matrix_world @ G.pose.bones[b].head)
    exec(open("D:/Pipa Verse/Pipa-Verse/tools/animacao/colisao.py", encoding="utf-8").read(), g)
    pedra = bpy.data.objects.get("reu_pedra"); meada = bpy.data.objects.get("reu_meada"); linha = bpy.data.objects.get("reu_linha")
    colq = {}; col = {}; pe_chao = {"Left": [9, -9], "Right": [9, -9]}; objs = {"pedra_corpo_min_mm": 9e9, "pedra_dentro": 0, "meada_corpo_min_mm": 9e9,
          "meada_dentro_vertices": 0, "linha_corpo_dentro_pontos": 0, "linha_corpo_min_mm": 9e9, "linha_maos_dentro_pontos": 0}
    q_obj = {}
    # repouso para distorção
    G.animation_data.action = None; zerar(); vs0 = g["_malha"](); G.animation_data.action = act
    if len(act.slots): G.animation_data.action_slot = act.slots[0]
    arestas = [e.vertices[:] for e in CORPO_.data.edges]
    dono = g["_DONO"]
    def junta_de(i):
        n = dono[i].replace("Bind", "")
        for k, pre in (("punho", "Hand"), ("cotovelo", "ForeArm"), ("ombro", "Arm"), ("joelho", "Leg"), ("tornozelo", "Foot"), ("dedos_pe", "ToeBase"),
                       ("coxa", "UpLeg"), ("pescoco", "Neck"), ("cabeca", "Head")):
            for l in ("Left", "Right", ""):
                if n == l + pre or (pre == "Hand" and n.startswith(l + "Hand") and l): return k
        if n.startswith("Spine") or n == "Hips": return "tronco"
        return "outros"
    reg = [junta_de(a) for a, b in arestas]
    L0 = [(vs0[a] - vs0[b]).length for a, b in arestas]
    dist = {}
    idx_pe = {l: [i for i, dn in enumerate(dono) if dn.replace("Bind", "") in (l + "Foot", l + "ToeBase")] for l in ("Left", "Right")}
    idx_tronco = [i for i, pt in enumerate(g["_PARTE"]) if pt == "tronco"]
    for f in range(q0, q1 + 1, passo_col):
        sc.frame_set(f)
        vs = g["_malha"]()
        m = g["medir_todos"]()
        for mb, r in m.items():
            for alvo, (pen, nrm, n, fundo) in r.items():
                k = f"{mb}x{alvo}"
                if pen > 0.0005: colq.setdefault(k, []).append((f, round(pen * 1000, 1)))
                if pen * 1000 > col.get(k, (0, 0))[0] or (k not in col): col[k] = (round(pen * 1000, 2), f) if pen * 1000 >= col.get(k, (-1, 0))[0] else col[k]
        for l in ("Left", "Right"):
            z = min(vs[i].z for i in idx_pe[l]); pe_chao[l][0] = min(pe_chao[l][0], z); pe_chao[l][1] = max(pe_chao[l][1], z)
        # objetos × corpo inteiro (malha)
        arv = BVHTree.FromPolygons(vs, g["_POLYS"])
        def dentro(p):
            loc, nrm, idx, d = arv.find_nearest(p, 0.3)
            if loc is None: return False, 9.0
            s = (p - loc).dot(nrm)
            if s >= 0: return False, d
            n_ = sum(1 for dd in g["_DIRS"] if (h := arv.ray_cast(p + dd * 0.0005, dd, 0.6))[0] is not None and h[1].dot(dd) > 0)
            return n_ >= 5, -d
        dg = bpy.context.evaluated_depsgraph_get()
        if pedra and not pedra.hide_viewport and not pedra.evaluated_get(dg).hide_viewport:
            ev = pedra.evaluated_get(dg); pm = ev.to_mesh(); M = pedra.matrix_world
            dmin = 9.0; n_in = 0
            for v in list(pm.vertices)[::6]:
                d_in, d = dentro(M @ v.co); dmin = min(dmin, d); n_in += d_in
            ev.to_mesh_clear()
            if dmin * 1000 < objs["pedra_corpo_min_mm"]: objs["pedra_corpo_min_mm"] = round(dmin * 1000, 2); q_obj["pedra"] = f
            objs["pedra_dentro"] += n_in
        if meada and not meada.evaluated_get(dg).hide_viewport:
            ev = meada.evaluated_get(dg); mm = ev.to_mesh(); M = meada.matrix_world
            n_in = 0; dmin = 9.0
            n_mao = 0
            for v in list(mm.vertices)[::8]:
                p = M @ v.co; d_in, d = dentro(p)
                loc, nrm, idx, dd = arv.find_nearest(p, 0.3)
                parte = g["_PARTE"][g["_POLYS"][idx][0]] if idx is not None else ""
                if parte == "braco_Left" and (p - (G.matrix_world @ G.pose.bones["LeftHand"].head)).length < 0.13:
                    n_mao += d_in; continue                       # maço dentro do canal da mão (é a pega)
                n_in += d_in; dmin = min(dmin, d)
            objs["meada_no_canal_da_mao"] = objs.get("meada_no_canal_da_mao", 0) + n_mao
            ev.to_mesh_clear()
            objs["meada_dentro_vertices"] += n_in
            if dmin * 1000 < objs["meada_corpo_min_mm"]: objs["meada_corpo_min_mm"] = round(dmin * 1000, 2); q_obj["meada"] = f
        if linha and not linha.evaluated_get(dg).hide_viewport:
            sp = linha.data.splines[0]; Ml = linha.matrix_world
            for k, pt in enumerate(sp.points):
                p = Ml @ Vector(pt.co[:3])
                d_in, d = dentro(p)
                if d_in:
                    # dentro da mão fechada que segura a linha é o canal: conta à parte (mão)
                    loc, nrm, idx, dd = arv.find_nearest(p, 0.3)
                    parte = g["_PARTE"][g["_POLYS"][idx][0]] if idx is not None else ""
                    if parte.startswith("braco"): objs["linha_maos_dentro_pontos"] += 1; q_obj.setdefault("linha_mao", []).append(f)
                    else: objs["linha_corpo_dentro_pontos"] += 1; q_obj.setdefault("linha_corpo", []).append(f)
        # distorção (a cada passo_dist quadros)
        if (f - q0) % passo_dist == 0:
            for (a, b), r, l0 in zip(arestas, reg, L0):
                if l0 < 1e-5: continue
                k = (vs[a] - vs[b]).length / l0
                mx, mn, qa, qb = dist.get(r, (0, 9, 0, 0))
                if k > mx: mx, qa = k, f
                if k < mn: mn, qb = k, f
                dist[r] = (mx, mn, qa, qb)
        yield f
    modo("ver")
    rel["colisao_mm"] = col; rel["colisao_quadros"] = colq
    rel["pe_chao_mm"] = {l: dict(min=round(v[0] * 1000, 2), max=round(v[1] * 1000, 2)) for l, v in pe_chao.items()}
    rel["objetos"] = objs; rel["objetos_quadro"] = {k: (v if not isinstance(v, list) else sorted(set(v))[:30]) for k, v in q_obj.items()}
    rel["distorcao"] = {r: dict(estica=round(v[0], 3), encolhe=round(v[1], 3), q_estica=v[2], q_encolhe=v[3]) for r, v in dist.items()}
    json.dump(rel, open(SAIDA, "w", encoding="utf-8"), indent=1, ensure_ascii=False, default=str)
    o = bpy.data.objects.get("reu_medida_corpo")
    if o: bpy.data.objects.remove(o, do_unlink=True)
    if saida is not None: saida["rel"] = rel
    yield "fim"
STATUS_C = B_ + "status_conferencia.json"
def conferir_timer(**kw):
    s = {}; it = _conferir_iter(saida=s, **kw); t0 = time.time()
    def passo():
        try:
            t = time.time()
            while time.time() - t < 0.4:
                r = next(it)
                if r == "fim":
                    json.dump(dict(estado="fim", seg=time.time() - t0), open(STATUS_C, "w")); return None
                json.dump(dict(estado="rodando", quadro=r, seg=time.time() - t0), open(STATUS_C, "w"))
        except Exception:
            import traceback; json.dump(dict(estado="erro", erro=traceback.format_exc()), open(STATUS_C, "w")); modo("ver"); return None
        return 0.01
    json.dump(dict(estado="começou"), open(STATUS_C, "w"))
    bpy.app.timers.register(passo, first_interval=0.05)
