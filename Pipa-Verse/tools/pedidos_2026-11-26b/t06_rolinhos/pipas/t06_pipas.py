# 26/11/2026 (pedido do Eduardo): pose do avatar segurando CADA pipa do jogo pelas extremidades (44 pipas-modelo + a quadrada).
# Para cada modelo: a pipa na medida da mão do jogo (PipasModelos.EscalaModelo × 0,6 de JogoCenasLoja.PIPA_NA_MAO_ESCALA; quadrada:
# 0,6 m de altura), em pé à frente do peito, a face desenhada para a frente (cabresto do lado do avatar). Escolhe o par de extremidades
# (pontas laterais, ponta de baixo, ponta de cima) com distância na mão mais perto de 0,45 m (dentro de 0,28–0,62 m) e gira a pipa no
# próprio plano até esse par ficar na horizontal. Cada mão pega a ponta por fora: palma virada para a pipa, dedos passando por trás da
# borda para a frente e fechando na face da frente, polegar na face de trás, do lado do avatar (pinça). Dedos fecham até a malha da pipa (1° por passo, folga 2,5 mm).
# O giro dos dedos em volta da borda é escolhido pelo menor punho (Biomecanica). Grava a ação "segurar_pipa_<modelo>" e a do empty
# "PEGA_<modelo>" (a pipa). Uso: exec com MODELOS = [...]; devolve RES por modelo.
import bpy, math, json, re
import numpy as np
from mathutils import Vector, Matrix, Quaternion
from mathutils.bvhtree import BVHTree
RAIZ = r"D:\Pipa Verse\Pipa-Verse"
lib = {"bpy": bpy, "SO_BIBLIOTECA": True, "PAR": {"PASSO": 1.0}}
exec(open(RAIZ + r"\tools\pedidos_2026-11-26b\t06_rolinhos\blender\t06_pose_nova.py", encoding="utf-8").read(), lib)
G = lib["G"]; P = lib["P"]; Wm = lib["Wm"]; setW = lib["setW"]; ik2 = lib["ik2"]; upd = lib["upd"]; F, L, U = lib["F"], lib["L"], lib["U"]
quadro_mao = lib["quadro_mao"]; OFF = lib["OFF"]; corpo = lib["corpo"]; mao_em = lib["mao_em"]; zerar_dedos = lib["zerar_dedos"]
malha = lib["malha"]; menor = lib["menor"]; SEG = lib["SEG"]; VDEDO = lib["VDEDO"]; VPALMA = lib["VPALMA"]; VMAO = lib["VMAO"]
bio = lib["bio"]; Biomecanica = lib["Biomecanica"]; dono = lib["dono"]; CORPO_N = lib["CORPO_N"]; VMEMBRO = lib["VMEMBRO"]
dentro = lib["dentro"]; torcao = lib["torcao"]; CADEIA = lib["CADEIA"]; TWB = lib["TWB"]; HIP0 = lib["HIP0"]; OMBRO_Z = lib["OMBRO_Z"]
sc = bpy.context.scene; M = bpy.data.objects["Default"]; CICLO = 60
CAT = {p["modelo"]: p for p in json.load(open(RAIZ + r"\PipaVerse-Unity63\Assets\PipaVerse\Resources\PipasModelos\catalogo.json", encoding="utf-8"))["pipas"]}
CORPO_PIPA = ("vela", "vareta", "aba", "linha_armacao", "tensor", "papel", "amarracao", "no_", "conector", "bolinha", "cabresto")
CAUDA = ("fita", "laco", "manga", "rabiola", "rabo", "biruta")
PAR = globals().get("PAR", {}) or {}
def par(k, v): return PAR.get(k, v)

def parte(c, o): return re.sub(r"^PipaA_quadrada_", "", o.name.replace(c.name + "_", ""))
def eh_corpo(c, o): return o.type == 'MESH' and parte(c, o).startswith(CORPO_PIPA)
def eh_cauda(c, o): return parte(c, o).startswith(CAUDA)

