# ================================================================ BASQUETE — movimentos por ângulos (design/research/biomecanica_basquete.md)
# Cabeçalho = tools/animacao/futebol/futebol2.py (pelve a partir da perna de apoio, pernas por FK, braços por FK, tronco, olhar).
# Mãos NA BOLA por IK + medição da pele (≤ 5 mm, nunca dentro). ACOES (global) = lista de movimentos; fotos por fase.
ACOES = globals().get("ACOES", ["bq_drible_parado"])
PASTA = r"D:\Pipa Verse\Pipa-Verse\tools\animacao\basquete\fotos"; os.makedirs(PASTA, exist_ok=True)
Wi = W.inverted(); G = 9.81; FPS = 30
R_B = 0.12 * ESC; ARO_Z = 3.05 * ESC; ARO_FWD = 4.2 * ESC; ARO_R = 0.225 * ESC
OMB = PH('RightArm').z - CHAO; PEITO = PH('Spine2').z - CHAO; LBR = (PH('RightForeArm') - PH('RightArm')).length + (PH('RightHand') - PH('RightForeArm')).length
MAO = {}
for l, s_ in (('Right', 1.0), ('Left', -1.0)):
    e = (PH(l + 'HandMiddle1') - PH(l + 'Hand')).normalized(); lg = PH(l + 'HandIndex1') - PH(l + 'HandPinky1')
    pa = (-e.cross(lg) * s_).normalized(); lg = (lg - e * lg.dot(e) - pa * lg.dot(pa)).normalized()
    Rm = (W @ P[l + 'Hand'].matrix).to_3x3().normalized().inverted()
    MAO[l] = dict(e=Rm @ e, l=Rm @ lg, p=Rm @ pa, sinal=1.0 if (pa.cross(e)).dot(lg) > 0 else -1.0)
GRP = {gr.index: gr.name for gr in CORPO.vertex_groups}
DONO = [GRP[max(v.groups, key=lambda x: x.weight).group] if v.groups else '' for v in CORPO.data.vertices]
VMAO = {l: [i for i, dn in enumerate(DONO) if dn.startswith(l + 'Hand')] for l in ('Right', 'Left')}
print(f"bola Ø{2*R_B*100:.1f} cm | aro {ARO_Z:.2f} m a {ARO_FWD:.2f} m | ombro {OMB:.3f} peito {PEITO:.3f} braço {LBR:.3f}")


def lim_ang(v, ref, graus):
    v = v.normalized(); ref = ref.normalized(); a = v.angle(ref)
    if a <= rad(graus): return v
    ex = ref.cross(v)
    return ref if ex.length < 1e-6 else Quaternion(ex.normalized(), rad(graus)) @ ref


def orientar_mao(l, eixo_n, palma_n):
    fa = (PH(l + 'Hand') - PH(l + 'ForeArm')).normalized()
    e = lim_ang(eixo_n, fa, 60); pa = (palma_n - e * palma_n.dot(e)).normalized(); lg = pa.cross(e).normalized() * MAO[l]['sinal']
    m = MAO[l]; Rn = Matrix((e, lg, pa)).transposed() @ Matrix((m['e'], m['l'], m['p'])).transposed().inverted()
    mm = P[l + 'Hand'].matrix.copy(); r = Rn.to_4x4(); r.translation = (W @ mm).translation; P[l + 'Hand'].matrix = Wi @ r; upd()


def palma_atual(l):
    e = (PH(l + 'HandMiddle1') - PH(l + 'Hand')).normalized(); lg = PH(l + 'HandIndex1') - PH(l + 'HandPinky1')
    return (-e.cross(lg) * (1 if l == 'Right' else -1)).normalized()


def dedos(l, pa, a1, a2, a3, polegar=(0, 0)):
    for d in ('Index', 'Middle', 'Ring', 'Pinky'):
        for k, a in zip((1, 2, 3), (a1, a2, a3)):
            n = f'{l}Hand{d}{k}'; dd = (PT(n) - PH(n)).normalized(); ax = dd.cross(pa)
            if ax.length > 1e-4: girar_em(P[n], ax, rad(a))
    if polegar[0]: girar_em(P[l + 'HandThumb1'], pa, rad(-polegar[0] * MAO[l]['sinal']))
    for k in (2, 3):
        n = f'{l}HandThumb{k}'; dd = (PT(n) - PH(n)).normalized(); ax = dd.cross(pa)
        if ax.length > 1e-4 and polegar[1]: girar_em(P[n], ax, rad(polegar[1]))


def mao_na_bola(l, centro, n, dedos_dir, aj=0.0):
    """Palma na superfície da bola (n = do centro da bola para a palma); cotovelo para fora/trás; dedos abraçam a esfera."""
    n = n.normalized(); e = (dedos_dir - n * dedos_dir.dot(n)).normalized(); pa = -n
    pc = centro + n * (R_B + 0.004 + aj); punho = pc - e * 0.05 * ESC / 0.76 - pa * 0.012
    fora = RIGHT if l == 'Right' else -RIGHT
    err = ik2(l + 'Arm', l + 'ForeArm', l + 'Hand', punho, PH(l + 'Arm') - FWD * 0.25 + fora * 0.45 - UP * 0.15)
    orientar_mao(l, e, pa); dedos(l, palma_atual(l), 14, 16, 8, polegar=(22, 10))
    return err


