# Morador (rig Genies dos moradores) CORRENDO com a PIPA NA MÃO DIREITA (11/11/2026, perseguição de pipas).
# Base: a corrida "cmu_correr" (a mesma corrida dos moradores/jogador, com o corpo andando para a frente: pé plantado parado
# no mundo), reamostrada a 120 q/s (24 q a 30 q/s = 0,8 s por passada dupla, 96 quadros).
# Por cima: braço DIREITO erguido à frente segurando a pipa (vareta vertical na mão fechada, pipa acima da cabeça, de lado
# para o vento e inclinada para trás pelo arrasto), preso ao peito (sobe e desce e gira com o tronco) com um atraso leve;
# braço esquerdo balança como na corrida (contrário à perna); tronco, quadril e cabeça vivos da própria corrida.
# Braço montado pelo solucionador SEM TORÇÃO dos moradores (lib_braco: cotovelo na dobradiça, giro do antebraço repartido nos
# ForeArmTwist1/2/3, punho limitado); dedos fecham na vareta até ENCOSTAR na pele (medido na malha), polegar por cima.
import bpy, math
from mathutils import Vector, Matrix, Quaternion
from mathutils.bvhtree import BVHTree
DIR = "D:/Pipa Verse/Pipa-Verse/tools/animacao/moradores/"
exec(compile(open(DIR + "lib_corpo.py", encoding="utf-8").read(), DIR + "lib_corpo.py", "exec"), globals())
exec(compile(open(DIR + "lib_braco.py", encoding="utf-8").read(), DIR + "lib_braco.py", "exec"), globals())
sc = bpy.context.scene
SRC = bpy.data.actions["cmu_correr"]
FPS = 120; FPS_SRC = 30; NSRC = 23; N = NSRC * FPS // FPS_SRC          # 92 quadros (o q23 da fonte = q0 + uma passada)
RAIO_V = 0.003                                                            # vareta de bambu 6 mm
PEGA_Z = globals().get("PEGA_Z_", 0.10)                                  # a mão segura a vareta a 10 cm da ponta de baixo
CORPO = bpy.data.objects["Default"]; ROSTO = bpy.data.objects.get("unified-face")
L_ = Vector((1, 0, 0)) if (PH("LeftUpLeg") - PH("RightUpLeg")).x > 0 else Vector((-1, 0, 0))   # esquerda do morador
FR = Vector((0, -1, 0)); UP = Vector((0, 0, 1))
DEDOS4 = ("Index", "Middle", "Ring", "Pinky")

# ---------------------------------------------------------------- pernas: corrida calculada (a fonte cmu tem pé que escorrega,
# tornozelo a 52° e coxas que se encostam — LEI do pé): pé plantado PARADO no mundo, girando na bola, tornozelo ≤ 18° p/ cima
# e ≤ 30° p/ baixo, calcanhar sobe no fim do apoio, chute do calcanhar e joelho à frente no balanço. Tronco, cabeça e braço
# esquerdo vêm da corrida cmu na MESMA fase (braço contrário à perna).
V_ = globals().get("VEL_", 3.0)                 # m/s (o jogo escala pelo passo do clipe)
TC = NSRC / FPS_SRC                              # 0,767 s por passada dupla (a mesma da fonte)
APO = globals().get("APOIO_", 0.28)             # fração de apoio de cada pé (há voo entre os passos)
CENTRO = {"Right": 0.09, "Left": 0.59}          # meio do apoio de cada pé (fase da fonte cmu)
LARG = 0.095                                     # meio passo lateral (pés não se cruzam: coxas sem encostar)
FRENTE_POUSO = globals().get("POUSO_", 0.27)    # o pé pousa 28 cm à frente do quadril
HZ = globals().get("HZ_", 0.705)
Z_BOLA = P("LeftToeBase").z - O.z          # bola do pé no repouso (pé chato no chão)
ZB_CORR = {}
ZCF = {}       # (pé, quadro) -> correção fina da altura pela malha (chão z = 0) em cada quadro de apoio
def fase_pe(l, ph):
    d = (ph - CENTRO[l] + 0.5) % 1.0 - 0.5          # −0,5..0,5 em volta do meio do apoio
    return d