def preparar(nome):
    """empty PEGA_<nome> no centro do corpo da pipa (x, z do meio; y do meio), com todos os objetos filhos; cauda escondida."""
    c = bpy.data.collections[nome]
    e = bpy.data.objects.get("PEGA_" + nome)
    obs = list(c.all_objects)
    if e is None:
        pts = np.concatenate([np.array([o.matrix_world @ v.co for v in o.data.vertices]) for o in obs if eh_corpo(c, o) and len(o.data.vertices)])
        cen = Vector(((pts[:, 0].min() + pts[:, 0].max()) / 2, (pts[:, 1].min() + pts[:, 1].max()) / 2, (pts[:, 2].min() + pts[:, 2].max()) / 2))
        e = bpy.data.objects.new("PEGA_" + nome, None); c.objects.link(e); e.location = cen; e.empty_display_size = 0.05
        e.rotation_mode = 'QUATERNION'; upd()
        for o in obs:
            if o.parent is None:
                mw = o.matrix_world.copy(); o.parent = e; o.matrix_parent_inverse = e.matrix_world.inverted(); o.matrix_world = mw
        upd()
    for o in obs:
        if eh_cauda(c, o): o.hide_set(True); o.hide_render = True
    # lado do cabresto (fica virado para o avatar): sinal do y do nó do cabresto em relação ao centro, no referencial do empty
    no = [o for o in obs if parte(c, o).startswith("cabresto_no")]
    lado_cab = 1.0
    if no:
        p = e.matrix_world.inverted() @ (no[0].matrix_world @ Vector(np.mean([v.co for v in no[0].data.vertices], axis=0)))
        lado_cab = 1.0 if p.y >= 0 else -1.0
    return c, e, lado_cab

def escala(nome, c, e):
    if nome in CAT:
        i = CAT[nome]; return min(1 / 0.608, 1.6 / max(i["largura"], i["altura"])) * 0.6
    pts = local_pts(c, e); return 0.6 / (pts[:, 2].max() - pts[:, 2].min())

def local_pts(c, e):
    """vértices do corpo da pipa no referencial do empty (filhos diretos: parent_inverse × basis; não depende do quadro)"""
    arr = []
    for o in c.all_objects:
        if not eh_corpo(c, o) or parte(c, o).startswith("cabresto"): continue
        n = len(o.data.vertices)
        if n == 0: continue
        a = np.empty(n * 3); o.data.vertices.foreach_get("co", a); a = a.reshape(-1, 3)
        Ml = np.array(o.matrix_parent_inverse @ o.matrix_basis) if o.parent == e else np.array(e.matrix_world.inverted() @ o.matrix_world)
        a = a @ Ml[:3, :3].T + Ml[:3, 3]; arr.append(a)
    return np.concatenate(arr)

def bvh_pipa(c):
    dg = bpy.context.evaluated_depsgraph_get(); vs, fs = [], []
    for o in c.all_objects:
        if not eh_corpo(c, o): continue
        me = o.evaluated_get(dg).to_mesh(); W = o.matrix_world; b = len(vs)
        vs += [W @ v.co for v in me.vertices]; fs += [tuple(b + i for i in p.vertices) for p in me.polygons]
        o.evaluated_get(dg).to_mesh_clear()
    return BVHTree.FromPolygons(vs, fs)