def contato_mao(l, centro):
    dg = bpy.context.evaluated_depsgraph_get(); me = CORPO.evaluated_get(dg).to_mesh(); Mc = CORPO.matrix_world
    dmin = min((Mc @ me.vertices[i].co - centro).length for i in VMAO[l]) - R_B
    CORPO.evaluated_get(dg).to_mesh_clear(); return dmin


def mao_bola_contato(l, centro, n, dedos_dir, toca, cont):
    aj = 0.0; e_ik = mao_na_bola(l, centro, n, dedos_dir, aj)
    if toca:
        for _ in range(5):
            c = contato_mao(l, centro)
            if -0.0005 <= c <= 0.006 or (c > 0.006 and e_ik > 0.004): break
            aj += 0.002 - c; e_ik = mao_na_bola(l, centro, n, dedos_dir, aj)
        cont[l] = c


def braco_livre(l, flex, abd, cot, dedos_dir=None, palma=None, curl=(10, 12, 6)):
    braco_fk(l, flex, abd, cot)
    if dedos_dir is not None: orientar_mao(l, dedos_dir, palma if palma is not None else -(RIGHT if l == 'Right' else -RIGHT))
    dedos(l, palma_atual(l), *curl)


def pelve_livre(jq_pos, yaw, tilt, plat): pelve(jq_pos, 'Left', yaw, tilt, plat)


def voo(p0, alvo, T, t):
    d = alvo - p0; vxy = Vector((d.x, d.y, 0)) / T; vz = d.z / T + G * T / 2
    return p0 + vxy * t + UP * (vz * t - G * t * t / 2)


def objetos():
    ob = bpy.data.objects.get('BolaBasquete')
    if ob is None:
        me = bpy.data.meshes.new('BolaBasquete'); bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=24, v_segments=16, radius=1.0); bm.to_mesh(me); bm.free()
        ob = bpy.data.objects.new('BolaBasquete', me); sc.collection.objects.link(ob)
        mat = bpy.data.materials.new('Bola_laranja'); mat.diffuse_color = (0.85, 0.40, 0.12, 1); me.materials.append(mat)
    ob.hide_set(False); ob.hide_viewport = False; ob.scale = (R_B,) * 3; ob.rotation_mode = 'QUATERNION'
    if ob.animation_data: ob.animation_data_clear()
    b2 = bpy.data.objects.get('Bola')
    if b2: b2.hide_set(True)
    if bpy.data.objects.get('Tabela') is None:
        me = bpy.data.meshes.new('Tabela'); bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0); bm.to_mesh(me); bm.free()
        tb = bpy.data.objects.new('Tabela', me); sc.collection.objects.link(tb)
        tb.rotation_mode = 'QUATERNION'; tb.rotation_quaternion = FWD.to_track_quat('Y', 'Z')
        tb.scale = (1.80 * ESC, 0.03, 1.05 * ESC); tb.location = ORIG + FWD * (ARO_FWD + 0.375 * ESC) + UP * ((2.90 + 0.525) * ESC)
        me3 = bpy.data.meshes.new('Aro'); bm = bmesh.new(); anel = []
        for i in range(32):
            a = 2 * math.pi * i / 32; c = Vector((math.cos(a), math.sin(a), 0)); ring = []
            for j in range(8):
                b = 2 * math.pi * j / 8; ring.append(bm.verts.new(c + c * (0.035 * math.cos(b)) + Vector((0, 0, 0.035 * math.sin(b)))))
            anel.append(ring)
        for i in range(32):
            for j in range(8): bm.faces.new((anel[i][j], anel[(i + 1) % 32][j], anel[(i + 1) % 32][(j + 1) % 8], anel[i][(j + 1) % 8]))
        bm.to_mesh(me3); bm.free()
        aro = bpy.data.objects.new('Aro', me3); sc.collection.objects.link(aro); aro.scale = (ARO_R,) * 3; aro.location = ORIG + FWD * ARO_FWD + UP * ARO_Z
        for o, cor in ((tb, (0.9, 0.9, 0.9, 1)), (aro, (0.9, 0.3, 0.1, 1))):
            m = bpy.data.materials.new(o.name + '_mat'); m.diffuse_color = cor; o.data.materials.append(m)
    return ob


# ---------------------------------------------------------------- drible: física da bola (alturas em % da estatura, hábeis)
H_PEGA = 0.43 * ALTURA; H_SOLTA = 0.35 * ALTURA


def bola_drible(u):
    """Batida de 18 q (0,6 s): pega em u=0, acompanha 4 cm, empurra até u=0,39 (−1,75 m/s), cai, quica (e=0,8), sobe. → (z, toca)"""
    T = 0.6; t = u * T
    if u < 0.12: return H_PEGA + 0.04 * ESC * ss(u / 0.12), True
    if u < 0.39:
        sg = (u - 0.12) / 0.27; return (H_PEGA + 0.04 * ESC) + (H_SOLTA - H_PEGA - 0.04 * ESC) * (ss(sg) * 0.6 + sg * 0.4), True
    t2 = t - 0.39 * T; v0 = 1.75; z = H_SOLTA - v0 * t2 - 0.5 * G * t2 * t2
    if z > R_B: return z, False
    tq = (-v0 + math.sqrt(v0 * v0 + 2 * G * (H_SOLTA - R_B))) / G; vq = 0.8 * (v0 + G * tq); t3 = t2 - tq
    return min(R_B + vq * t3 - 0.5 * G * t3 * t3, H_PEGA), False