def quadril(t):
    ph = (t / TC) % 1.0
    z = HZ + 0.024 * math.cos(4 * math.pi * (ph - CENTRO["Right"] - 0.25))     # alto nos voos, baixo no meio dos apoios
    lado = 0.010 * math.cos(2 * math.pi * (ph - CENTRO["Left"]))                  # bacia sobre o pé de apoio
    return O + F * (V_ * t) + U * (z - O.z) + L * lado
def bola_apoio(l, t_meio):
    """bola do pé no mundo durante o apoio que tem o meio em t_meio (fixa)"""
    h = quadril(t_meio - APO * TC / 2)
    lad = LARG if l == "Left" else -LARG
    return O + F * (V_ * (t_meio - APO * TC / 2) + FRENTE_POUSO + D_BOLA) + L * lad + U * (Z_BOLA + ZB_CORR.get(l, 0.0) + ZCF.get((l, round(_T_ATUAL[0] * FPS / FPS_SRC) % N), 0.0))
def perna_apoio(l, t, t_meio):
    b = bola_apoio(l, t_meio)
    s_ = ((t - t_meio) / (APO * TC)) + 0.5                       # 0 = pouso, 1 = saída
    p = globals().get("CALC_", 33.0) * G_ss((s_ - 0.45) / 0.55)          # pousa com o pé chato (meio do pé), apoia, ergue o calcanhar no fim
    return b, p
def G_ss(x): x = max(0.0, min(1.0, x)); return x * x * (3 - 2 * x)
def cat(pts, u):
    n = len(pts) - 1; x = min(n - 1e-6, max(0.0, u * n)); i = int(x); k = x - i
    p0, p1, p2, p3 = pts[max(0, i - 1)], pts[i], pts[i + 1], pts[min(n, i + 2)]
    return 0.5 * ((2 * p1) + (-p0 + p2) * k + (2 * p0 - 5 * p1 + 4 * p2 - p3) * k * k + (-p0 + 3 * p1 - 3 * p2 + p3) * k ** 3)
def montar_perna(l, t):
    ph = (t / TC) % 1.0; d = fase_pe(l, ph)
    polo_f = F * 0.6 + U * 0.1
    if abs(d) <= APO / 2:
        t_meio = t - d * TC
        b, p = perna_apoio(l, t, t_meio)
        for _ in range(12):
            alvo = tornozelo_pitch(b, p)
            ik2(l + "UpLeg", l + "Leg", l + "Foot", alvo, P(l + "Leg") + polo_f)
            Rf = Quaternion(EIXO, math.radians(-p)).to_matrix() @ RF[l]
            M = Rf.to_4x4(); M.translation = P(l + "Foot"); setW(l + "Foot", M @ Matrix.Diagonal(Wm(l + "Foot").to_scale().to_4d()))
            pl, _ = plantar(l)
            if pl >= -17.0 and (P(l + "Foot") - alvo).length < 0.003: break
            p += max(2.0, -17.0 - pl) if pl < -17.0 else 0.0
            if (P(l + "Foot") - alvo).length >= 0.003: p += 2.0              # não alcança: ergue o calcanhar
        dedos_pe(l, max(0.0, p))
        return True, p
    # balanço: do tornozelo da saída até o do pouso, relativo ao quadril, com chute do calcanhar e joelho à frente
    s_ = (abs(d) - APO / 2) / (1 - APO) if d > 0 else 1 - (abs(d) - APO / 2) / (1 - APO)
    t_saida = t - (d - APO / 2) * TC if d > 0 else t - (d + 1 - APO / 2) * TC
    t_pouso = t_saida + (1 - APO) * TC
    b0, p0 = perna_apoio(l, t_saida, t_saida - APO * TC / 2); a0 = tornozelo_pitch(b0, p0) - quadril(t_saida)
    b1, p1 = perna_apoio(l, t_pouso, t_pouso + APO * TC / 2); a1 = tornozelo_pitch(b1, p1) - quadril(t_pouso)
    lad = (LARG if l == "Left" else -LARG)
    pts = [a0, F * (-0.30) + U * (0.42 - HZ) + L * lad, F * 0.02 + U * (0.36 - HZ) + L * lad, F * 0.30 + U * (0.20 - HZ) + L * lad, a1]
    rel = cat(pts, s_)
    alvo = quadril(t) + rel
    ik2(l + "UpLeg", l + "Leg", l + "Foot", alvo, P(l + "Leg") + polo_f)
    pitch = p0 * (1 - G_ss(s_ / 0.35)) + (-6.0) * G_ss((s_ - 0.7) / 0.3) + 8.0 * math.sin(math.pi * min(1, s_ / 0.7)) ** 2
    Rf = Quaternion(EIXO, math.radians(-pitch)).to_matrix() @ RF[l]
    M = Rf.to_4x4(); M.translation = P(l + "Foot"); setW(l + "Foot", M @ Matrix.Diagonal(Wm(l + "Foot").to_scale().to_4d()))
    alinhar_pe(l); limitar_tornozelo(l, 30.0, 17.0)
    dedos_pe(l, 0.0)
    return False, pitch