def escolher_par(pts, S):
    """extremidades no plano (x, z) da pipa (sem escala); par com distância na mão mais perto de 0,45 m (0,28–0,62)."""
    def meio(ix, lado, outro):
        # borda reta (vários vértices na mesma extremidade, até 3 mm): o ponto do meio dela, não um canto qualquer
        v = pts[:, ix]; lim = (v.max() - 0.003) if lado > 0 else (v.min() + 0.003)
        sel = pts[v >= lim] if lado > 0 else pts[v <= lim]
        return sel[np.argsort(sel[:, outro])[len(sel) // 2]]
    ex = {"esq": meio(0, -1, 2), "dir": meio(0, 1, 2), "baixo": meio(2, -1, 0), "cima": meio(2, 1, 0)}
    melhor = None
    for a, b in (("esq", "dir"), ("esq", "baixo"), ("dir", "baixo"), ("baixo", "cima"), ("esq", "cima"), ("dir", "cima")):
        pa, pb = ex[a], ex[b]
        d = float(np.linalg.norm((pa - pb)[[0, 2]])) * S
        if d < 0.15: continue
        ang = abs(math.degrees(math.atan2(pb[2] - pa[2], pb[0] - pa[0])))
        ang = min(ang, 180 - ang)   # quanto a pipa gira para o par ficar na horizontal
        nota = abs(d - par("D_IDEAL", 0.45)) + (0.0 if 0.28 <= d <= 0.62 else 1.0) + ang / 90 * par("PESO_GIRO", 0.5)
        if melhor is None or nota < melhor[0]: melhor = (nota, a, b, pa, pb, d, ang)
    return melhor

def basis(X, Y): Z = X.cross(Y).normalized(); return Matrix((X, Y, Z)).transposed()

POSE = {}
def preparar_pose(nome):
    c, e, lado_cab = preparar(nome)
    S = escala(nome, c, e); pts = local_pts(c, e)
    _, na, nb, pa, pb, d, ang = escolher_par(pts, S)
    # giro no plano da pipa para o par ficar na horizontal: o ponto que fica à esquerda do avatar vai para a mão esquerda
    th = math.atan2(pb[2] - pa[2], pb[0] - pa[0])
    # o menor giro que deixa o par na horizontal (nunca a pipa de ponta-cabeça): ±90° no máximo
    if th > math.pi / 2: th -= math.pi
    elif th < -math.pi / 2: th += math.pi
    POSE[nome] = dict(c=c, e=e, S=S, lado_cab=lado_cab, par=(na, nb), pa=Vector(pa), pb=Vector(pb), d=d, th=th, pts=pts)
    return POSE[nome]

def matriz_pipa(pz, fr, resp):
    """empty da pipa: x local → horizontal (esquerda do avatar), z local → cima girado, y local: cabresto para o avatar"""
    th = pz["th"]
    # vetor do par no plano local (x, z) → horizontal no mundo
    Rin = Matrix.Rotation(-th, 3, 'Y') if True else None   # gira o plano (x, z) em volta do y local
    # eixos do mundo para o referencial local da pipa: x → L', z → U, y → ±F (cabresto para o avatar = −F)
    yl = -F if pz["lado_cab"] > 0 else F
    B = Matrix((L, yl, U)).transposed()            # colunas: onde vão x, y, z locais
    if B.determinant() < 0: B = Matrix((-L, yl, U)).transposed()
    R = B @ Matrix.Rotation(th, 3, 'Y')
    # 27/11: inclinação em volta da linha das duas mãos (eixo L pelo meio delas): + = o topo da pipa vai para a frente (sai da
    # frente do rosto, como quem mostra a pipa deitada); as mãos não saem do lugar
    p_incl = math.radians(pz.get("pitch", par("PITCH", 0.0)))
    R = Matrix.Rotation(p_incl, 3, L) @ R
    S = pz["S"]
    mid = (pz["pa"] + pz["pb"]) * 0.5
    C = HIP0 + F * pz.get("afasta", par("AFASTA", 0.24)) + U * (OMBRO_Z - HIP0.z - par("ALTURA", 0.20)) + U * 0.004 * resp
    C = C - U * pz.get("drop", 0.0) - L * pz.get("lat", 0.0)     # 27/11: um pouco mais baixa e/ou para o lado direito do avatar
    # (27/11: a regra de baixar a pipa até abaixo do queixo foi tirada — com as mãos na altura do quadril o braço não alcançava,
    #  a mão entrava na pipa e o antebraço no corpo em 28 das 45; a pipa fica à frente do peito, como numa pegada real)
    T = C - R @ (mid * S)
    return Matrix.Translation(T) @ R.to_4x4() @ Matrix.Scale(S, 4)

def pegar(l, P0, outward, Mw, bvh, phi):
    """mão l na ponta P0 (mundo): palma para dentro (−outward), dedos ⟂ à borda girados phi em volta da borda a partir de 'para a frente'"""
    frente = normal_frente(Mw)    # dedos passam pela borda para a FRENTE (a face do desenho) e fecham na face da frente; polegar na face de trás (lado do avatar)
    y0 = (frente - outward * frente.dot(outward)).normalized()
    y_t = (Quaternion(outward, math.radians(phi)) @ y0).normalized()
    p_t = -outward
    Rm = quadro_mao(l, y_t, p_t)
    fora = L if l == "Left" else -L
    polo = P(l + "Arm") - U * 0.35 + fora * 0.35 - F * 0.10
    no0 = P0 + outward * 0.022 - y_t * 0.025
    return Rm, no0, polo, y_t

def pose_frame(nome, fr):
    pz = POSE[nome]
    resp = corpo(fr)
    Mw = matriz_pipa(pz, fr, resp)
    pz["e"].matrix_world = Mw; upd()
    return Mw

def normal_frente(Mw):
    n = (Mw.to_3x3() @ Vector((0, 1, 0))).normalized()
    return n if n.dot(F) >= 0 else -n

def pontos_mundo(pz, Mw):
    Pa = Mw @ pz["pa"]; Pb = Mw @ pz["pb"]
    cen = Mw @ Vector((0, 0, 0)); n = normal_frente(Mw)
    if Pa.dot(L) < Pb.dot(L): Pa, Pb = Pb, Pa          # Pa = o mais à esquerda (mão esquerda)
    def fora(p):
        o = p - cen; o = o - n * o.dot(n); return o.normalized()
    return {"Left": (Pa, fora(Pa)), "Right": (Pb, fora(Pb))}

def encostar_mao(l, Rm, no, polo, bvh, normal, alvo_mm=3.0, it=8):
    """anda a mão (dedos abertos) ao longo de 'normal' até a parte da mão MAIS PERTO da pipa ficar a alvo_mm dela"""
    for _ in range(it):
        mao_em(l, Rm, no, polo); vw, _ = malha(); d = menor(bvh, vw, VMAO[l])
        if d > 1.0: break
        if abs(d * 1000 - alvo_mm) < 0.4: break
        no = no - normal * (d - alvo_mm / 1000.0)
    return no

def rosto_e_corpo(pz, Mw, margem=0.02):
    """pontos da pipa na frente do rosto (acima do pescoço, até 9 cm do meio da cabeça para os lados, à frente dela) e a menor
    distância da pipa ao tronco/coxas (malha do corpo, sem os braços)"""
    head = np.array(P("Head")); neck = np.array(P("Neck")); Ln = np.array(L); Fn = np.array(F)
    Mn = np.array(Mw); q = pz["pts"] @ Mn[:3, :3].T + Mn[:3, 3]
    rosto = int(np.sum((q[:, 2] > neck[2] - margem) & (np.abs((q - head) @ Ln) < 0.09 + (margem - 0.02)) & (((q - head) @ Fn) > 0)))
    return rosto, q

def escolher_inclinacao(nome, faixa_phi=range(-90, 91, 15)):
    """27/11: procura a pegada mais natural (custo: inclinação, descida, deslocamento para o lado, afastamento) que deixa o rosto
    livre (0 ponto da pipa na frente dele), a pipa a 2 cm ou mais do tronco/coxas, punho/cotovelo dentro da lei e o antebraço sem
    tocar a pipa nem o corpo. Teste rápido, sem fechar os dedos; o gerador confere tudo de novo depois."""
    pz = POSE[nome]
    cands = []
    for incl in (0, 15, 30, 45, 60, 75):
        for drop in (0.0, 0.05, 0.10, 0.15):
            for lat in (0.0, 0.12, 0.24):
                for af in (0.24, 0.30):
                    cands.append((incl / 90 + drop / 0.15 * 0.6 + lat / 0.24 * 0.6 + (af - 0.24) / 0.06 * 0.2, incl, drop, lat, af))
    cands.sort()
    VANT = [i for i, n in dono.items() if n.startswith(("LeftForeArm", "RightForeArm"))]
    for custo, incl, drop, lat, af in cands:
        pz["pitch"] = incl; pz["drop"] = drop; pz["lat"] = lat; pz["afasta"] = af
        Mw = pose_frame(nome, 0)
        rosto, q = rosto_e_corpo(pz, Mw, margem=0.05)   # folga para a respiração e o balanço
        if rosto: continue
        vw, pol = malha()
        tri = [p for p in pol if all(dono.get(x, "").startswith(CORPO_N) for x in p)]
        bt = BVHTree.FromPolygons(vw, tri)
        if any((bt.find_nearest(Vector(v), 0.02)[0] is not None) for v in q[::7]): continue
        bvh = bvh_pipa(pz["c"]); pts = pontos_mundo(pz, Mw); ok = True
        for l in ("Left", "Right"):
            P0, o = pts[l]; melhor = None
            for phi in faixa_phi:
                Rm, no0, polo, y_t = pegar(l, P0, o, Mw, bvh, phi)
                _, erro = mao_em(l, Rm, no0, polo)
                m = bio.medir(); nota = max(abs(m[l + "_punho"]) / 80, abs(m[l + "_punho_lat"]) / 30, m[l + "_cotovelo_flex"] / 140)
                if erro > 0.01: nota += 1
                if melhor is None or nota < melhor[0]: melhor = (nota, phi)
            if melhor[0] > 0.92: ok = False; break
            Rm, no0, polo, y_t = pegar(l, P0, o, Mw, bvh, melhor[1]); mao_em(l, Rm, no0, polo)
        if not ok: continue
        vw, pol = malha()
        if any((bvh.find_nearest(vw[i], 0.006)[0] is not None) for i in VANT): continue
        if any((bt.find_nearest(vw[i], 0.004)[0] is not None) for i in VMEMBRO): continue
        return (incl, drop, lat, af)
    pz["pitch"] = 0; pz["drop"] = 0; pz["lat"] = 0; pz["afasta"] = 0.24
    return None

def montar(nome, faixa_phi=range(-90, 91, 15)):
    pz = preparar_pose(nome)
    corpo(0)
    pz["incl_ok"] = escolher_inclinacao(nome)
    Mw = pose_frame(nome, 0)
    bvh = bvh_pipa(pz["c"])
    pts = pontos_mundo(pz, Mw)
    escolha = {}
    for l in ("Left", "Right"):
        P0, o = pts[l]
        melhor = None
        for phi in faixa_phi:
            Rm, no0, polo, y_t = pegar(l, P0, o, Mw, bvh, phi)
            mao_em(l, Rm, no0, polo)
            m = bio.medir(); pu = abs(m[l + "_punho"]) / 80; la = abs(m[l + "_punho_lat"]) / 30; co = m[l + "_cotovelo_flex"] / 145
            nota = max(pu, la, co)
            if melhor is None or nota < melhor[0]: melhor = (nota, phi)
        escolha[l] = melhor[1]
    # encostar palma + fechar dedos + polegar no quadro 0
    zerar_dedos("Left", (0, 0, 0, 0)); zerar_dedos("Right", (0, 0, 0, 0))
    NO = {}
    for l in ("Left", "Right"):
        P0, o = pts[l]
        Rm, no0, polo, y_t = pegar(l, P0, o, Mw, bvh, escolha[l])
        no = encostar_mao(l, Rm, no0, polo, bvh, o, alvo_mm=par("ENCOSTA_MM", 3.0))
        NO[l] = (Rm, Mw.inverted() @ no, polo, y_t, escolha[l])
    for l in ("Left", "Right"):
        Rm, nl, polo, y_t, phi = NO[l]; mao_em(l, Rm, Mw @ nl, polo)
    for l in ("Left", "Right"):
        lib["fechar_dedos"](l, bvh, par("FOLGA", 0.0035))
        P0, o = pts[l]
        lib["polegar"](l, bvh, par("FOLGA", 0.0025), oposto=(P0, NO[l][3]), faixa1=range(-40, 61, 20), faixa2=range(0, 61, 20), faixaz=range(-40, 41, 40))
    DED = {pb.name: tuple(pb.rotation_euler) for pb in G.pose.bones if pb.name[:-1].endswith(lib["DEDOS"]) and "Hand" in pb.name}
    pz["NO"] = NO; pz["DED"] = DED
    return pz

def gravar(nome):
    pz = POSE[nome]; e = pz["e"]
    old = bpy.data.actions.get("segurar_pipa_" + nome)
    if old: bpy.data.actions.remove(old)
    acao = bpy.data.actions.new("segurar_pipa_" + nome); acao.use_fake_user = True
    G.animation_data.use_nla = False; G.animation_data.action = acao
    oa = bpy.data.actions.get("segurar_pipa_" + nome + "_pipa")
    if oa: bpy.data.actions.remove(oa)
    if e.animation_data is None: e.animation_data_create()
    e.animation_data.use_nla = False
    e.animation_data.action = bpy.data.actions.new("segurar_pipa_" + nome + "_pipa"); e.animation_data.action.use_fake_user = True
    for f in range(CICLO + 1):
        Mw = pose_frame(nome, f)
        for l in ("Left", "Right"):
            Rm, nl, polo, y_t, phi = pz["NO"][l]
            mao_em(l, Rm, Mw @ nl, polo)
        for n, ang in pz["DED"].items():
            pb = G.pose.bones[n]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = ang
        upd()
        for pb in G.pose.bones:
            if pb.name.endswith("Bind") and not any(pb.name.endswith(t) for t in TWB): continue
            pb.keyframe_insert("location", frame=f)
            pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=f)
        e.keyframe_insert("location", frame=f); e.keyframe_insert("rotation_quaternion", frame=f); e.keyframe_insert("scale", frame=f)
    return acao

def conferir(nome):
    pz = POSE[nome]; c = pz["c"]; acao = bpy.data.actions["segurar_pipa_" + nome]
    G.animation_data.action = None
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd(); pior, fora = bio.conferir_acao(acao.name)
    G.animation_data.action = acao
    TOR = {}; mao = {"Left": [9, 0], "Right": [9, 0]}; ded = {}; mc = [9, 0]; cp = [9, 0]; rosto_max = 0
    for f in range(0, CICLO + 1, 6):
        sc.frame_set(f); upd()
        for l in ("Left", "Right"):
            for a, b in CADEIA[l]:
                v = abs(torcao(a, b)); k = b.replace(l, l[0] + "_"); TOR[k] = max(TOR.get(k, 0), round(v, 1))
        vw, pol = malha(); bvh = bvh_pipa(c)
        for l in ("Left", "Right"):
            for d in lib["DEDOS"] + ("palma",):
                idx = VPALMA[l] if d == "palma" else VDEDO[l][d]
                for i in idx:
                    r = bvh.find_nearest(vw[i], 0.06)
                    if r[0] is None: continue
                    # pipa fina (vela de 1 mm): "dentro" = encostando abaixo de 0,3 mm (atravessou a superfície)
                    dd = r[3] if r[3] > 0.0003 else -r[3]
                    k = f"{l[0]}_{d}"; ded[k] = min(ded.get(k, 9), dd); mao[l][0] = min(mao[l][0], dd); mao[l][1] += (dd < 0)
        rs, _ = rosto_e_corpo(pz, pz["e"].matrix_world); rosto_max = max(rosto_max, rs)
        tri = [p for p in pol if all(dono.get(x, "").startswith(CORPO_N) for x in p)]
        bt = BVHTree.FromPolygons(vw, tri)
        for i in VMEMBRO:
            r = bt.find_nearest(vw[i], 0.03)
            if r[0] is None: continue
            ins = dentro(bt, vw[i]); mc[0] = min(mc[0], -r[3] if ins else r[3]); mc[1] += ins
        for i, n in dono.items():
            if n.startswith(("LeftHand", "RightHand")): continue
            r = bvh.find_nearest(vw[i], 0.05)
            if r[0] is None: continue
            dd = r[3] if r[3] > 0.0003 else -r[3]; cp[0] = min(cp[0], dd); cp[1] += (dd < 0)
    mm = lambda x: round(x * 1000, 1) if x < 5 else ">30"
    return {"par": pz["par"], "dist_maos_m": round(pz["d"], 3), "giro_pipa": round(math.degrees(pz["th"]), 1), "escala": round(pz["S"], 3),
            "phi": {l: pz["NO"][l][4] for l in ("Left", "Right")},
            "bio": Biomecanica.resumo(pior, fora), "bracos": {k: v for k, v in sorted(pior.items()) if any(s in k for s in ("cotovelo", "punho", "ombro")) and "hiper" not in k},
            "torcao_max": max(TOR.values()), "mao_mm": {k: mm(v[0]) for k, v in mao.items()}, "mao_dentro": {k: v[1] for k, v in mao.items()},
            "dedos_mm": {k: mm(v) for k, v in sorted(ded.items())}, "membro_corpo": [mm(mc[0]), mc[1]], "corpo_pipa": [mm(cp[0]), cp[1]],
            "inclinacao": pz.get("pitch", 0), "descida": pz.get("drop", 0), "lado": pz.get("lat", 0), "afasta": pz.get("afasta"),
            "escolha_ok": pz.get("incl_ok") is not None, "pts_na_frente_do_rosto": rosto_max}

RES = {}
ARQ_RES = RAIZ + r"\tools\pedidos_2026-11-26b\t06_rolinhos\pipas\resultado_pipas.json"
PAR_MODELO = globals().get("PAR_MODELO", {})
PAR_BASE = dict(PAR)
for nome in globals().get("MODELOS", []):
    PAR.clear(); PAR.update(PAR_BASE); PAR.update(PAR_MODELO.get(nome, {}))
    try:
        montar(nome); gravar(nome); RES[nome] = conferir(nome)
    except Exception as ex:
        import traceback; RES[nome] = {"erro": traceback.format_exc()[-600:]}
    try: tudo = json.load(open(ARQ_RES, encoding="utf-8"))
    except Exception: tudo = {}
    tudo[nome] = RES[nome]; json.dump(tudo, open(ARQ_RES, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
result = RES