def mao_espera(u):
    prog = (u - 0.39) / 0.61
    return H_SOLTA + ((H_PEGA - H_SOLTA) * ss((prog - 0.45) / 0.55) if prog > 0.45 else -0.03 * math.sin(math.pi * max(0.0, prog) / 0.45))


def pos_abs(fwd, lat, alt): return ORIG + FWD * (fwd * ESC) + RIGHT * (lat * ESC) + UP * alt     # fwd/lat em metros de adulto, alt absoluto


# ================================================================ 1) DRIBLE PARADO (laço 36 q = 2 batidas; joelhos 42°, tronco 18°)
def pose_drible_parado(f, N):
    zerar(); t = f / N; sw = math.sin(2 * math.pi * t); u = (f % (N / 2)) / (N / 2)
    tL = mundo(0.03, -0.17, 0.0) + UP * ANK0['Left']; tR = mundo(0.0, 0.17, 0.0) + UP * ANK0['Right']
    jq = quadril_de_apoio('Left', tL, 42 + 3 * math.cos(4 * math.pi * t), hips_xy=mundo(-0.06, 0.03 * sw, 0.0))
    pelve(jq, 'Left', -8 + 3 * sw, 8, 2.5 * sw)
    tronco(18 + 1.5 * math.sin(4 * math.pi * t + 1), 2 * sw, 4 * sw)
    e = max(pe_apoio('Left', tL - UP * ANK0['Left'], 4 * max(0.0, sw)), pe_apoio('Right', tR - UP * ANK0['Right'], 4 * max(0.0, -sw)))
    braco_livre('Left', 35, 28, 70, dedos_dir=FWD + UP * 0.2, palma=-RIGHT * 0.6 + FWD * 0.4)
    zb, toca = bola_drible(u); bola = pos_abs(0.16, 0.30, zb)
    cont = {}; nR = (UP * 0.92 - FWD * 0.35).normalized()
    mao_bola_contato('Right', bola if toca else pos_abs(0.16, 0.30, mao_espera(u)), nR, FWD + RIGHT * 0.15, toca, cont)
    olhar(FWD + UP * 0.05 + RIGHT * 0.2 * sw); return e, bola, cont


# ================================================================ 2) DRIBLE ANDANDO (laço 36 q = 2 passos no lugar, 1 batida por passo)
def pose_drible_andando(f, N):
    zarar = zerar(); fm = f % N; t = f / N; half = N // 2
    def apoio_fwd(fa, f0, f1): return 0.22 - 0.46 * (((fa - f0) % N) / (f1 - f0))
    estE = fm <= half + 1; sway = 0.02 * math.cos(2 * math.pi * (f - half / 2 - 1) / N)
    if estE:
        tE = mundo(apoio_fwd(fm, 0, half + 1), -0.12, 0.0) + UP * ANK0['Left']; u = fm / (half + 1.0)
        joelho = 26 + 10 * math.sin(math.pi * u) ** 2 + 4 * ss((u - 0.75) / 0.25)
        jq = quadril_de_apoio('Left', tE, joelho, hips_xy=mundo(-0.04, sway, 0.0)); L = 'Left'
    else:
        tD = mundo(apoio_fwd(fm, half, N + 2), 0.12, 0.0) + UP * ANK0['Right']; u = ((fm - half) % N) / (half + 2.0)
        joelho = 26 + 10 * math.sin(math.pi * u) ** 2 + 4 * ss((u - 0.75) / 0.25)
        jq = quadril_de_apoio('Right', tD, joelho, hips_xy=mundo(-0.04, sway, 0.0)); L = 'Right'
    yaw = -8 + 5 * math.cos(2 * math.pi * (f - 2) / N)
    pelve(jq, L, yaw, 8, 2 * math.cos(2 * math.pi * (f - half / 2 - 1) / N))
    tronco(14, -1.5 * math.cos(2 * math.pi * (f - half / 2 - 1) / N), -0.6 * yaw)
    def balanco(l, fi, fl):
        u2 = ((fm - fi) % N) / float(fl - fi)
        hip = cr([(0, -12), (0.25, 2), (0.6, 22), (0.85, 26), (1.0, 22)], u2); knee = cr([(0, 20), (0.3, 58), (0.6, 40), (0.85, 12), (1.0, 8)], u2)
        ank = cr([(0, 12), (0.3, 4), (0.6, -4), (1.0, 0)], u2); perna_fk(l, hip, cr([(0, 4), (0.5, 8), (1.0, 5)], u2), 4, knee, ank)
        pousar(l, mundo(0.22, 0.12 if l == 'Right' else -0.12, 0.0) + UP * ANK0[l], ss((u2 - 0.7) / 0.3))
    if estE: e = pe_apoio('Left', tE - UP * ANK0['Left'], 14 * ss((u - 0.8) / 0.2)); balanco('Right', 2, half + 2)
    else: e = pe_apoio('Right', tD - UP * ANK0['Right'], 14 * ss((u - 0.8) / 0.2)); balanco('Left', half + 2, N + 2)
    braco_livre('Left', 30 + 8 * math.cos(2 * math.pi * (f - 2) / N), 26, 60, dedos_dir=FWD + UP * 0.2, palma=-RIGHT * 0.6 + FWD * 0.4)
    uu = ((f % half) / half + 0.25) % 1.0; zb, toca = bola_drible(uu); bola = pos_abs(0.22, 0.30, zb)
    cont = {}; nR = (UP * 0.88 - FWD * 0.45).normalized()
    mao_bola_contato('Right', bola if toca else pos_abs(0.22, 0.30, mao_espera(uu)), nR, FWD + RIGHT * 0.15, toca, cont)
    olhar(FWD + UP * 0.05); return e, bola, cont