def base(t_src):
    """pose da corrida no tempo t (quadros de 30 q/s): tronco/cabeça/braços da cmu na mesma fase, quadril e pernas calculados"""
    t = t_src / FPS_SRC
    G.animation_data.action = SRC
    tf = (t_src % NSRC); f = int(math.floor(tf)); sc.frame_set(f, subframe=tf - f); upd()
    M = {pb.name: pb.matrix.copy() for pb in PB}
    G.animation_data.action = None
    # quadril: giro da cmu, posição calculada (avanço V_, sobe-e-desce, bacia)
    Mh = M["Hips"].copy(); Mh.translation = G.matrix_world.inverted() @ quadril(t); M["Hips"] = Mh
    return M
def pernas(t_src):
    t = t_src / FPS_SRC; out = {}
    # braço esquerdo da corrida um pouco mais aberto (na fonte ele raspa a lateral do tronco no balanço)
    rotW("LeftArm", Quaternion(F, math.radians(globals().get("ABRE_BRACO_E_", 9.0))))
    for l in ("Left", "Right"):
        for b in ("UpLeg", "Leg", "Foot", "ToeBase"):
            pass
        out[l] = montar_perna(l, t)
    return out
ORDEM = [b.name for b in G.data.bones]           # pais antes dos filhos
def aplicar(M):
    for n in ORDEM: PB[n].matrix = M[n]
    upd()
    pernas(_T_ATUAL[0])
_T_ATUAL = [0.0]

# ---------------------------------------------------------------- dedos fechados na vareta (medido na pele)
def _vs():
    dg = bpy.context.evaluated_depsgraph_get(); ev = CORPO.evaluated_get(dg); me = ev.to_mesh(); W = CORPO.matrix_world
    vs = [W @ v.co for v in me.vertices]; ev.to_mesh_clear(); return vs
GRUPO_MAO = {}
for i, dn in enumerate(DONO):
    if dn.startswith("RightHand"): GRUPO_MAO.setdefault(dn.replace("Bind", ""), []).append(i)
def dist_eixo(p, c, a):
    v = p - c; return (v - a * v.dot(a)).length
EIXO_LOCAL = None      # (centro, direção) da vareta no espaço do osso RightHand (achado no punho fechado)
def eixo_vareta():
    Mh = Wa @ PB["RightHand"].matrix
    if EIXO_LOCAL is None:
        Rh = rot_w("RightHand"); m = MAO["Right"]
        return (PH("RightHandMiddle1") + PH("RightHandMiddle2")) / 2 + (Rh @ m["p"]).normalized() * 0.018, (Rh @ m["l"]).normalized()
    c, a = EIXO_LOCAL
    return Mh @ c, (Mh.to_3x3() @ a).normalized()
DOBRA = {"1": 1.0, "2": 1.2, "3": 0.75}
def _dedo(d, ang):
    for k in ("1", "2", "3"):
        pb = PB[f"RightHand{d}{k}"]; pb.rotation_mode = 'XYZ'
        fr = DOBRA[k] if d != "Thumb" else {"1": 0.0, "2": 0.7, "3": 0.8}[k]
        pb.rotation_euler = (math.radians(ang * fr), 0, 0)
