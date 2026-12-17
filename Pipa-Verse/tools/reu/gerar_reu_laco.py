# 2B-reu: segunda parte do gerador (meada, laço de geração, gravação das chaves). Executado no fim de gerar_reu.py.

# ------------------------------------------------------------------ meada (matriz por quadro)
Q_LARGA = 153
def meada_mat_mao(f):
    c, a = canal_m("Left", "c62")
    pb, nb = bolso_mundo()
    w = ss((f - 17) / 9.0)
    baixo = (nb * (1 - w) - U * w); baixo = (baixo - a * baixo.dot(a)).normalized()   # as voltas saem do bolso e caem
    z = -baixo; y = z.cross(a).normalized()
    M = Matrix((a, y, z)).transposed().to_4x4(); M.translation = c
    return M
def _zmin_anel(t, R3):
    a_ = Vector(R3.col[0]); z_ = Vector(R3.col[2])
    return min((t + (a_ * math.sin(th) + z_ * (math.cos(th) - 1)) * R_LOOP).z for th in [i * math.pi / 18 for i in range(36)])
class Queda:
    def __init__(s, M):
        s.M = M.copy(); s.v = Vector(); s.chao = False
    def passo(s, f):
        if s.chao: return s.M.copy()
        s.v = s.v + GQ; t = s.M.translation + s.v
        q0 = s.M.to_quaternion(); R = q0.to_matrix()
        y = Vector(R.col[1]); qa = y.rotation_difference(U if y.dot(U) >= 0 else -U)
        qn = Quaternion().slerp(qa, 0.2) @ q0
        if _zmin_anel(t, qn.to_matrix()) - 2 * R_LINHA <= 0.0:
            qf = qa @ q0; t.z = t.z - (_zmin_anel(t, qf.to_matrix()) - 2 * R_LINHA - 0.0004); qn = qf; s.chao = True
        Mn = qn.to_matrix().to_4x4(); Mn.translation = t; s.M = Mn
        return Mn.copy()