# ================================================================ 3) ARREMESSO (48 q): prep 0,30 s (joelho 65°, quadril atrás), propulsão 0,20 s,
# ar q16–27 (25 cm), soltura q23 logo após o pico (cotovelo ~164°, punho 60° flexão), pouso amortecido (joelho 40°)
def pose_arremesso(f, N):
    zerar(); k = lambda ks, i=1: cr(ks, f, i); SOLTA = 23; SALTO = 0.25 * ESC
    tL = mundo(-0.02, -0.14, 0.0) + UP * ANK0['Left']; tR = mundo(0.02, 0.14, 0.0) + UP * ANK0['Right']
    JOE = [(0, 18), (9, 65), (13, 30), (15, 6), (28, 6), (31, 40), (38, 26), (47, 18)]
    HX = [(0, -0.02), (9, -0.12), (13, -0.04), (15, 0.0), (28, 0.0), (31, -0.05), (47, -0.02)]
    calc = cr([(0, 0), (11, 0), (14, 18), (15, 28), (28, 20), (30, 0), (47, 0)], f)
    no_ar = 16 <= f <= 27
    if not no_ar:
        jq = quadril_de_apoio('Left', tL, k(JOE), hips_xy=mundo(k(HX), 0.0, 0.0))
        pelve(jq, 'Left', k([(0, 12), (15, 8), (SOLTA, 3), (47, 3)]), k([(0, 8), (9, 12), (15, 4), (28, 4), (31, 8), (47, 8)]), 0.0)
    else:
        tt = (f - 15) / FPS; h = 2.2 * tt - 0.5 * G * tt * tt            # v0 = 2,2 m/s → 25 cm no pico (q22,5)
        jq0 = quadril_de_apoio('Left', tL, 6, hips_xy=mundo(0.0, 0.0, 0.0)); pelve_livre(jq0 + UP * max(0.0, h), 5, 4, 0.0)
    tronco(k([(0, 8), (9, 10), (15, 3), (21, 2), (28, 2), (31, 6), (47, 6)]), 0.0, k([(0, -6), (15, -4), (SOLTA, -1), (47, -1)]))
    if no_ar:
        for l in ('Right', 'Left'): perna_fk(l, 8, 3, 0, 14, 26)
        e = 0.0
    else: e = max(pe_apoio('Left', tL - UP * ANK0['Left'], calc), pe_apoio('Right', tR - UP * ANK0['Right'], calc))
    omb = PH('RightArm').z - CHAO
    BOLA = [(0, 0.28, 0.06, PEITO - 0.02), (9, 0.28, 0.06, PEITO - 0.10), (15, 0.28, 0.06, omb + 0.14), (SOLTA, 0.36, 0.06, omb + 0.37 * LBR / 0.409 + R_B)]
    P0 = pos_abs(0.36, 0.06, H0 * 0 + (quadril_de_apoio('Left', tL, 6, hips_xy=mundo(0.0, 0.0, 0.0)).z - CHAO) + 0.23 * ESC + (OMB - H0 + JQ['Left'].z * 0) + 0.37 * LBR / 0.409 + R_B)
    ALVO = ORIG + FWD * ARO_FWD + UP * ARO_Z; TV = 0.80
    bola = pos_abs(k(BOLA, 1), k(BOLA, 2), k(BOLA, 3)) if f <= SOLTA else voo(P0, ALVO, TV, (f - SOLTA) / FPS)
    cont = {}
    if f <= SOLTA - 1:
        sg = ss((f - 9) / 8.0); n_r = ((-FWD * 0.6 - UP * 0.75) * (1 - sg) + (-FWD * 0.3 - UP * 0.95) * sg).normalized()
        mao_bola_contato('Right', bola, n_r, (UP + FWD * 0.6).normalized(), True, cont)
        if f <= SOLTA - 3: mao_bola_contato('Left', bola, (-RIGHT * 0.9 - FWD * 0.2 - UP * 0.25).normalized(), UP + FWD * 0.3, True, cont)
        else: braco_livre('Left', 120, 30, 40, dedos_dir=UP + FWD * 0.3, palma=-RIGHT)
    else:
        sg = ss((f - SOLTA) / 5.0); s2 = ss((f - 31) / 12.0) if f > 31 else 0.0
        braco_livre('Right', 160 * (1 - s2) + 25 * s2, 12, 14 * (1 - s2) + 40 * s2, dedos_dir=(FWD * 0.5 - UP * 0.9) if s2 < 1 else FWD, palma=(FWD - UP * 0.4), curl=(4, 6, 2))
        braco_livre('Left', 115 * (1 - s2) + 25 * s2, 28, 40, dedos_dir=UP + FWD * 0.3, palma=-RIGHT, curl=(4, 6, 2))
    olhar((ALVO - PH('Head')).normalized()); return e, bola, cont