def fechar_dedos():
    """1) punho fechado natural (dedos 80°/96°/60°); 2) o TÚNEL do punho (ponto mais longe da pele, no plano perpendicular
    ao eixo indicador->mindinho) é o eixo da vareta; 3) cada dedo abre/fecha até a pele ENCOSTAR na vareta (folga 0,5–1,5 mm)"""
    global EIXO_LOCAL
    for d in DEDOS4: _dedo(d, 80)
    upd()
    vs = _vs(); idx = [i for k, ii in GRUPO_MAO.items() for i in ii]
    pts = [vs[i] for i in idx]; bvh = BVHTree.FromPolygons(vs, [list(p.vertices) for p in CORPO.data.polygons if all(DONO[i].startswith("RightHand") for i in p.vertices)])
    Rh = rot_w("RightHand"); m = MAO["Right"]
    a = (Rh @ m["l"]).normalized(); pa = (Rh @ m["p"]).normalized(); e = (Rh @ m["e"]).normalized()
    # vareta encostada na PALMA, na altura das juntas da base dos dedos (como se segura um cabo): sai da palma só o
    # necessário para nenhum ponto da palma entrar nela
    palma = [vs[i] for i in GRUPO_MAO.get("RightHand", [])]
    a = (PH("RightHandPinky1") - PH("RightHandIndex1")).normalized()        # a vareta segue a linha dos nós dos dedos
    pa = (pa - a * pa.dot(a)).normalized(); e = a.cross(pa).normalized() if a.cross(pa).dot(e) > 0 else -a.cross(pa).normalized()
    c = (PH("RightHandIndex1") + PH("RightHandPinky1")) / 2 - e * globals().get("RECUO_", 0.006)
    for k_ in range(0, 80):
        cc = c + pa * (k_ * 0.0005)
        dm = min(dist_eixo(p, cc, a) for p in palma if abs((p - cc).dot(a)) < 0.05) if palma else 1
        if dm >= RAIO_V + 0.0015: c = cc; break
    melhor = (dm, c)
    Mh = Wa @ PB["RightHand"].matrix; Mi = Mh.inverted()
    EIXO_LOCAL = (Mi @ c, (Mi.to_3x3() @ a).normalized())
    res = {"tunel_raio_mm": round(melhor[0] * 1000, 1)}
    for d in DEDOS4:
        idd = [i for k in ("1", "2", "3") for i in GRUPO_MAO.get(f"RightHand{d}{k}", [])]
        escolhido = None
        for ang in range(0, 131, 2):
            _dedo(d, ang); upd(); vs = _vs(); c, a = eixo_vareta()
            dmin = min(dist_eixo(vs[i], c, a) for i in idd) - RAIO_V
            if dmin < 0.0009: break                                         # encostou (sem entrar)
            escolhido = (ang, dmin)
        if escolhido is None: escolhido = (0, dmin)
        if d == "Pinky" and escolhido[0] < 60:
            # o mindinho encosta na vareta já na base: fecha junto com o anelar sem entrar nela (mede só a 2ª/3ª falange)
            idp = [i for k in ("2", "3") for i in GRUPO_MAO.get(f"RightHandPinky{k}", [])]
            for ang in range(int(res["Ring"][0]), 30, -2):
                _dedo(d, ang); upd(); vs = _vs(); c, a = eixo_vareta()
                dmin = min(dist_eixo(vs[i], c, a) for i in idp) - RAIO_V
                todos = min(dist_eixo(vs[i], c, a) for i in idd) - RAIO_V
                if dmin >= 0.0009 and todos >= 0.0: escolhido = (ang, min(dmin, todos)); break
        _dedo(d, escolhido[0]); upd()
        res[d] = (escolhido[0], round(escolhido[1] * 1000, 1))
    # polegar fecha por cima: base (Thumb1) gira em X/Z e as pontas (2,3) dobram; fica a pose mais perto da vareta
    # sem entrar nela nem no indicador
    t1, t2, t3 = (PB[f"RightHandThumb{k}"] for k in "123")
    for pb in (t1, t2, t3): pb.rotation_mode = 'XYZ'; pb.rotation_euler = (0, 0, 0)
    idt = [i for k in ("2", "3") for i in GRUPO_MAO.get(f"RightHandThumb{k}", [])]
    idx_i = [i for k in ("1", "2", "3") for i in GRUPO_MAO.get(f"RightHandIndex{k}", [])]
    melhor = None
    for ax in range(-40, 41, 10):
        for az in range(-40, 41, 10):
            for a2 in range(0, 61, 15):
                t1.rotation_euler = (math.radians(ax), 0, math.radians(az)); t2.rotation_euler = (math.radians(a2), 0, 0); t3.rotation_euler = (math.radians(a2 * 0.8), 0, 0)
                upd(); vs = _vs(); c, a = eixo_vareta()
                dv = min(dist_eixo(vs[i], c, a) for i in idt) - RAIO_V
                if dv < 0.0010: continue
                di = min((vs[i] - vs[j]).length for i in idt[::3] for j in idx_i[::3])
                if di < 0.002: continue
                nota = dv
                if melhor is None or nota < melhor[0]: melhor = (nota, ax, az, a2)
    if melhor:
        _, ax, az, a2 = melhor
        t1.rotation_euler = (math.radians(ax), 0, math.radians(az)); t2.rotation_euler = (math.radians(a2), 0, 0); t3.rotation_euler = (math.radians(a2 * 0.8), 0, 0); upd()
        res["Thumb"] = (ax, az, a2, round(melhor[0] * 1000, 1))
    return res


