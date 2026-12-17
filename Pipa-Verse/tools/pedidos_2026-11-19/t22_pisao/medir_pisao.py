# T22 (22/11/2026): gera kb_chute_chao (confere que ficou IDÊNTICO ao JSON aprovado) e kb_pisao_chao no golpe_chao.py,
# mede TODOS os quadros (biomecânica, membro × corpo, pé × chão, pé × alvo, deslize do pé de apoio, tremor, distorção da
# malha, volta à guarda), exporta o JSON e grava o relatório em medidas/. Config em medidas/cfg.json:
#   {"fotos": [quadros], "ficar": false}  ficar=true -> monta a sequência guarda→chute→pisão→guarda, salva e deixa tocando.
import bpy, math, json, os, io, contextlib
from mathutils import Vector
W = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-19/t22_pisao/"
B = "D:/Pipa Verse/Pipa-Verse/tools/animacao/"
CFG = json.load(open(W + "medidas/cfg.json", encoding="utf-8")) if os.path.exists(W + "medidas/cfg.json") else {}
Z_TOPO = CFG.get("z_topo", 0.18); ALVO_X = (0.45, 0.75); ALVO_LAT = (-0.40, 0.30)
LOG = []
def log(*a): LOG.append(" ".join(str(x) for x in a))

def gerar(golpe, arq=None):
    arq = arq or (B + "kb/golpe_chao.py")
    buf = io.StringIO()
    g = {"__name__": "golpe", "GOLPE": golpe, "JOELHO_FORA": 0.05, "Z_TOPO": Z_TOPO}
    with contextlib.redirect_stdout(buf):
        exec(compile(open(arq, encoding="utf-8").read(), arq, "exec"), g)
    return g, buf.getvalue()

def exportar(acao, arq):
    from mathutils import Matrix
    sc = bpy.context.scene; G = bpy.data.objects["Genies"]; pb = G.pose.bones; bones = G.data.bones
    G.animation_data.use_nla = False
    M = Matrix(((-1, 0, 0), (0, 0, 1), (0, -1, 0)))
    BASE = ["Hips", "Spine", "Spine1", "Spine2", "Neck", "Head", "LeftShoulder", "LeftArm", "LeftForeArm", "LeftHand",
            "RightShoulder", "RightArm", "RightForeArm", "RightHand", "LeftUpLeg", "LeftLeg", "LeftFoot", "LeftToeBase",
            "RightUpLeg", "RightLeg", "RightFoot", "RightToeBase"]
    DEDOS = [f"{l}Hand{d}{k}" for l in ("Left", "Right") for d in ("Thumb", "Index", "Middle", "Ring", "Pinky") for k in (1, 2, 3)]
    TORCAO = [f"{l}ForeArmTwist{k}Bind" for l in ("Left", "Right") for k in (1, 2, 3)]
    OSSOS = [n for n in BASE + DEDOS + TORCAO if n in pb]
    a = bpy.data.actions[acao]; G.animation_data.action = a; N = int(a.frame_range[1]) + 1
    rot, quadril = [], []
    for k in range(N):
        sc.frame_set(k)
        for n in OSSOS:
            D = pb[n].matrix.to_3x3() @ bones[n].matrix_local.to_3x3().inverted()
            q = (M @ D @ M.transposed()).to_quaternion()
            rot += [round(q.x, 6), round(q.y, 6), round(q.z, 6), round(q.w, 6)]
        h = M @ pb["Hips"].head; quadril += [round(h.x, 5), round(h.y, 5), round(h.z, 5)]
    d = dict(acao=acao, fps=30, quadros=N, ossos=OSSOS, rot=rot, quadril=quadril)
    json.dump(d, open(arq, "w")); return d

def malha(CORPO):
    dg = bpy.context.evaluated_depsgraph_get(); ev = CORPO.evaluated_get(dg); me = ev.to_mesh(); M = CORPO.matrix_world
    vs = [M @ v.co for v in me.vertices]; ev.to_mesh_clear(); return vs