# ================================================================ 4) BANDEJA (48 q): corrida 1,6 m/s, apoio dir. q0–4, apoio esq. q8–18 (joelho 21→46°),
# saída q18 (2,4 m/s), joelho dir. sobe (quadril 90°, joelho 90°), soltura q26 no pico com o braço esticado, pouso q33 nos dois pés
def pose_bandeja(f, N):
    zerar(); k = lambda ks, i=1: cr(ks, f, i); SOLTA = 26; VEL = 1.6 / FPS
    XV = 18 * VEL + 1.4 * 0.5
    HX = [(0, 0.0), (17, 17 * VEL), (18, 18 * VEL), (33, XV), (37, XV + 0.05), (47, XV + 0.08)]
    hx = cr(HX, f); xl = 8 * VEL + 0.26
    no_ar = 18 < f < 33
    if f <= 4:                                                           # apoio direito (meio da passada)
        tR = mundo(0.05, 0.13, 0.0) + UP * ANK0['Right']
        jq = quadril_de_apoio('Right', tR, 24 + 2 * f, hips_xy=mundo(hx, 0.0, 0.0)); pelve(jq, 'Right', 6, 8, 0)
    elif f <= 18 and f >= 8:                                             # apoio esquerdo = impulsão
        tL = mundo(xl, -0.13, 0.0) + UP * ANK0['Left']
        jq = quadril_de_apoio('Left', tL, cr([(8, 21), (14, 34), (17, 46), (18, 16)], f), hips_xy=mundo(hx, 0.0, 0.0)); pelve(jq, 'Left', k([(8, 10), (18, 4)]), 8, 0)
    elif f < 8:                                                          # voo curto entre passos: pelve livre
        pelve_livre(mundo(hx, 0.0, 0.90 * (H0 - JQ['Left'].z) / ESC) + JQ['Left'] * 0 + UP * 0.0, 8, 8, 0)
    elif no_ar:
        tt = (f - 18) / FPS; h = 2.4 * tt - 0.5 * G * tt * tt
        pelve_livre(mundo(hx, 0.0, 0.0) + UP * (CHAO * 0 + (H0 - 0.0) + h) - ORIG * 0 + (ORIG - mundo(0, 0, 0)), -2, 4, 0) if False else None
        base = quadril_de_apoio('Left', mundo(xl, -0.13, 0.0) + UP * ANK0['Left'], 10, hips_xy=mundo(18 * VEL, 0.0, 0.0))
        pelve_livre(base + FWD * (hx - 18 * VEL) * ESC + UP * max(0.0, h), -2, 4, 0)
    else:                                                                # pouso nos dois pés
        tR = mundo(XV + 0.08, 0.13, 0.0) + UP * ANK0['Right']
        jq = quadril_de_apoio('Right', tR, cr([(33, 12), (37, 40), (42, 28), (47, 22)], f), hips_xy=mundo(hx, 0.0, 0.0)); pelve(jq, 'Right', 0, 8, 0)
    tronco(k([(0, 12), (16, 10), (22, 4), (26, 2), (37, 8), (47, 8)]), 0.0, k([(0, -4), (16, -8), (26, 2), (47, 0)]))
    # pernas
    e = 0.0
    if f <= 4: e = pe_apoio('Right', mundo(0.05, 0.13, 0.0), 0); perna_fk('Left', k([(0, -14), (4, -2)]), 4, 4, k([(0, 24), (4, 54)]), k([(0, 10), (4, 4)]))
    elif f < 8:
        u2 = (f - 4) / 4.0; perna_fk('Left', cr([(0, -2), (1, 24)], u2), 5, 4, cr([(0, 54), (1, 14)], u2), cr([(0, 4), (1, 0)], u2)); pousar('Left', mundo(xl, -0.13, 0.0) + UP * ANK0['Left'], ss((u2 - 0.5) / 0.5))
        perna_fk('Right', cr([(0, -4), (1, -14)], u2), 4, 4, cr([(0, 30), (1, 40)], u2), cr([(0, 6), (1, 12)], u2))
    elif f <= 18:
        e = pe_apoio('Left', mundo(xl, -0.13, 0.0), 22 * ss((f - 16) / 2.0))
        u2 = (f - 8) / 10.0; perna_fk('Right', cr([(0, -14), (0.5, 20), (1, 70)], u2), 5, 4, cr([(0, 40), (0.5, 70), (1, 92)], u2), cr([(0, 12), (1, 18)], u2))
    elif no_ar:
        u2 = (f - 18) / 14.0
        perna_fk('Right', cr([(0, 70), (0.45, 92), (0.7, 88), (1, 30)], u2), 6, 4, cr([(0, 92), (0.45, 95), (0.7, 80), (1, 30)], u2), cr([(0, 18), (0.7, 20), (1, 6)], u2))
        perna_fk('Left', cr([(0, -12), (0.4, -6), (1, 14)], u2), 5, 4, cr([(0, 60), (0.4, 68), (1, 26)], u2), cr([(0, 28), (0.6, 24), (1, 6)], u2))
        pousar('Right', mundo(XV + 0.08, 0.13, 0.0) + UP * ANK0['Right'], ss((u2 - 0.8) / 0.2)); pousar('Left', mundo(XV - 0.05, -0.13, 0.0) + UP * ANK0['Left'], ss((u2 - 0.8) / 0.2))
    else: e = max(pe_apoio('Right', mundo(XV + 0.08, 0.13, 0.0), 0), pe_apoio('Left', mundo(XV - 0.05, -0.13, 0.0), 0))
    omb = PH('RightArm').z - CHAO
    BOLA = [(0, hx + 0.28, 0.18, PEITO - 0.05), (8, cr(HX, 8) + 0.30, 0.20, PEITO), (16, cr(HX, 16) + 0.28, 0.20, PEITO + 0.10),
            (21, cr(HX, 21) + 0.24, 0.12, 0.0), (SOLTA, cr(HX, SOLTA) + 0.24, 0.10, 0.0)]
    z_rel = omb + 0.39 * LBR / 0.409 + R_B
    if f <= SOLTA: bz = k(BOLA, 3) if f <= 16 else (cr([(16, PEITO + 0.10), (21, omb + 0.16), (SOLTA, z_rel)], f)); bola = pos_abs(k(BOLA, 1), k(BOLA, 2), bz)
    else:
        base = quadril_de_apoio('Left', mundo(xl, -0.13, 0.0) + UP * ANK0['Left'], 10, hips_xy=mundo(18 * VEL, 0.0, 0.0))
        tt = (SOLTA - 18) / FPS; hs = 2.4 * tt - 0.5 * G * tt * tt
        P0 = pos_abs(cr(HX, SOLTA) + 0.24, 0.10, (base.z - CHAO) + hs + (OMB - JQ['Left'].z - (H0 - JQ['Left'].z)) + OMB - H0 + 0.39 * LBR / 0.409 + R_B + H0 - OMB) if False else P0_B
        ALVO = ORIG + FWD * (ARO_FWD + 0.33 * ESC) + RIGHT * (0.10 * ESC) + UP * (ARO_Z + 0.35 * ESC); TV = 0.40; t = (f - SOLTA) / FPS
        bola = voo(P0, ALVO, TV, t) if t <= TV else ALVO + (-FWD * 0.6 - RIGHT * 0.25) * (t - TV) + UP * (0.5 * (t - TV) - G * (t - TV) ** 2 / 2)
    cont = {}
    if f <= SOLTA - 1:
        if f < 16:
            mao_bola_contato('Right', bola, (RIGHT * 0.6 - UP * 0.4 - FWD * 0.35).normalized(), FWD + UP * 0.3, True, cont)
            mao_bola_contato('Left', bola, (-RIGHT * 0.8 - UP * 0.3 - FWD * 0.25).normalized(), FWD + UP * 0.3, True, cont)
        else:
            sg = ss((f - 16) / 6.0)
            mao_bola_contato('Right', bola, ((RIGHT * 0.5 - UP * 0.5) * (1 - sg) + (RIGHT * 0.15 - UP * 0.95) * sg).normalized(), (FWD + UP * 0.4).normalized(), True, cont)
            if f < 21: mao_bola_contato('Left', bola, (-RIGHT * 0.9 - UP * 0.2).normalized(), UP, True, cont)
            else: braco_livre('Left', 95 - 20 * sg, 28, 45, dedos_dir=UP + FWD * 0.3, palma=-RIGHT)
    else:
        sg = ss((f - SOLTA) / 5.0); s2 = ss((f - 33) / 10.0) if f > 33 else 0.0
        braco_livre('Right', 160 * (1 - s2) + 30 * s2, 12, 12 * (1 - s2) + 40 * s2, dedos_dir=(FWD * 0.6 - UP * 0.8) if s2 < 1 else FWD, palma=(FWD - UP * 0.4), curl=(4, 6, 2))
        braco_livre('Left', 70 * (1 - s2) + 25 * s2, 28, 45, dedos_dir=UP + FWD * 0.3, palma=-RIGHT, curl=(4, 6, 2))
    olhar((ORIG + FWD * (ARO_FWD + 0.33 * ESC) + UP * (ARO_Z + 0.35 * ESC) - PH('Head')).normalized()); return e, bola, cont