# ---------------------------------------------------------------- PINÇA: a pipa é segurada pela ponta de baixo entre o POLEGAR
# (na frente da vela) e a lateral do INDICADOR (atrás da vareta), como quem segura um papel; os outros dedos fecham soltos.
# (no punho fechado a vela teria de atravessar os dedos — proibido). Vela fina: medida pela pele da mão em coordenadas da
# pipa (dentro do contorno do losango e da espessura = entrou).
ESP = (-0.0015, 0.0035)          # espessura da pipa perto da vareta (y local: vela na frente, vareta atrás)
def meia_largura(z): return max(0.0, min(0.26, 0.26 * z / 0.40)) if z < 0.40 else max(0.0, 0.26 * (0.62 - z) / 0.22)
def pinca_medir(Mk, vs, ids):
    """(penetração máx mm, folga mín de frente mm, folga mín de trás mm) dos vértices ids contra a pipa de matriz Mk"""
    Mi = Mk.inverted(); pen = 0.0; fr = 9.0; tr = 9.0
    for i in ids:
        p = Mi @ vs[i]
        if not (0.0 <= p.z <= 0.12 and abs(p.x) <= meia_largura(p.z) + 0.001): continue
        if ESP[0] <= p.y <= ESP[1]: pen = max(pen, min(p.y - ESP[0], ESP[1] - p.y))
        elif p.y > ESP[1]: tr = min(tr, p.y - ESP[1])
        else: fr = min(fr, ESP[0] - p.y)
    return pen * 1000, fr * 1000, tr * 1000
def pinca():
    """dedos soltos fechados, polegar na lateral do indicador; acha a pipa (matriz no mundo) e o polegar que ENCOSTA nela"""
    for d, ang in (("Index", 52), ("Middle", 72), ("Ring", 84), ("Pinky", 90)): _dedo(d, ang)
    upd()
    Rh = rot_w("RightHand"); m = MAO["Right"]
    a = (PH("RightHandPinky1") - PH("RightHandIndex1")).normalized()      # para o lado do mindinho
    n = -a                                                                  # normal da pipa: do indicador para o polegar
    e = (PH("RightHandMiddle1") - PH("RightHand")).normalized()
    s_ = (UP - n * UP.dot(n)).normalized()                                  # a vareta sobe
    Q = (PH("RightHandIndex2") + PH("RightHandIndex3")) / 2
    vs = _vs()
    idx_ind = [i for k in ("1", "2", "3") for i in GRUPO_MAO.get(f"RightHandIndex{k}", [])]
    idx_pol = [i for k in ("2", "3") for i in GRUPO_MAO.get(f"RightHandThumb{k}", [])]
    todos = [i for ii in GRUPO_MAO.values() for i in ii]
    def matriz(off_n, off_s, off_e):
        x = n.cross(s_).normalized()
        R = Matrix((x, n, s_)).transposed(); M = R.to_4x4()
        M.translation = Q + n * off_n - s_ * off_s + e * off_e
        return M
    # 1) vela encostada na lateral do indicador (atrás), sem entrar em nenhum dedo
    melhor = None; diag = []
    for off_e in (-0.016, -0.010, -0.004, 0.002, 0.008):
        for off_s in (0.02, 0.03, 0.04):
            ant = None
            for k in range(0, 100):
                M = matriz(-0.02 + k * 0.0005, off_s, off_e)
                pen, fr, tr = pinca_medir(M, vs, todos)
                if pen == 0 and ant is not None and ant > 0:          # acabou de sair de dentro: encostado no indicador
                    if fr < 3 and (melhor is None or fr < melhor[0]): melhor = (fr, M)
                    break
                ant = pen
            diag.append((off_e, off_s, round(ant or 0, 2)))
    if melhor is None: raise RuntimeError("pinça sem posição: %s" % diag[:6])
    Mk = melhor[1]
    # 2) polegar: base (X/Z) e pontas dobram até a polpa ENCOSTAR na frente da vela (≤ 1,5 mm, sem entrar)
    t1, t2, t3 = (PB[f"RightHandThumb{k}"] for k in "123")
    for pb in (t1, t2, t3): pb.rotation_mode = 'XYZ'
    mel = None
    for ax in range(-40, 41, 5):
        for az in range(-30, 51, 5):
            for a2 in range(0, 61, 10):
                t1.rotation_euler = (math.radians(ax), 0, math.radians(az)); t2.rotation_euler = (math.radians(a2), 0, 0); t3.rotation_euler = (math.radians(a2 * 0.7), 0, 0)
                upd(); vs = _vs()
                pen, fr, tr = pinca_medir(Mk, vs, idx_pol)
                if pen > 0 or tr > 8: continue
                pen2 = pinca_medir(Mk, vs, todos)[0]
                if pen2 > 0: continue
                if mel is None or tr < mel[0]: mel = (tr, ax, az, a2)
    if mel:
        _, ax, az, a2 = mel
        t1.rotation_euler = (math.radians(ax), 0, math.radians(az)); t2.rotation_euler = (math.radians(a2), 0, 0); t3.rotation_euler = (math.radians(a2 * 0.7), 0, 0); upd()
    vs = _vs(); pen, fr, tr = pinca_medir(Mk, vs, todos)
    Mh = Wa @ PB["RightHand"].matrix
    return Mh.inverted() @ Mk, {"polegar": mel[1:] if mel else None, "polegar_pipa_mm": round(tr, 2), "indicador_pipa_mm": round(fr, 2), "penetracao_mm": round(pen, 2)}