def rodar():
    try:
        sc = bpy.context.scene; G = bpy.data.objects["Genies"]
        # ---- 1. chute aprovado: tem que sair idêntico
        g, _ = gerar("chute_chao", W + "antes/golpe_chao_2026-11-22.py")
        velho = exportar("kb_chute_chao", W + "medidas/chute_gerador_antes.json")
        g, _ = gerar("chute_chao")
        ap = json.load(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-19/t21_lutas/aguardando_aprovacao/pose_kb_chute_chao.json"))
        nv = exportar("kb_chute_chao", W + "medidas/chute_reexport.json")
        dif_r = max(abs(a - b) for a, b in zip(ap["rot"], nv["rot"])); dif_q = max(abs(a - b) for a, b in zip(ap["quadril"], nv["quadril"]))
        dv = max(abs(a - b) for a, b in zip(velho["rot"] + velho["quadril"], nv["rot"] + nv["quadril"]))
        nd = sum(1 for a, b in zip(ap["rot"], nv["rot"]) if a != b)
        log("CHUTE_CHAO gerador ANTES (cópia datada) x gerador NOVO: maior diferença %.6f -> %s" % (dv, "IDÊNTICO" if dv == 0 else "DIFERENTE"))
        log("CHUTE_CHAO x JSON aprovado: %d de %d números diferem no 6º decimal (arredondamento)" % (nd, len(ap["rot"])))
        log("CHUTE_CHAO x JSON aprovado: mesmos ossos", ap["ossos"] == nv["ossos"], "| quadros", ap["quadros"], nv["quadros"],
            "| maior diferença rot %.6f quadril %.5f m" % (dif_r, dif_q), "-> IDÊNTICO" if dif_r == 0 and dif_q == 0 else "-> DIFERENTE")
        # ---- 2. pisão
        g, saida = gerar("pisao_chao")
        log("--- saída do gerador (pisão)"); LOG.extend("   " + s for s in saida.strip().splitlines())
        ACAO = "kb_pisao_chao"; N = int(bpy.data.actions[ACAO].frame_range[1]) + 1
        exportar(ACAO, W + "aguardando_aprovacao/pose_kb_pisao_chao.json")
        O, F, L, U = g["O"], g["F"], g["L"], g["U"]
        def rel(v): d = v - O; return (d.dot(F), d.dot(L), v.z)
        CORPO = bpy.data.objects["Default"]
        GRP = {gr.index: gr.name for gr in CORPO.vertex_groups}
        DONO = [GRP[max(v.groups, key=lambda x: x.weight).group].replace("Bind", "") if v.groups else "" for v in CORPO.data.vertices]
        PE = {l: [i for i, d in enumerate(DONO) if d in (l + "Foot", l + "ToeBase")] for l in ("Left", "Right")}
        # ---- biomecânica (todos os quadros)
        exec(compile(open(B + "biomecanica.py", encoding="utf-8").read(), B + "biomecanica.py", "exec"), globals())
        G.animation_data.action = None
        for pb in G.pose.bones: pb.matrix_basis.identity()
        bpy.context.view_layer.update()
        bio = Biomecanica(G)
        for acao in ("kb_guarda_APROVADA", "kb_chute_chao", ACAO):
            pior, fora = bio.conferir_acao(acao)
            log("BIOMECÂNICA %s: %s | %d violações" % (acao, Biomecanica.resumo(pior, fora), len(fora)))
            if acao == ACAO:
                for k in sorted(pior): log("   %-22s %+7.1f° (q%d)  limite %s" % (k, pior[k][0], pior[k][1], LIMITES[k.split('_', 1)[1] if k.startswith(('Right_', 'Left_')) else k]))
                for f, k, v, lim in fora[:20]: log("   FORA q%d %s %s %s" % (f, k, v, lim))
        # tornozelo quadro a quadro (canela × pé)
        G.animation_data.action = bpy.data.actions[ACAO]
        lin = []
        for fr in range(N):
            sc.frame_set(fr); m = bio.medir()
            lin.append("q%02d D %+5.1f E %+5.1f | joelho D %5.1f E %5.1f | quadril_flex D %5.1f | joelho_rot D %+5.1f | quadril_abd D %+5.1f rot D %+5.1f" % (fr, m["Right_tornozelo"], m["Left_tornozelo"], m["Right_joelho_flex"], m["Left_joelho_flex"], m["Right_quadril_flex"], m["Right_joelho_rot"], m["Right_quadril_abd"], m["Right_quadril_rot"]))
        log("--- tornozelo/joelho por quadro (− = ponta p/ cima, + = p/ baixo)"); LOG.extend("   " + s for s in lin)
        # ---- membro × corpo (malha, rosto incluso)
        buf = io.StringIO()
        with contextlib.redirect_stdout(buf):
            exec(compile(open(B + "checar_corpo.py", encoding="utf-8").read(), "checar_corpo.py", "exec"), {"__name__": "__main__", "ACAO": ACAO, "bpy": bpy})
        cc = buf.getvalue().strip().splitlines()
        log("COLISÃO membro × corpo:", cc[-1]); LOG.extend("   " + s for s in cc[:-1] if not s.endswith(" ok"))
        # ---- pé × chão, pé × alvo, deslize, distorção, volta à guarda
        G.animation_data.action = bpy.data.actions["kb_guarda_APROVADA"]; sc.frame_set(0)
        OS = [pb.name for pb in G.pose.bones if not pb.name.endswith("Bind") or "ForeArmTwist" in pb.name]
        guarda0 = {b: (G.matrix_world @ G.pose.bones[b].head).copy() for b in OS}
        vs_g = malha(CORPO)
        G.animation_data.action = bpy.data.actions[ACAO]
        me0 = CORPO.data; EDG = [tuple(e.vertices) for e in me0.edges]
        JUNTAS = ("RightLeg", "LeftLeg", "RightFoot", "LeftFoot", "RightUpLeg", "LeftUpLeg", "RightForeArm", "LeftForeArm", "RightHand", "LeftHand", "Neck", "Head")
        EJ = [(a, b, DONO[a]) for a, b in EDG if DONO[a] in JUNTAS]
        L0 = [(vs_g[a] - vs_g[b]).length for a, b, _ in EJ]
        chao = {"Left": 9.0, "Right": 9.0}; alvo_pen = {}; folga = []; desl_e = 0.0; desl_d = 0.0; dmin = (9.0, ""); dmax = (0.0, "")
        bola0 = None; bola_imp = None; pos = {}; pzc = {}; dedo = {'Left': (0.0, 0), 'Right': (0.0, 0)}
        for fr in range(N):
            sc.frame_set(fr); vs = malha(CORPO)
            pzc[fr] = {l: min(vs[i].z for i in PE[l]) for l in ("Left", "Right")}
            for l in ("Left", "Right"): chao[l] = min(chao[l], pzc[fr][l])
            for i, v in enumerate(vs):
                x, y, z = rel(v)
                if ALVO_X[0] < x < ALVO_X[1] and ALVO_LAT[0] < y < ALVO_LAT[1] and z < Z_TOPO:
                    p = min(Z_TOPO - z, x - ALVO_X[0], ALVO_X[1] - x)
                    k = DONO[i]
                    if p > alvo_pen.get(k, (0, 0))[0]: alvo_pen[k] = (p, fr)
            sola = [rel(vs[i])[2] - Z_TOPO for i in PE["Right"] if ALVO_X[0] < rel(vs[i])[0] < ALVO_X[1]]
            folga.append(min(sola) if sola else None)
            be = G.matrix_world @ G.pose.bones["LeftToeBase"].head
            if bola0 is None: bola0 = be.copy()
            dd = be - bola0; desl_e = max(desl_e, math.hypot(dd.x, dd.y))
            bd = G.matrix_world @ G.pose.bones["RightFoot"].head
            if fr == 9: bola_imp = bd.copy()
            if bola_imp is not None and 9 <= fr <= 12: dd = bd - bola_imp; desl_d = max(desl_d, dd.length)
            for (a, b, k), l0 in zip(EJ, L0):
                if l0 < 0.002: continue
                r = (vs[a] - vs[b]).length / l0
                if r < dmin[0]: dmin = (r, "%s q%d" % (k, fr))
                if r > dmax[0]: dmax = (r, "%s q%d" % (k, fr))
            pos[fr] = {b: (G.matrix_world @ G.pose.bones[b].head).copy() for b in OS}
            for l in ("Left", "Right"):
                rl = (G.pose.bones[l + "Foot"].matrix.to_3x3().normalized().inverted() @ G.pose.bones[l + "ToeBase"].matrix.to_3x3().normalized()).to_quaternion()
                r0 = (G.data.bones[l + "Foot"].matrix_local.to_3x3().normalized().inverted() @ G.data.bones[l + "ToeBase"].matrix_local.to_3x3().normalized()).to_quaternion()
                ang = math.degrees(r0.rotation_difference(rl).angle); ang = 360 - ang if ang > 180 else ang
                if ang > dedo[l][0]: dedo[l] = (ang, fr)
        G.animation_data.action = bpy.data.actions["kb_chute_chao"]; cmin = (9.0, ""); cmax = (0.0, ""); cchao = 9.0
        for fr in range(24):
            sc.frame_set(fr); vs = malha(CORPO); cchao = min(cchao, min(vs[i].z for l in PE for i in PE[l]))
            for (a_, b_, k), l0 in zip(EJ, L0):
                if l0 < 0.002: continue
                r = (vs[a_] - vs[b_]).length / l0
                if r < cmin[0]: cmin = (r, "%s q%d" % (k, fr))
                if r > cmax[0]: cmax = (r, "%s q%d" % (k, fr))
        G.animation_data.action = bpy.data.actions[ACAO]
        log("REFERÊNCIA chute aprovado: distorção menor %.2f (%s), maior %.2f (%s) | pé×chão %+.1f mm" % (cmin + cmax + (cchao * 1000,)))
        log("PÉ × CHÃO (malha, z mínimo): E %+.1f mm, D %+.1f mm (guarda aprovada: E %+.1f D %+.1f)" % (
            chao["Left"] * 1000, chao["Right"] * 1000, min(vs_g[i].z for i in PE["Left"]) * 1000, min(vs_g[i].z for i in PE["Right"]) * 1000))
        log("PÉ × ALVO (topo %.2f m, %.2f–%.2f m à frente): penetração por osso (mm):" % (Z_TOPO, ALVO_X[0], ALVO_X[1]),
            {k: (round(v[0] * 1000, 1), "q%d" % v[1]) for k, v in alvo_pen.items()} or "NENHUMA")
        log("FOLGA sola × topo do alvo por quadro (mm, só onde o pé está em cima do alvo):",
            " ".join("q%d:%s" % (k, "-" if v is None else "%.1f" % (v * 1000)) for k, v in enumerate(folga)))
        log("DESLIZE: pé de apoio (bola esquerda) %.1f mm em todo o golpe | pé do pisão em cima do alvo q9–q12 %.1f mm" % (desl_e * 1000, desl_d * 1000))
        log("DISTORÇÃO da malha nas juntas (aresta / mesma aresta na guarda q0): menor %.2f (%s), maior %.2f (%s)" % (dmin + dmax))
        vg = max((pos[0][b] - guarda0[b]).length for b in OS); vf = max((pos[N - 1][b] - guarda0[b]).length for b in OS)
        log("VOLTA À GUARDA: q0 × guarda q0 %.1f mm | q%d × guarda q0 %.1f mm" % (vg * 1000, N - 1, vf * 1000))
        trem = []
        TB = ("Hips", "Head", "LeftHand", "RightHand", "LeftForeArm", "RightForeArm", "LeftFoot", "RightFoot", "LeftLeg", "RightLeg", "LeftToeBase", "RightToeBase")
        for b in TB:
            acc = [((pos[min(k + 1, N - 1)][b] - pos[k][b]) - (pos[k][b] - pos[max(k - 1, 0)][b])) for k in range(N)]
            for k in range(1, N - 1):
                if min(acc[k].length, acc[k - 1].length, acc[k + 1].length) > 0.004 and acc[k].dot(acc[k - 1]) < 0 and acc[k].dot(acc[k + 1]) < 0: trem.append((b, k))
        log("TREMOR:", len(trem), trem[:10])
        log("DEDOS (dobra no metatarso, limite 40°): E %.1f° (q%d), D %.1f° (q%d)" % (dedo["Left"] + dedo["Right"]))
        log("--- trajetória (frente, lado, altura) do tornozelo D e do quadril por quadro")
        for fr in range(N):
            a = rel(pos[fr]["RightFoot"]); h = rel(pos[fr]["Hips"]); k = rel(pos[fr]["RightLeg"])
            log("   q%02d tornozelo D (%.3f %+.3f %.3f) joelho D (%.3f %+.3f %.3f) quadril (%.3f %+.3f %.3f) | pé×chão D %+.1f E %+.1f mm" % ((fr,) + a + k + h + (pzc[fr]["Right"] * 1000, pzc[fr]["Left"] * 1000)))
        # ---- fotos (zoom nas juntas)
        fotos = CFG.get("fotos", [])
        if fotos:
            w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]; sp = area.spaces.active; rv = sp.region_3d
            sp.overlay.show_overlays = False; sp.shading.type = 'MATERIAL'; sc.render.resolution_x, sc.render.resolution_y = 640, 640
            os.makedirs(W + "fotos", exist_ok=True)
            for fr in fotos:
                sc.frame_set(fr)
                vistas = [("corpo_lado", Vector((0.25, 0, 0.6)), Vector((1, -0.05, 0.08)), 2.4), ("corpo_34", Vector((0.25, 0, 0.6)), Vector((0.8, -1, 0.3)), 2.4),
                          ("corpo_frente", Vector((0.25, 0, 0.6)), Vector((0.15, -1, 0.15)), 2.4)]
                for nome, bone in (("tornozelos", "RightFoot"), ("joelhos", "RightLeg"), ("maos", "Head")):
                    pc = G.matrix_world @ G.pose.bones[bone].head
                    vistas.append((nome + "_lado", pc, Vector((1, -0.1, 0.1)), 0.9)); vistas.append((nome + "_tras", pc, Vector((-0.6, 0.8, 0.3)), 0.9))
                for nome, c, d, dd in vistas:
                    if nome.startswith("corpo"): c = O + F * 0.25 + U * 0.6
                    rv.view_location = c; rv.view_distance = dd; rv.view_perspective = 'PERSP'; rv.view_rotation = (F * -d.y + L * d.x + U * d.z).normalized() if False else d.normalized().to_track_quat('Z', 'Y')
                    with bpy.context.temp_override(window=w, area=area): bpy.ops.render.opengl(view_context=True)
                    bpy.data.images["Render Result"].save_render(W + "fotos/pisao_q%02d_%s.png" % (fr, nome))
            sp.overlay.show_overlays = True; sp.overlay.show_bones = False
        sc.frame_set(0)
    except Exception:
        import traceback; log(traceback.format_exc())
    open(W + "medidas/" + CFG.get("saida", "medidas.txt"), "w", encoding="utf-8").write("\n".join(LOG))
    if CFG.get("ficar"):
        try:
            m = {"__name__": "mostrar", "SEQ": ["kb_chute_chao", "kb_pisao_chao"]}
            exec(compile(open(W + "mostrar_sequencia.py", encoding="utf-8").read(), W + "mostrar_sequencia.py", "exec"), m)
        except Exception:
            import traceback; open(W + "medidas/mostrar_erro.txt", "w").write(traceback.format_exc())
    else:
        bpy.ops.wm.quit_blender()
    return None
bpy.app.timers.register(rodar, first_interval=3.0)