# ================================================================ 5) PASSE DE PEITO (30 q): cotovelos 95° → 170°, passo do pé esq. (0,22 m), punhos em flexão palmar
def pose_passe_peito(f, N):
    zerar(); k = lambda ks, i=1: cr(ks, f, i); SOLTA = 12
    tR = mundo(-0.06, 0.14, 0.0) + UP * ANK0['Right']; xl = cr([(0, 0.0), (9, 0.22), (29, 0.22)], f)
    tL = mundo(0.22, -0.16, 0.0) + UP * ANK0['Left']
    if f < 9:
        jq = quadril_de_apoio('Right', tR, k([(0, 18), (5, 26), (9, 30)]), hips_xy=mundo(k([(0, -0.02), (9, 0.06)]), 0.0, 0.0)); pelve(jq, 'Right', 0, 8, 0)
    else:
        jq = quadril_de_apoio('Left', tL, k([(9, 30), (12, 34), (20, 30), (29, 22)]), hips_xy=mundo(k([(9, 0.06), (12, 0.08), (29, 0.06)]), 0.0, 0.0)); pelve(jq, 'Left', 0, 8, 0)
    tronco(k([(0, 8), (12, 12), (20, 10), (29, 8)]), 0.0, 0.0)
    if f < 9:
        e = pe_apoio('Right', tR - UP * ANK0['Right'], 0); u2 = f / 9.0
        perna_fk('Left', cr([(0, -4), (0.5, 22), (1, 24)], u2), 5, 4, cr([(0, 14), (0.4, 40), (1, 10)], u2), cr([(0, 6), (0.5, 2), (1, 0)], u2))
        pousar('Left', tL, ss((u2 - 0.6) / 0.4))
    else: e = max(pe_apoio('Left', tL - UP * ANK0['Left'], 0), pe_apoio('Right', tR - UP * ANK0['Right'], k([(9, 0), (14, 14), (29, 10)])))
    BOLA = [(0, 0.28, 0.0, PEITO - 0.04), (5, 0.25, 0.0, PEITO - 0.05), (SOLTA, 0.56, 0.0, PEITO)]
    if f <= SOLTA: bola = pos_abs(k(BOLA, 1), k(BOLA, 2), k(BOLA, 3))
    else: t = (f - SOLTA) / FPS; bola = pos_abs(0.56 + 7.5 * t, 0.0, PEITO + 0.9 * t - G * t * t / 2)
    cont = {}
    if f <= SOLTA - 1:
        mao_bola_contato('Right', bola, (RIGHT * 0.8 - FWD * 0.55 - UP * 0.1).normalized(), (FWD + UP * 0.25).normalized(), True, cont)
        mao_bola_contato('Left', bola, (-RIGHT * 0.8 - FWD * 0.55 - UP * 0.1).normalized(), (FWD + UP * 0.25).normalized(), True, cont)
    else:
        sg = ss((f - SOLTA) / 4.0); s2 = ss((f - 20) / 9.0) if f > 20 else 0.0
        for l, s_ in (('Right', 1), ('Left', -1)):
            braco_livre(l, 80 * (1 - s2) + 30 * s2, 18 + 8 * sg, 10 * (1 - s2) + 60 * s2, dedos_dir=(FWD * 0.5 - UP * 0.85 * sg + UP * 0.1 * (1 - sg)), palma=(RIGHT * s_ * 0.5 - UP * 0.8), curl=(4, 6, 2))
    olhar(FWD + UP * 0.05); return e, bola, cont