# ---------------------------------------------------------------- pose do braço direito (pipa erguida à frente)
ALVO = globals().get("ALVO_", (0.24, -0.30, 0.20))
INCL_FORA = globals().get("INCL_FORA_", 18.0); INCL_TRAS = globals().get("INCL_TRAS_", 12.0)      # punho: à frente, para a direita e acima do ombro (no ref. do peito)
def peito():
    Mc = Wa @ PB["Spine2"].matrix; return Mc
PEITO0 = None
def braco_direito(t):
    """punho preso ao peito (sobe/desce/gira com ele), com um vaivém leve atrasado; antebraço quase vertical"""
    Mc = peito(); R = (Mc.to_3x3() @ PEITO0.to_3x3().inverted()).normalized()
    om = PH("RightArm")
    fw, lat, up = ALVO
    bal = 0.012 * math.sin(2 * math.pi * (t / NSRC) * 2 - 0.9)        # o punho atrasa meio passo no sobe-e-desce
    alvo = om + R @ (FR * fw - L_ * abs(lat) + UP * (up + bal))
    polo = om + R @ (-L_ * 0.35 - UP * 0.25 + FR * 0.05)                # cotovelo para fora e para baixo
    braco_ik("Right", alvo, polo)
    # mão em pinça lateral: dedos para a frente, palma virada para baixo e para dentro (antebraço pronado ~60°), polegar
    # por cima da lateral do indicador; a pipa sobe em pé entre o polegar e o indicador
    e0 = (R @ (FR + UP * 0.15 + L_ * 0.15)).normalized()
    pa = (R @ (-UP * 0.8 + L_ * 0.6)).normalized(); pa = (pa - e0 * pa.dot(e0)).normalized()
    mao_orientar("Right", e0, pa)

# ---------------------------------------------------------------- pipa na mão
PIPA_NA_MAO = None
def pipa_mao():
    """referencial da pipa preso à mão: vareta (Z da pipa) no eixo da vareta, ponta de baixo PEGA_Z abaixo do centro da
    mão; a vela de lado para o vento (plano com a frente), com a ponta de cima para trás pelo arrasto"""
    c, a = eixo_vareta()
    up = -a if (-a).z > 0 else a                           # sobe
    ex = FR - up * FR.dot(up); ex.normalize()               # largura da pipa no sentido da corrida (de lado para o vento)
    ey = up.cross(ex).normalized()
    R = Matrix((ex, ey, up)).transposed(); M = R.to_4x4(); M.translation = c - up * PEGA_Z
    Mh = Wa @ PB["RightHand"].matrix
    return Mh.inverted() @ M