def criar_meada_voltas():
    """voltas de linha (12) que passam juntas pelo canal da mão; origem no maço, X = eixo do canal, voltas para −Z"""
    for n in ("reu_meada", "reu_meada_miolo"):
        o = bpy.data.objects.get(n)
        if o: bpy.data.objects.remove(o, do_unlink=True)
    cu = bpy.data.curves.new("reu_meada", "CURVE"); cu.dimensions = '3D'
    cu.bevel_depth = R_LINHA; cu.bevel_resolution = 3; cu.resolution_u = 6; cu.use_fill_caps = True
    import random; random.seed(5)
    for k in range(12):
        r = R_LOOP * (0.93 + 0.12 * random.random()); giro = math.radians(random.uniform(-14, 14))
        dy = (k % 4 - 1.5) * 0.0009; dz = ((k // 4) - 1) * 0.0009
        sp = cu.splines.new('NURBS'); n = 40; sp.points.add(n - 1)
        for i in range(n):
            th = 2 * math.pi * i / n
            p = Vector((r * math.sin(th), dy, r * (math.cos(th) - 1) + dz))
            w = min(1.0, abs(p.z) / 0.012)                   # o maço fica junto dentro da mão; as voltas abrem embaixo
            p = Matrix.Rotation(giro * w, 3, 'Z') @ p
            sp.points[i].co = (*p, 1)
        sp.use_cyclic_u = True; sp.order_u = 4
    ob = bpy.data.objects.new("reu_meada", cu); _col().objects.link(ob); cu.materials.append(mat_linha())
    return ob

# ------------------------------------------------------------------ pedra sólida: nunca dentro do corpo (malha)
def bvh_corpo():
    mods_medida(False); mav = malha_av(); mods_medida(True)
    vs_all = []; ps_all = []
    for o in AV:
        if not any(k in o.data.materials[0].name for k in ("pele", "roupa")): continue
        vs, ps = mav[o.name]; b = len(vs_all); vs_all += vs; ps_all += [tuple(b + i for i in p) for p in ps]
    return BVHTree.FromPolygons(vs_all, ps_all)
def pedra_fora(p, bv, folga=0.003):
    loc, nrm, idx, d = bv.find_nearest(p, 0.2)
    if loc is None: return p, 0.0
    s = (p - loc).dot(nrm)
    if s < R_PEDRA * 1.2 + folga: return loc + nrm * (R_PEDRA * 1.2 + folga), (R_PEDRA * 1.2 + folga - s)
    return p, 0.0

# ------------------------------------------------------------------ braços sólidos: resolve no quadro (colisao.py na malha)
_COL = {}
def _preparar_colisao():
    if _COL: return _COL
    nc = {}
    exec(open(B_ + "conferir_reu.py", encoding="utf-8").read(), nc)
    C = nc["malha_corpo_unica"]()
    g = dict(nc); g.update(CORPO=C, P=G.pose.bones, W=G.matrix_world, PH=lambda b: G.matrix_world @ G.pose.bones[b].head)
    exec(open("D:/Pipa Verse/Pipa-Verse/tools/animacao/colisao.py", encoding="utf-8").read(), g)
    _COL.update(g=g, C=C); return _COL
def resolver_bracos(f, se, sd, folga=0.004, it_max=8):
    """afasta a mão (e com ela o braço, pelo IK) do corpo e do outro braço até 0 vértice dentro; devolve os desvios"""
    g = _preparar_colisao()["g"]; est = {"Left": se, "Right": sd}; dlt = {"Left": Vector(), "Right": Vector()}
    for _ in range(it_max):
        vs = g["_malha"](); mexeu = False
        for l in ("Left", "Right"):
            r = g["medir_membro"]("braco_" + l, vs); d = Vector()
            for alvo, k in (("corpo", 1.0), ("membro", 0.6)):
                pen, nrm, n, fundo = r[alvo]
                if pen > 0.0003 and nrm.length > 0: d += nrm * (pen + folga) * k
            if d.length > 0:
                dlt[l] += d; s_ = est[l]; mexeu = True
                mao_em(l, s_[0] + DESV.get((l, canon(f)), Vector()) + dlt[l], s_[1], s_[2]); dedos(l, s_[3])
        if not mexeu: break
    return dlt

# ------------------------------------------------------------------ geração
def _gerar_iter(q0=0, q1=Q_FIM, gravar=True, linha_pele=True, saida=None):
    global _CACHE_D
    _CACHE_D = {}
    modo("rapido")
    sc.frame_set(0)
    for o in [G] + [bpy.data.objects.get(n) for n in ("reu_pedra", "reu_meada", "reu_linha")]:
        if o and o.animation_data: o.animation_data.action = None
    if RESOLVER: _preparar_colisao(); modo("rapido")
    criar_pedra(); criar_meada_voltas(); criar_linha()
    criar_cena_ref(FIO_A, FIO_B, PIPA_POS)
    # pré: pedra pendurada da meada até q32 (só a mão esquerda importa)
    pend = None
    for f in range(16, 33):
        corpo(canais_corpo(f)); se = est_esq(f); mao_em("Left", se[0], se[1], se[2]); dedos("Left", se[3])
        if pend is None: pend = Pendulo(saida_meada() - U * 0.02)
        p_ = pend.passo(saida_meada(), comp_pend(f))
        p2, emp = pedra_fora(p_, bvh_corpo())
        if emp: pend.p = p2; pend.v = pend.v * 0.5
        PEDRA_PEND[f] = p2
    pend = Pendulo(PEDRA_PEND[32]); queda = None
    ossos = [pb.name for pb in G.pose.bones]
    REG = {"ossos": {n: [] for n in ossos}, "pedra": [], "meada": [], "linha": [], "info": []}
    ult_q = {}
    for f in range(q0, q1 + 1):
        se, sd = pose_corpo_e_maos(f)
        if RESOLVER:
            dl = resolver_bracos(f, se, sd)
            for l, v in dl.items():
                if v.length > 0: REG.setdefault("resolvido", {})[f"{l}:{canon(f)}"] = list(v + DESV.get((l, canon(f)), Vector()))
        for n in ossos:
            loc, q, _ = G.pose.bones[n].matrix_basis.decompose()
            if n in ult_q and ult_q[n].dot(q) < 0: q = -q
            ult_q[n] = q; REG["ossos"][n].append((loc.copy(), q.copy()))
        # ---- pedra
        if f < 16: pp = PEDRA_PEND[16]
        elif f <= 32: pp = PEDRA_PEND[f]
        elif f < Q_RAMPA0 + 6:
            pp = pend.passo(pinca_m(), comp_pend(f))
            p2, emp = pedra_fora(pp, bvh_corpo())
            if emp: pend.p = p2; pend.v = pend.v * 0.5; pp = p2
            if f >= Q_RAMPA0: pp = pp.lerp(pedra_giro(f), ss((f - Q_RAMPA0) / 6.0))
        elif f <= Q_REL: pp = pedra_giro(f)
        else: pp = pedra_voo(f)
        # ---- meada
        if f < Q_LARGA: Mm = meada_mat_mao(f)
        else:
            if queda is None: queda = Queda(meada_mat_mao(Q_LARGA - 1)); queda.v = F * 0.030 + L * 0.018 + U * 0.004   # solta para a frente, longe dos pés
            Mm = queda.passo(f)
        # ---- linha
        E = saida_meada() if f < Q_LARGA else Mm.translation.copy()
        dirp = (E - pp).normalized() if (E - pp).length > 1e-6 else U
        fim = pp + dirp * (R_PEDRA * 0.7)
        pts = [E.copy()]; maos = [P("LeftHand"), P("RightHand")]
        if f < 32:
            pts += segmento(E, fim, 20)
        elif f <= Q_REL + 2:
            pn_ = pinca_m()
            if f > Q_REL: pn_ = pn_.lerp((E + fim) / 2, ss((f - Q_REL) / 3.0))
            pts += segmento(E, pn_, 40, cai=0.03 if f > 36 else 0.0)
            pts += segmento(pn_, fim, 40)
        elif f <= Q_APEX:
            pts += segmento(E, fim, 80, cai=0.05)
        else:
            nv, psi = voltas_no_fio(f)
            seg_ini = E
            pegas = [l for l in ("Left", "Right") if mao_segura_linha(l, f)]
            if f >= Q_LARGA and pegas:
                pegas.sort(key=lambda l: canal_m(l, "c85")[0].dot(DIR_L))
                c0 = canal_m(pegas[0], "c85")[0]
                mid = (E + c0) / 2; mid.z = max(0.06, min(E.z, c0.z) - 0.25)
                for i in range(1, 30):
                    u = i / 30; p = E * (1 - u) ** 2 + mid * 2 * u * (1 - u) + c0 * u * u; p.z = max(p.z, R_LINHA + 0.002); pts.append(p)
                prev = pts[-1]
                for l in pegas:
                    dentro = pelo_canal(l, "c85", prev); pts += segmento(prev, dentro[0], 6); pts += dentro[1:]; prev = pts[-1]
                seg_ini = prev
            elif pegas and f < Q_LARGA:
                prev = E
                for l in sorted(pegas, key=lambda l: canal_m(l, "c85")[0].dot(DIR_L)):
                    if l == "Left": continue
                    dentro = pelo_canal(l, "c85", prev); pts += segmento(prev, dentro[0], 10); pts += dentro[1:]; prev = pts[-1]
                seg_ini = prev
            pts += segmento(seg_ini, W_T, 60, cai=0.0 if f >= Q_ENROLA else 0.03)
            if nv > 0: pts += helice_fio(nv, psi)
            pts += segmento(pts[-1], fim, 12)
        pts = reamostrar(pts, N_LINHA, maos)
        if linha_pele:
            mods_medida(False); mav = malha_av(); bv = [mao_bvh(l, mav)[0] for l in ("Left", "Right")]; mods_medida(True)
            pts = fora_da_pele(pts, bv, set())
        for p in pts: p.z = max(p.z, R_LINHA + 0.0003)
        REG["pedra"].append((pp.copy(), dirp.copy())); REG["meada"].append(Mm.copy()); REG["linha"].append([p.copy() for p in pts])
        REG["info"].append(dict(f=f, pe=dict(INFO_PE)))
        yield f
    if gravar: gravar_tudo(REG, q0, q1)
    if _COL.get("C"):
        try: bpy.data.objects.remove(_COL["C"], do_unlink=True)
        except Exception: pass
        _COL.clear()
    if RESOLVER: suavizar_e_gravar_desvios(REG.get("resolvido", {}), q0, q1)
    modo("ver")
    if saida is not None: saida["REG"] = REG
    yield "fim"

def gerar(q0=0, q1=Q_FIM, gravar=True, linha_pele=True):
    s = {}
    for _ in _gerar_iter(q0, q1, gravar, linha_pele, s): pass
    return s["REG"]
STATUS = B_ + "status_geracao.json"
def gerar_timer(q0=0, q1=Q_FIM, gravar=True, linha_pele=True, depois=None):
    """roda a geração em partes (timer do Blender): a janela continua viva e o MCP não estoura o tempo"""
    s = {}; it = _gerar_iter(q0, q1, gravar, linha_pele, s); t0 = time.time()
    def passo():
        try:
            t = time.time()
            while time.time() - t < 0.4:
                r = next(it)
                if r == "fim":
                    json.dump(dict(estado="fim", seg=time.time() - t0), open(STATUS, "w"))
                    if depois: depois(s["REG"])
                    return None
                json.dump(dict(estado="rodando", quadro=r, seg=time.time() - t0), open(STATUS, "w"))
        except Exception:
            import traceback; json.dump(dict(estado="erro", erro=traceback.format_exc()), open(STATUS, "w")); modo("ver"); return None
        return 0.01
    json.dump(dict(estado="começou"), open(STATUS, "w"))
    bpy.app.timers.register(passo, first_interval=0.05)

RESOLVER = globals().get("RESOLVER", False)
def suavizar_e_gravar_desvios(res, q0, q1):
    """desvios resolvidos por quadro -> curva suave no tempo (janela gaussiana; nunca menor que o necessário)"""
    out = {}
    for l in ("Left", "Right"):
        need = {f: Vector(res[f"{l}:{f}"]) if f"{l}:{f}" in res else DESV.get((l, f), Vector()) for f in range(q0, q1 + 1)}
        serie = dict(need)
        for _ in range(4):
            sm = {}
            for f in serie:
                acc = Vector(); ws = 0.0
                for d in range(-5, 6):
                    w = math.exp(-(d / 2.5) ** 2); acc += serie.get(f + d, serie[f]) * w; ws += w
                sm[f] = acc / ws
                n_ = need[f]
                if n_.length > 0 and sm[f].dot(n_.normalized()) < n_.length: sm[f] = sm[f] + n_.normalized() * (n_.length - sm[f].dot(n_.normalized()))
            serie = sm
        for f, v in serie.items():
            if v.length > 1e-5: out[f"{l}:{f}"] = list(v)
    json.dump(out, open(DESV_ARQ, "w"), indent=0)

def _fc(act, dono, path, idx, grupo=""):
    return act.fcurve_ensure_for_datablock(dono, path, index=idx, group_name=grupo)
def _chaves(fc, quadros, valores):
    fc.keyframe_points.clear(); n = len(quadros); fc.keyframe_points.add(n)
    co = [0.0] * (2 * n)
    for i, (q, v) in enumerate(zip(quadros, valores)): co[2 * i] = q; co[2 * i + 1] = v
    fc.keyframe_points.foreach_set("co", co)
    fc.keyframe_points.foreach_set("interpolation", [1] * n)   # LINEAR (há chave em todo quadro)
    fc.update()
def _acao_nova(nome, dono):
    a = bpy.data.actions.get(nome)
    if a: bpy.data.actions.remove(a)
    a = bpy.data.actions.new(nome); a.use_fake_user = True
    dono.animation_data_create(); dono.animation_data.action = a
    return a
def gravar_tudo(REG, q0, q1):
    qs = list(range(q0, q1 + 1))
    for pb in G.pose.bones: pb.rotation_mode = 'QUATERNION'
    act = _acao_nova(NOME, G)
    for n, lista in REG["ossos"].items():
        locs = [x[0] for x in lista]; qts = [x[1] for x in lista]
        for i in range(3): _chaves(_fc(act, G, f'pose.bones["{n}"].location', i, n), qs, [l[i] for l in locs])
        for i in range(4): _chaves(_fc(act, G, f'pose.bones["{n}"].rotation_quaternion', i, n), qs, [q[i] for q in qts])
    pedra = bpy.data.objects["reu_pedra"]; pedra.rotation_mode = 'QUATERNION'
    ap = _acao_nova(NOME + "_pedra", pedra); rots = []
    for p, d in REG["pedra"]:
        q = d.to_track_quat('-Z', 'Y')
        if rots and rots[-1].dot(q) < 0: q = -q
        rots.append(q)
    for i in range(3): _chaves(_fc(ap, pedra, "location", i), qs, [p[0][i] for p in REG["pedra"]])
    for i in range(4): _chaves(_fc(ap, pedra, "rotation_quaternion", i), qs, [q[i] for q in rots])
    me = bpy.data.objects["reu_meada"]; me.rotation_mode = 'QUATERNION'
    am = _acao_nova(NOME + "_meada", me); ql = []
    for M in REG["meada"]:
        q = M.to_quaternion()
        if ql and ql[-1].dot(q) < 0: q = -q
        ql.append(q)
    for i in range(3): _chaves(_fc(am, me, "location", i), qs, [M.translation[i] for M in REG["meada"]])
    for i in range(4): _chaves(_fc(am, me, "rotation_quaternion", i), qs, [q[i] for q in ql])
    lin = bpy.data.objects["reu_linha"]
    alo = _acao_nova(NOME + "_linha_obj", lin)
    for ob, q_ap, a_ in ((pedra, 22, ap), (me, 17, am), (lin, 17, alo)):
        for prop in ("hide_viewport", "hide_render"):
            fc = _fc(a_, ob, prop, 0); fc.keyframe_points.clear(); fc.keyframe_points.add(2)
            fc.keyframe_points.foreach_set("co", [q0, 1.0, q_ap, 0.0]); fc.keyframe_points.foreach_set("interpolation", [0, 0]); fc.update()
    cu = lin.data
    al = _acao_nova(NOME + "_linha", cu)
    for k in range(N_LINHA):
        for i in range(3):
            _chaves(_fc(al, cu, f"splines[0].points[{k}].co", i), qs, [REG["linha"][j][k][i] for j in range(len(qs))])
    sc.frame_start, sc.frame_end = q0, q1; sc.render.fps = 30