MOV = {'bq_drible_parado': (36, True, pose_drible_parado, (0, 4, 7, 11, 14, 18)), 'bq_drible_andando': (36, True, pose_drible_andando, (0, 6, 12, 18, 24, 30)),
       'bq_arremesso': (48, False, pose_arremesso, (0, 9, 15, 21, 23, 28, 33, 47)), 'bq_bandeja': (48, False, pose_bandeja, (0, 8, 16, 20, 25, 30, 33, 47)),
       'bq_passe_peito': (30, False, pose_passe_peito, (0, 6, 10, 12, 15, 20, 29))}

# ponto de soltura da bandeja (calculado uma vez: ombro no pico + braço esticado)
_tt = (26 - 18) / FPS; _hs = 2.4 * _tt - 0.5 * G * _tt * _tt
_base = quadril_de_apoio('Left', mundo(8 * (1.6 / FPS) + 0.26, -0.13, 0.0) + UP * ANK0['Left'], 10, hips_xy=mundo(18 * 1.6 / FPS, 0.0, 0.0))
P0_B = ORIG + FWD * ((26 * 1.6 / FPS * 0 + cr([(0, 0.0), (17, 17 * 1.6 / FPS), (18, 18 * 1.6 / FPS), (33, 18 * 1.6 / FPS + 0.7), (37, 18 * 1.6 / FPS + 0.75), (47, 18 * 1.6 / FPS + 0.78)], 26) + 0.24) * ESC) + RIGHT * (0.10 * ESC) + UP * ((_base.z - CHAO) + _hs + (OMB - H0) + 0.39 * LBR / 0.409 + R_B)