def por_pipa(ob):
    ob.matrix_world = (Wa @ PB["RightHand"].matrix) @ PIPA_NA_MAO

def gerar(nome="morador_correr_pipa"):
    global PEITO0, PIPA_NA_MAO
    # repouso -> peito de referência
    G.animation_data.action = None
    for pb in PB: pb.matrix_basis.identity()
    upd(); PEITO0 = peito().copy()
    # 0) altura do pé: no meio do apoio de cada pé a MALHA do pé encosta no chão (z = 0); quadros de apoio inteiros conferidos
    PE_V = {l: [i for i, dn in enumerate(DONO) if dn.startswith((l + "Foot", l + "ToeBase"))] for l in ("Left", "Right")}
    for it in range(2):
        for l in ("Left", "Right"):
            zs = []
            for k in range(-2, 3):
                t_ = (CENTRO[l] * TC) + k * (APO * TC / 8)
                _T_ATUAL[0] = t_ * FPS_SRC; aplicar(base(t_ * FPS_SRC)); vs = _vs(); zs.append(min(vs[i].z for i in PE_V[l]))
            ZB_CORR[l] = ZB_CORR.get(l, 0.0) - sorted(zs)[len(zs) // 2]
    # 0b) cada quadro de apoio: a malha do pé encosta no chão (z = 0, ±1 mm)
    for it in range(4):
        for f in range(N):
            for l in ("Left", "Right"):
                if not apoio(l, f): continue
                t_ = f * FPS_SRC / FPS; _T_ATUAL[0] = t_; aplicar(base(t_)); vs = _vs()
                ZCF[(l, f)] = ZCF.get((l, f), 0.0) - min(vs[i].z for i in PE_V[l])
    # 1) pega: pose do 1º quadro, braço na pose; fecha os dedos na vareta (fica igual em todos os quadros)
    _T_ATUAL[0] = 0.0; aplicar(base(0.0)); braco_direito(0.0)
    PIPA_NA_MAO, dedos = pinca()
    DED = {f"RightHand{d}{k}": PB[f"RightHand{d}{k}"].rotation_euler.copy() for d in DEDOS4 + ("Thumb",) for k in "123"}
    ob = bpy.data.objects.get("Pipa_mao_morador")
    if ob is None:
        ob = bpy.data.objects.new("Pipa_mao_morador", bpy.data.objects["Pipa_modelo"].data); bpy.data.collections["Morador"].objects.link(ob)
    ob.rotation_mode = 'QUATERNION'; ob.animation_data_clear(); ob.hide_viewport = False
    ac = bpy.data.actions.get(nome)
    if ac: bpy.data.actions.remove(ac)
    ac = bpy.data.actions.new(nome); G.animation_data_create()
    for f in range(N + 1):
        t = f * FPS_SRC / FPS                 # q92 = q23 da fonte: mesma pose do q0 + o avanço de uma passada (raiz anda)
        _T_ATUAL[0] = t
        M = base(t)
        aplicar(M)
        braco_direito(t)
        for n, e in DED.items(): PB[n].rotation_mode = 'XYZ'; PB[n].rotation_euler = e
        upd()
        G.animation_data.action = ac
        for pb in PB:
            pb.keyframe_insert("location", frame=f); pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=f)
        G.animation_data.action = None
        por_pipa(ob); ob.keyframe_insert("location", frame=f); ob.keyframe_insert("rotation_quaternion", frame=f)
    G.animation_data.action = ac
    ac.use_fake_user = True; ac.use_frame_range = True; ac.frame_start = 0; ac.frame_end = N - 1; ac.use_cyclic = True
    oa = ob.animation_data.action; oa.name = nome + "_pipa"; oa.use_fake_user = True
    oa.use_frame_range = True; oa.frame_start = 0; oa.frame_end = N - 1
    return {"acao": nome, "quadros": N, "fps": FPS, "dedos(ang, folga_mm)": dedos, "velocidade_ms": V_, "passada_m": round(V_ * TC, 3),
            "apoio_ms": round(APO * TC * 1000), "zb_corr_mm": {k: round(v * 1000, 1) for k, v in ZB_CORR.items()}}
def apoio(l, f):
    t = f / FPS; ph = (t / TC) % 1.0
    return abs(fase_pe(l, ph)) <= APO / 2