# ================================================================ gera, confere, fotografa
bola = objetos(); RELATO = []; OK_TODAS = True
OS = ('Hips', 'Head', 'LeftHand', 'RightHand', 'LeftFoot', 'RightFoot', 'LeftLeg', 'RightLeg')
DIRS = [Vector(v) for v in ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1))]
for ACAO in ACOES:
    N, laco, pose, FOTOS = MOV[ACAO]
    quadros = []; bolas = []; medidas = []; pos = {}; errmax = 0.0; cont_min = 9.0; cont_max = -9.0; cont_n = 0
    for f in range(N):
        e, bp, cont = pose(f, N); errmax = max(errmax, e)
        m = bio.medir(); fora = bio.fora(m)
        for l in ('Right', 'Left'):
            tr = torn_real(l)
            if tr < -20 or tr > 35: fora.append((l + '_tornozelo', round(tr, 1), (-20, 35)))
        medidas.append((f, m, fora)); bolas.append(bp.copy())
        for l, c in cont.items(): cont_min = min(cont_min, c); cont_max = max(cont_max, c); cont_n += 1
        quadros.append({pb.name: (pb.location.copy(), pb.rotation_quaternion.copy()) for pb in P}); pos[f] = {b: PH(b) for b in OS + ('LeftToeBase', 'RightToeBase')}
    trem = []
    for b in OS:
        acc = [((pos[min(k2 + 1, N - 1)][b] - pos[k2][b]) - (pos[k2][b] - pos[max(k2 - 1, 0)][b])) for k2 in range(N)]
        for k2 in range(1, N - 1):
            if min(acc[k2].length, acc[k2 - 1].length, acc[k2 + 1].length) > 0.004 and acc[k2].dot(acc[k2 - 1]) < 0 and acc[k2].dot(acc[k2 + 1]) < 0: trem.append((b, k2))
    # apoio desliza: ponta do pé enquanto o pé está no chão (altura da ponta < 1 cm acima do mínimo) — maior desvio dentro de uma pisada
    desl = 0.0
    for l in ('Right', 'Left'):
        ref = None
        for f in range(N):
            tp = pos[f][l + 'ToeBase']
            if tp.z - CHAO < 0.012 * ESC + 0.012:
                if ref is None: ref = tp
                else: desl = max(desl, (Vector((tp.x, tp.y, 0)) - Vector((ref.x, ref.y, 0))).length)
            else: ref = None
    old = bpy.data.actions.get(ACAO)
    if old: bpy.data.actions.remove(old)
    act = bpy.data.actions.new(ACAO); act.use_fake_user = True; arm.animation_data.action = act
    seq = quadros + ([quadros[0]] if laco else [])
    for f, q in enumerate(seq):
        for pb in P:
            if pb.name.endswith('Bind'): continue
            pb.location, pb.rotation_quaternion = q[pb.name]; pb.keyframe_insert('location', frame=f); pb.keyframe_insert('rotation_quaternion', frame=f)
    bola.animation_data_create(); ab = bpy.data.actions.get('bola_' + ACAO)
    if ab: bpy.data.actions.remove(ab)
    bola.animation_data.action = bpy.data.actions.new('bola_' + ACAO); bola.animation_data.action.use_fake_user = True
    for f, p in enumerate(bolas + ([bolas[0]] if laco else [])):
        bola.location = p; bola.rotation_quaternion = Quaternion(RIGHT, f * 0.35 if not laco else 0.0)
        bola.keyframe_insert('location', frame=f); bola.keyframe_insert('rotation_quaternion', frame=f)
    sc.frame_start, sc.frame_end = 0, len(seq) - 1; sc.render.fps = FPS; sc.frame_set(0); upd()
    pior_pen = 0.0; onde = ''
    for f in range(0, N, 3):
        sc.frame_set(f); dg = bpy.context.evaluated_depsgraph_get(); me = CORPO.evaluated_get(dg).to_mesh(); Mc = CORPO.matrix_world
        vs = [Mc @ v.co for v in me.vertices]; polys = [tuple(p.vertices) for p in me.polygons]; CORPO.evaluated_get(dg).to_mesh_clear()
        for l in ('Right', 'Left'):
            for partes, junta, raio in (((l + 'Foot', l + 'ToeBase', l + 'Leg', l + 'UpLeg'), l + 'UpLeg', 0.11), ((l + 'Hand', l + 'ForeArm', l + 'Arm'), l + 'Arm', 0.09)):
                jt = PH(junta); tris = [p for p in polys if not any(DONO[i].startswith(partes) or (vs[i] - jt).length < raio for i in p)]
                arv = BVHTree.FromPolygons(vs, tris)
                for i, dn in enumerate(DONO):
                    if not dn.startswith(partes) or (vs[i] - jt).length < raio + 0.01: continue
                    loc, nrm, idx, dist = arv.find_nearest(vs[i])
                    if loc is None or (vs[i] - loc).dot(nrm) >= 0 or dist <= pior_pen: continue
                    n = sum(1 for dd in DIRS if (h := arv.ray_cast(vs[i] + dd * 0.0005, dd, 0.6))[0] is not None and h[1].dot(dd) > 0)
                    if n >= 5: pior_pen = dist; onde = f"q{f} {dn}>{DONO[tris[idx][0]]}"
    w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]; sp = area.spaces.active; rv = sp.region_3d
    sp.overlay.show_overlays = False; sp.shading.type = 'SOLID'; sc.render.resolution_x, sc.render.resolution_y = 480, 600
    for fr in FOTOS:
        sc.frame_set(fr); upd(); c = PH('Hips'); c.z = CHAO + 0.65 * H0
        for nome, dv, dist in (('lado', RIGHT + UP * 0.12, 2.6), ('frente', FWD + UP * 0.1, 2.6), ('tres', (FWD + RIGHT * 0.9 + UP * 0.35), 2.8)):
            rv.view_location = c; rv.view_distance = dist; rv.view_perspective = 'PERSP'; rv.view_rotation = dv.normalized().to_track_quat('Z', 'Y')
            with bpy.context.temp_override(window=w, area=area): bpy.ops.render.opengl(view_context=True)
            bpy.data.images['Render Result'].save_render(os.path.join(PASTA, f"{ACAO}_{nome}_{fr:02d}.png"))
    sp.overlay.show_overlays = True; sc.frame_set(0)
    todas_fora = [(f, kk, v, lim) for f, m, fora in medidas for (kk, v, lim) in fora]
    pior = {}
    for f, m, _ in medidas:
        for kk, v in m.items():
            if kk not in pior or abs(v) > abs(pior[kk][0]): pior[kk] = (round(v, 1), f)
    chaves = ('Right_joelho_flex', 'Left_joelho_flex', 'Right_quadril_flex', 'Left_quadril_flex', 'Right_cotovelo_flex', 'Right_ombro_flex', 'Right_punho', 'Right_tornozelo', 'Left_tornozelo', 'coluna_flex')
    extremos = " ".join(f"{kk.replace('Right_', 'D.').replace('Left_', 'E.')} {pior[kk][0]:+.0f}°" for kk in chaves if kk in pior)
    ok = not todas_fora and pior_pen < 0.003 and not trem and desl < 0.006 and (cont_n == 0 or (cont_min > -0.0015 and cont_max < 0.008))
    OK_TODAS = OK_TODAS and ok
    RELATO.append(f"{ACAO}: {N} q ({N/FPS:.2f} s) {'OK' if ok else 'PENDENTE'} | {Biomecanica.resumo(pior, todas_fora)} | extremos: {extremos}"
                  f" | IK apoio {errmax*1000:.1f} mm | apoio desliza {desl*1000:.1f} mm | mão–bola {cont_min*1000:+.1f}…{cont_max*1000:+.1f} mm em {cont_n} toques"
                  f" | tremor {len(trem)} {trem[:4]} | membro dentro do corpo {pior_pen*100:.1f} cm {onde}")
print("\n".join(RELATO)); print("TODAS OK" if OK_TODAS else "HÁ PENDÊNCIAS")
