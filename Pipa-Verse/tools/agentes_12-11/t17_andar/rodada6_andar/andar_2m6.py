# t17 rodada6 (13/11/2026) — GERADOR do andar NOVO do jogador a 2,6 m/s (Eduardo: "Sim, pode fazer o andar").
# Ciclo calculado (sem Mixamo, sem captura): pés pelo contato no chão (calcanhar → pé chapado → rola na bola do pé com os dedos
# chapados → sai), pernas por IK de 2 ossos com o joelho no plano da perna (sem torção), pelve/tronco/braços/cabeça por curvas
# periódicas suaves (laço perfeito: quadro N = quadro 0). Pesquisa: design/research/biomecanica_andar_rapido.md.
# O ciclo é NO LUGAR (o jogo desloca o jogador); para a prévia, o "Esteira" (pai do Genies) anda 2,6 m/s.
# Sola: o jogador usa o tênis Tenis_T2_M (sola 21 mm abaixo do pé descalço) → o corpo inteiro sobe para a MALHA do tênis encostar
# em z = 0 (0–1 mm) no apoio.
# Uso (MCP, no genies_andar_2m6_APROVAR_2026-11-13.blend): exec(open(ESTE, encoding="utf-8").read()); result = gerar()
import bpy, math
from mathutils import Vector, Matrix, Quaternion

PAR = dict(
    V=2.6,            # m/s
    FPS=60, N=34,     # 34 quadros a 60 fps = 0,567 s por passada → 3,53 passos/s (212/min), passo 0,737 m — a perna do avatar
                      # (quadril–tornozelo 0,668 m) não alcança passo maior sem dobrar demais o joelho (explorar(), relatório)
    BETA=0.53,        # apoio = 53 % da passada (duplo apoio 3 % em cada troca: andar bem acelerado, ainda sem voo)
    FF=0.075,         # pé chapado (fim do rolamento do calcanhar)
    HO=0.33,          # calcanhar começa a subir
    TH_HS=20.0,       # ponta do pé para cima no contato do calcanhar (graus)
    TH_TO=38.0, TOE_MAX=40.0, TZ_MIN=-15.0,   # calcanhar sobe o que a canela pede (tornozelo ≥ TZ_MIN), dedos ≤ TOE_MAX       # calcanhar para cima na saída (dedos chapados: dobra dos dedos = isto, ≤ 40)
    U_MID=0.30,       # fase em que o tornozelo de apoio passa embaixo do quadril
    U_OFF=-0.09,       # deslocamento do pé (m, para a frente) em relação a isso
    LARG=0.075,       # meia largura do passo (centro do pé à linha do meio, m)
    YAW_PE=6.0,       # ponta do pé para fora (graus)
    LIFT=0.05,        # quanto o tornozelo sobe a mais no balanço (m, curva assimétrica, pico no começo do balanço)
    TZ_PLANT=8.0,     # tornozelo no começo do balanço (+ = ponta para baixo, solto depois de empurrar)
    TZ_MEIO=-3.0,     # tornozelo no meio/fim do balanço (ponta levemente para cima para não raspar)
    PEL_Z=0.035,      # sobe/desce do quadril (± m; 2 por passada, alto no meio do apoio)
    PEL_LAT=0.016,    # balanço lateral do quadril para o pé de apoio (± m)
    PEL_YAW=12.0,      # giro da pelve (±, quadril da perna da frente à frente)
    PEL_ROLL=4.5,     # queda da pelve do lado do balanço (±)
    PEL_TILT=10.0,     # anteversão fixa (graus, frente para baixo)
    RETRAI=0.25,      # fração da velocidade do contato que o pé já traz no fim do balanço (1 = sem impacto, passa do ponto)
    KNEE_MIN_BAL=1.0, # no fim do balanço a perna estica quase toda (joelho ≥ 1°, nunca para trás)
    KNEE_APOIO=((0.0, 5.0), (0.10, 15.0), (0.22, 10.0), (0.32, 5.0), (1.0, 5.0)),   # joelho de apoio (graus) por fase do pé
    CLEAR=0.016,      # folga da sola do tênis no meio do balanço (m)
    KNEE_MIN=4.0,     # joelho de apoio nunca mais reto que isto (graus) — define a altura do quadril
    TR_LEAN=4.5,      # tronco inclinado à frente no mundo (graus)
    TR_YAW=0.55,      # tronco gira ao contrário da pelve (fração do giro da pelve, no mundo)
    OMB=28.0, OMB0=3.0, OMB_LAG=0.03,   # braço: ±28° em volta de +3° (à frente), atraso de fase
    COT=42.0, COT_A=13.0,               # cotovelo 42 ± 13° (mais dobrado com o braço à frente)
    ABD=16.0,                           # braço afastado do tronco (graus)
    NOD=1.5,                            # cabeça acompanha um pouco o passo (±)
)

G = bpy.data.objects["Genies"]; sc = bpy.context.scene
UP = Vector((0, 0, 1)); FWD = Vector((0, -1, 0)); RIGHT = Vector((-1, 0, 0))   # Genies olha para −Y; o lado esquerdo dele é +X
ACAO = "andar_2m6"

def upd(): bpy.context.view_layer.update()
def Wm(b): return G.matrix_world @ G.pose.bones[b].matrix
def Pw(b): return Wm(b).translation.copy()
def R0(b): return (G.matrix_world @ G.data.bones[b].matrix_local)
def H0(b): return R0(b).translation.copy()
def setW(b, M): G.pose.bones[b].matrix = G.matrix_world.inverted() @ M; upd()
def rot(eixo, graus): return Matrix.Rotation(math.radians(graus), 4, eixo)
def rot3(eixo, graus): return Matrix.Rotation(math.radians(graus), 3, eixo)
def about(p, M3):   # rotação 4x4 em volta do ponto p
    return Matrix.Translation(p) @ M3.to_4x4() @ Matrix.Translation(-p)
def setRot(b, R3, cabeca=None):
    """osso b com rotação no mundo = R3 · (rotação de repouso), cabeça onde está (ou em `cabeca`)."""
    M0 = R0(b); h = cabeca if cabeca is not None else Pw(b)
    M = Matrix.Translation(h) @ (R3 @ M0.to_3x3()).to_4x4(); setW(b, M)
def base(d, ref):
    d = d.normalized(); r = (ref - d * ref.dot(d)).normalized(); return Matrix((d, r, d.cross(r))).transposed()
def suave(x): x = max(0.0, min(1.0, x)); return x * x * (3 - 2 * x)
def herm(p0, p1, m0, m1, s, d):
    s2, s3 = s * s, s * s * s
    return (2 * s3 - 3 * s2 + 1) * p0 + (s3 - 2 * s2 + s) * d * m0 + (-2 * s3 + 3 * s2) * p1 + (s3 - s2) * d * m1

# ---------------- geometria de repouso (o Genies na origem, sem ação)
def repouso():
    G.animation_data_create(); G.animation_data.action = None
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd()
    T = bpy.data.objects["Tenis_T2_M_unity"]; grp = {g.index: g.name for g in T.vertex_groups}
    dg = bpy.context.evaluated_depsgraph_get(); me = T.evaluated_get(dg).to_mesh(); M = T.matrix_world
    pts = {"Left": [], "Right": []}
    for v, v2 in zip(T.data.vertices, me.vertices):
        if not v.groups: continue
        n = grp[max(v.groups, key=lambda x: x.weight).group]
        for l in pts:
            if n.startswith(l): pts[l].append(M @ v2.co)
    T.evaluated_get(dg).to_mesh_clear()
    geo = {}
    zmin = min(p.z for l in pts for p in pts[l])
    for l, ps in pts.items():
        a0 = H0(l + "Foot"); j0 = H0(l + "ToeBase")
        tras = [p for p in ps if (p - a0).dot(FWD) < -0.02]           # parte de trás do tênis (calcanhar)
        # pivô do calcanhar: o ponto da sola de trás que fica mais baixo com a ponta TH_HS para cima
        Rh = rot3(RIGHT, PAR["TH_HS"])
        hp = min(tras, key=lambda p: (Rh @ (p - a0)).z)
        zl = min(q.z for q in ps); baixo = sorted([q for q in ps if q.z < zl + 0.035], key=lambda q: q.y)
        sola = baixo[::max(1, len(baixo) // 160)]
        geo[l] = dict(a0=a0, j0=j0, h0=hp.copy(), pts=ps, sola=sola)
    return geo, zmin

# ---------------- pé: transformação rígida aplicada à geometria de repouso, por fase do próprio pé (0 = contato do calcanhar)
class Pe:
    def __init__(s, l, geo, dz0, S):
        s.l = l; g = geo[l]; s.a0, s.j0, s.h0 = g["a0"], g["j0"], g["h0"]; s.dz0 = dz0; s.S = S; s.sola = g["sola"]
        lado = -1.0 if l == "Right" else 1.0                            # +X = esquerda dele
        s.w = Vector((lado * PAR["LARG"] - s.a0.x, 0, 0))              # leva o centro do pé à largura do passo
        s.yaw = -lado * PAR["YAW_PE"]                                   # ponta para fora
        s.Rz = rot3(UP, s.yaw); s.c0 = s.a0.copy()
        # posição do tornozelo de apoio no meio do apoio: embaixo do quadril (u=0) + U_OFF
        s.u_hs = PAR["U_MID"] * S + PAR["U_OFF"] - s.a0.dot(FWD) + H0("Hips").dot(FWD)
    def theta(s, f):   # inclinação no apoio (+ = ponta para cima), f em [0, BETA]
        FF, HO, B = PAR["FF"], PAR["HO"], PAR["BETA"]
        if f < FF: return PAR["TH_HS"] * (1 - suave(f / FF))
        x = (f - HO) / (B - HO); b = 0.0 if x <= 0 else -PAR["TH_TO"] * (x * x * (2 - x) if x < 1 else 1.0)   # acelera e chega com velocidade
        tab = getattr(s, "th_tab", None)
        if tab:   # calcanhar sobe o que a canela pede para o tornozelo não passar de TZ_MIN (mínimo suave: 0 com 0 dá 0, sem quina)
            y = (f - FF) / (B - FF); k = (len(tab) - 1) * min(1.0, max(0.0, y)); i = min(int(k), len(tab) - 2)
            c = tab[i] + (tab[i + 1] - tab[i]) * (k - i)
            b = (b + c - math.sqrt((b - c) ** 2 + 9.0)) / 2 + 1.5
            b = min(b, 0.0)
        return max(-PAR["TOE_MAX"], b)
    def calc_tab(s, n=80):
        """θ (graus) em que o tornozelo de apoio fica em TZ_MIN, de FF a BETA, com o quadril de agora (s.hipf)."""
        B, FF = PAR["BETA"], PAR["FF"]; out = []
        for i in range(n + 1):
            f = FF + (B - FF) * i / n; hip = s.hipf(f); C = s.chao(f); lo, hi = -PAR["TOE_MAX"], 0.0
            def tz(th):
                F = Matrix.Translation(UP * s.dip(th) + s.corr(th)) @ C @ about(s.j0, rot3(RIGHT, th))
                return tz_de(ik(hip, F @ s.a0, s.Rz @ FWD, s.l)[1], F.to_3x3(), s)
            if tz(0.0) >= PAR["TZ_MIN"]: out.append(0.0); continue
            for _ in range(30):
                m = (lo + hi) / 2
                if tz(m) >= PAR["TZ_MIN"]: lo = m
                else: hi = m
            out.append(lo)
        for i in range(1, len(out)): out[i] = min(out[i], out[i - 1])          # o calcanhar só sobe
        # começo suave: o calcanhar começa a subir um pouco antes e acelera (nunca menos que o necessário)
        n_ = len(out); K = 12; w = [math.exp(-0.5 * (k / (K / 2.5)) ** 2) for k in range(-K, K + 1)]
        sm = []
        for i in range(n_):
            acc = sum(out[min(n_ - 1, max(0, i + k))] * w[k + K] for k in range(-K, K + 1)); sm.append(acc / sum(w))
        s.th_tab = [min(a, b, 0.0) for a, b in zip(sm, out)]
    def chao(s, f): return Matrix.Translation(FWD * (s.u_hs - s.S * f) + s.w + UP * s.dz0) @ about(s.c0, s.Rz)
    def apoio(s, f):
        th = s.theta(f); C = s.chao(f)
        if th > 0: return C @ about(s.h0, rot3(RIGHT, th))
        if th < 0: return C @ about(s.j0, rot3(RIGHT, th))
        return C
    # ---- balanço: o TORNOZELO segue uma curva suave (sem passar do ponto do próximo contato) e o pé fica em relação à CANELA
    #      (flexão plantar logo depois de sair, quase neutro no meio, pronto para o calcanhar) — nunca dobrado contra a canela
    def A(s, f):
        f = f % 1.0; B = PAR["BETA"]
        if f <= B: return s.apoio(f) @ s.a0 + s.lift(f)
        d = 1.0 - B; x = (f - B) / d; e = 1e-4
        p0 = s.apoio(B) @ s.a0; m0 = (p0 - s.apoio(B - e) @ s.a0) / e
        p1 = s.apoio(0.0) @ s.a0; m1 = (s.apoio(e) @ s.a0 - p1) / e * PAR["RETRAI"]   # retração curta no fim do balanço
        p = Vector([herm(p0[i], p1[i], m0[i], m1[i], x, d) for i in range(3)])
        return p + UP * PAR["LIFT"] * bump(x) + s.lift(f)
    def preparar(s, hipf):
        """hipf(f) = posição do quadril (cabeça do UpLeg) na fase f do pé; guarda o tornozelo da saída e do contato."""
        s.hipf = hipf; B = PAR["BETA"]
        s.tz0 = tz_de(ik(hipf(B), s.apoio(B) @ s.a0, s.Rz @ FWD, s.l)[1], s.apoio(B).to_3x3(), s)
        s.tz1 = tz_de(ik(hipf(0.0), s.apoio(0.0) @ s.a0, s.Rz @ FWD, s.l)[1], s.apoio(0.0).to_3x3(), s)
    def tz_alvo(s, x):
        ks = [(0.0, s.tz0), (0.35, PAR["TZ_PLANT"]), (0.75, PAR["TZ_MEIO"]), (1.0, s.tz1)]
        for (xa, va), (xb, vb) in zip(ks, ks[1:]):
            if x <= xb: return va + (vb - va) * suave((x - xa) / (xb - xa))
        return s.tz1
    def dip(s, th):
        """quanto a sola entre o pé e os dedos afunda (m) com o calcanhar θ graus para cima e os dedos chapados (medido na malha)."""
        t = getattr(s, "dip_tab", None)
        if not t or th >= 0: return 0.0
        for (ta, da), (tb, db) in zip(t, t[1:]):
            if tb <= th <= ta: return da + (db - da) * (th - ta) / (tb - ta)
        return t[-1][1]
    def corr(s, th):
        t = getattr(s, "corr_tab", None)
        if not t or th >= 0: return Vector((0, 0, 0))
        for (ta, va), (tb, vb) in zip(t, t[1:]):
            if tb <= th <= ta: return va.lerp(vb, (th - ta) / (tb - ta))
        return t[-1][1].copy()
    def lift(s, f):
        """deslocamento do pé no apoio rolando na bola: sobe o afundamento da sola e volta na horizontal o que a dobra andaria."""
        f = f % 1.0; B = PAR["BETA"]
        if f <= B: th = s.theta(f); return UP * s.dip(th) + s.corr(th)
        x = (f - B) / (1.0 - B); return s.corr(s.theta(B)) * (1 - suave(x / 0.4))   # (a altura no balanço vem da folga da sola)
    def sola_z(s, F, th_dedo=None):
        """menor z da sola (pontos da sola do tênis em repouso): o pé rígido com F; à frente da bola, os dedos com a inclinação
        th_dedo no mundo (graus) em volta da bola (como o osso ToeBase)."""
        if th_dedo is None: return min((F @ q).z for q in s.sola)
        J = F @ s.j0; Rt = s.Rz @ rot3(RIGHT, th_dedo); zs = []
        for q in s.sola:
            if (q - s.j0).dot(FWD) > 0: zs.append((J + Rt @ (q - s.j0)).z)
            else: zs.append((F @ q).z)
        return min(zs)
    def F(s, f, hip=None):
        f = f % 1.0; B = PAR["BETA"]
        if f <= B: s.th = s.theta(f); return Matrix.Translation(s.lift(f)) @ s.apoio(f)
        x = (f - B) / (1.0 - B); A = s.A(f); hip = hip if hip is not None else s.hipf(f)
        sv = ik(hip, A, s.Rz @ FWD, s.l)[1]; alvo = s.tz_alvo(x)
        def th_para(tz_alvo):
            lo, hi = -95.0, 50.0                                   # tz cai quando a ponta sobe: bisseção em θ
            for _ in range(36):
                m = (lo + hi) / 2
                if tz_de(sv, s.Rz @ rot3(RIGHT, m), s) > tz_alvo: lo = m
                else: hi = m
            return (lo + hi) / 2
        th = th_para(alvo)
        Fm = lambda th_: Matrix.Translation(A) @ (s.Rz @ rot3(RIGHT, th_)).to_4x4() @ Matrix.Translation(-s.a0)
        # folga da sola no balanço (corpo rígido do pé, os dedos ficam mais altos que isto): ponta sobe até TZ_MIN; se faltar, o pé sobe
        c = 0.0005 + PAR["CLEAR"] * suave(x / 0.16) * (1 - suave((x - 0.55) / 0.35))
        c = max(c, 0.0005 + 0.1 * (1 - x) * suave((x - 0.80) / 0.1))   # o calcanhar chega DE CIMA (≈6 mm no quadro antes do contato)
        dd = lambda th_: th_ * suave(x / 0.35)                      # dedos: chapados na saída, voltam ao pé até 35 % do balanço
        sz = lambda th_: s.sola_z(Fm(th_), dd(th_)) - s.dip(th_ - dd(th_))   # a dobra da sola afunda como no apoio
        if sz(th) < c and x < 0.5:
            tmax = max(th, th_para(PAR["TZ_MIN"]))
            if sz(tmax) > sz(th):                                    # só levanta a ponta se isso ajuda (no fim quem desce é o calcanhar)
                lo, hi = th, tmax
                if sz(hi) < c: th = hi
                else:
                    for _ in range(24):
                        m = (lo + hi) / 2
                        if sz(m) < c: lo = m
                        else: hi = m
                    th = hi
        falta = c - sz(th)
        if True:
            if falta > 0:
                A = A + UP * falta; sv = ik(hip, A, s.Rz @ FWD, s.l)[1]
                th = min(th, th_para(PAR["TZ_MIN"]))                     # canela mudou: tornozelo dentro da lei de novo
                falta2 = c - sz(th)
                if falta2 > 0: A = A + UP * falta2
        s.th = th
        return Fm(th)
    def toe(s, f):     # inclinação dos dedos no mundo (graus): chapados no apoio; voltam ao pé no começo do balanço (chamar depois de F)
        f = f % 1.0; B = PAR["BETA"]
        if f <= B: return max(0.0, s.theta(f))          # rolando no calcanhar os dedos seguem o pé; depois ficam chapados
        x = (f - B) / (1.0 - B)
        return s.th * suave(x / 0.35)

def bump(x): return (x ** 1.6) * ((1 - x) ** 2.6) / (((1.6 / 4.2) ** 1.6) * ((2.6 / 4.2) ** 2.6))   # 0 nas pontas, 1 em x=0,38

LT = LS = None
def ik(hip, A, fwd_pe, l):
    """joelho no plano da perna (para a frente do pé) → (joelho, direção da canela, n lateral, falta em m)"""
    global LT, LS
    if LT is None: LT = (H0("LeftLeg") - H0("LeftUpLeg")).length; LS = (H0("LeftFoot") - H0("LeftLeg")).length
    dvec = A - hip; dist = dvec.length; d = dvec.normalized(); fw = fwd_pe.copy(); fw.z = 0; fw.normalize()
    n = d.cross(fw).normalized(); m = n.cross(d).normalized(); dd = min(dist, (LT + LS) * 0.99999)
    ca = max(-1, min(1, (LT * LT + dd * dd - LS * LS) / (2 * LT * dd))); sa = math.sqrt(max(0, 1 - ca * ca))
    knee = hip + d * LT * ca + m * LT * sa
    return knee, (A - knee).normalized(), n, max(0.0, dist - (LT + LS) * 0.99999)

REST_TZ = None
def tz_de(sv, R3, pe):
    """tornozelo como o biomecanica.py (− = ponta para cima/dorsiflexão, + = para baixo), pé com rotação R3 no mundo."""
    global REST_TZ
    if REST_TZ is None: REST_TZ = math.degrees((H0("LeftFoot") - H0("LeftLeg")).angle(H0("LeftToeBase") - H0("LeftFoot")))
    fv = R3 @ (pe.j0 - pe.a0)
    return -(math.degrees(sv.angle(fv)) - REST_TZ)

def hip_pos(phi, l, z0):
    z, lat, yaw, roll = fase_corpo(phi % 1.0)
    Rp = rot3(UP, -yaw) @ rot3(FWD, roll) @ rot3(RIGHT, -PAR["PEL_TILT"]); h0 = H0("Hips")
    return h0 + Vector((lat, 0, z0 + z)) + Rp @ (H0(l + "UpLeg") - h0)

def knee_apoio(f):
    ks = PAR["KNEE_APOIO"]
    for (xa, va), (xb, vb) in zip(ks, ks[1:]):
        if f <= xb: return va + (vb - va) * suave((f - xa) / (xb - xa))
    return ks[-1][1]

def calc_ztab(pes, N, H=6, M=None):
    """altura do quadril (m, em relação ao repouso) em cada fase: a que deixa o joelho de apoio no perfil KNEE_APOIO (a perna
    mais curta manda; no balanço só não deixa a perna esticar além de KNEE_MIN_BAL), suavizada por Fourier (harmônicos ≤ H) e
    baixada o necessário para nunca passar do alcance."""
    global ZTAB
    M = M or 6 * N; lt = (H0("LeftLeg") - H0("LeftUpLeg")).length; ls = (H0("LeftFoot") - H0("LeftLeg")).length
    D = lambda k: math.sqrt(lt * lt + ls * ls + 2 * lt * ls * math.cos(math.radians(k)))
    h0 = H0("Hips"); need = []; guard = ZTAB; ZTAB = None
    for i in range(M):
        phi = i / M; _, lat, yaw, roll = fase_corpo(phi)
        Rp = rot3(UP, -yaw) @ rot3(FWD, roll) @ rot3(RIGHT, -PAR["PEL_TILT"]); zs = []
        for l, pe in pes.items():
            f = (phi - (0.0 if l == "Left" else 0.5)) % 1.0; A = pe.A(f); o = Rp @ (H0(l + "UpLeg") - h0)
            hx, hy = h0.x + lat + o.x, h0.y + o.y; dxy2 = (A.x - hx) ** 2 + (A.y - hy) ** 2
            k = knee_apoio(f) if f <= PAR["BETA"] else PAR["KNEE_MIN_BAL"]
            d2 = D(k) ** 2 - dxy2
            zs.append(A.z - h0.z - o.z + math.sqrt(max(d2, 0.0)) - (0.0 if d2 >= 0 else 1.0 * math.sqrt(-d2)))
        need.append(min(zs))
    ZTAB = guard
    co = []
    for h in range(H + 1):
        a = sum(need[i] * math.cos(2 * math.pi * h * i / M) for i in range(M)) * 2 / M
        b = sum(need[i] * math.sin(2 * math.pi * h * i / M) for i in range(M)) * 2 / M
        co.append((a / 2 if h == 0 else a, b))
    lp = [sum(a * math.cos(2 * math.pi * h * i / M) + b * math.sin(2 * math.pi * h * i / M) for h, (a, b) in enumerate(co)) for i in range(M)]
    off = max(0.0, max(x - y for x, y in zip(lp, need)))
    ZTAB = [x - off for x in lp]
    return dict(min_mm=round(min(ZTAB) * 1000, 1), max_mm=round(max(ZTAB) * 1000, 1), baixou_mm=round(off * 1000, 1))

def preparar_pes(pes, z0):
    for l, pe in pes.items():
        off = 0.0 if l == "Left" else 0.5
        pe.preparar(lambda f, l=l, off=off: hip_pos(f + off, l, z0))

# ---------------- pose de um quadro
ZTAB = None
def fase_corpo(phi):
    P = PAR; tau = 2 * math.pi
    if ZTAB:   # altura do quadril pela perna de apoio (joelho no perfil KNEE_APOIO), suavizada (laço)
        k = (phi % 1.0) * len(ZTAB); i = int(k) % len(ZTAB); z = ZTAB[i] + (ZTAB[(i + 1) % len(ZTAB)] - ZTAB[i]) * (k - int(k))
    else:
        z = P["PEL_Z"] * math.cos(2 * tau * (phi - P["U_MID"] + 0.03))
    lat = P["PEL_LAT"] * math.cos(tau * (phi - P["U_MID"]))           # para a esquerda (+X) no apoio esquerdo
    yaw = P["PEL_YAW"] * math.cos(tau * phi)                          # φ=0: perna esquerda à frente → quadril esq. à frente
    roll = P["PEL_ROLL"] * math.sin(tau * (phi - 0.02))               # apoio esq.: lado direito (balanço) cai
    return z, lat, yaw, roll

def pose(phi, pes, z0, dedos):
    for pb in G.pose.bones: pb.matrix_basis.identity()
    for n, mb in dedos.items(): G.pose.bones[n].matrix_basis = mb.copy()
    upd()
    z, lat, yaw, roll = fase_corpo(phi)
    # pelve: yaw em volta do vertical; + = vira para a esquerda dele (quadril esq. à frente quando a perna esq. está à frente)
    # quadril esquerdo (+X) à frente (−Y) = rotação de −yaw em volta de Z? (+X → −Y é rotação de −90° em Z) → usar −yaw
    Rp = rot3(UP, -yaw) @ rot3(FWD, roll) @ rot3(RIGHT, -PAR["PEL_TILT"])
    h0 = H0("Hips"); hn = h0 + Vector((lat, 0, z0 + z))
    setRot("Hips", Rp, hn)
    # coluna: desfaz a queda da pelve e gira ao contrário; inclina o tronco à frente
    alvo_tr = rot3(UP, yaw * PAR["TR_YAW"]) @ rot3(RIGHT, -PAR["TR_LEAN"])
    atual = Rp
    for i, b in enumerate(("Spine", "Spine1", "Spine2")):
        Rb = Wm(b).to_3x3().normalized() @ R0(b).to_3x3().inverted()
        falta = alvo_tr @ Rb.inverted()
        q = falta.to_quaternion(); q = Quaternion().slerp(q, 1.0 / (3 - i))
        setRot(b, q.to_matrix() @ Rb)
    # cabeça: olha à frente, nivelada, com um aceno leve no passo
    alvo_cab = rot3(RIGHT, PAR["NOD"] * math.cos(2 * 2 * math.pi * (phi - 0.05)))
    for i, b in enumerate(("Neck", "Head")):
        Rb = Wm(b).to_3x3().normalized() @ R0(b).to_3x3().inverted()
        q = (alvo_cab @ Rb.inverted()).to_quaternion(); q = Quaternion().slerp(q, 0.5 if i == 0 else 1.0)
        setRot(b, q.to_matrix() @ Rb)
    # pernas
    info = {}
    for l, pe in pes.items():
        f = (phi - (0.0 if l == "Left" else 0.5)) % 1.0
        hip = Pw(l + "UpLeg"); F = pe.F(f, hip); A = F @ pe.a0
        knee, sv, n, falta = ik(hip, A, F.to_3x3() @ FWD, l)
        k0 = H0(l + "Leg")
        Rt = base(knee - hip, n) @ base(k0 - H0(l + "UpLeg"), RIGHT).inverted()
        setRot(l + "UpLeg", Rt, hip)
        kn = Pw(l + "Leg")
        Rs = base(A - kn, n) @ base(pe.a0 - k0, RIGHT).inverted()
        setRot(l + "Leg", Rs)
        setRot(l + "Foot", F.to_3x3())
        setRot(l + "ToeBase", pe.Rz @ rot3(RIGHT, pe.toe(f)))
        info[l] = dict(falta_mm=falta * 1000, f=f)
    # braços: oposição às pernas (φ=0 perna esquerda à frente → braço direito à frente)
    Rtr = Wm("Spine2").to_3x3().normalized() @ R0("Spine2").to_3x3().inverted()
    up_t, fw_t, rt_t = Rtr @ UP, Rtr @ FWD, Rtr @ RIGHT
    for l in ("Left", "Right"):
        sgn = 1.0 if l == "Right" else -1.0
        c = math.cos(2 * math.pi * (phi - PAR["OMB_LAG"]))
        flex = PAR["OMB0"] + sgn * PAR["OMB"] * c
        cot = PAR["COT"] + PAR["COT_A"] * (sgn * c)
        out = rt_t if l == "Right" else -rt_t
        dwn = -up_t
        du = (rot3(dwn.cross(out), PAR["ABD"]) @ dwn)
        du = (rot3(du.cross(fw_t), flex) @ du).normalized()
        sh = Pw(l + "Arm"); e0 = H0(l + "ForeArm"); w0 = H0(l + "Hand"); la = (e0 - H0(l + "Arm")).length
        dir0 = (e0 - H0(l + "Arm")).normalized()
        # referência de giro do braço: a frente do tronco (o "lado da frente" do braço continua à frente)
        Ra = base(du, fw_t) @ base(dir0, FWD).inverted()
        setRot(l + "Arm", Ra, sh)
        el = Pw(l + "ForeArm")
        hinge = du.cross(fw_t).normalized()                  # dobra o cotovelo para a frente (para a palma)
        df = (rot3(hinge, cot) @ du).normalized()
        dirf0 = (w0 - e0).normalized()
        # antebraço: só a dobra do cotovelo em volta da dobradiça, a partir do braço (sem giro novo no eixo)
        Rua = Wm(l + "Arm").to_3x3().normalized() @ R0(l + "Arm").to_3x3().inverted()
        cur = (Rua @ dirf0).normalized()
        q = cur.rotation_difference(df)
        setRot(l + "ForeArm", q.to_matrix() @ Rua, el)
        Rfa = Wm(l + "ForeArm").to_3x3().normalized() @ R0(l + "ForeArm").to_3x3().inverted()
        setRot(l + "Hand", rot3(hinge, 8.0) @ Rfa)        # mão solta, punho levemente dobrado
    return info

def curvas(a):
    out = []
    for ly in getattr(a, "layers", []):
        for st in ly.strips:
            for cb in st.channelbags: out += list(cb.fcurves)
    if not out and hasattr(a, "fcurves"): out = list(a.fcurves)
    return out

def _sola_min(T, idx, pontos=False):
    dg = bpy.context.evaluated_depsgraph_get(); ev = T.evaluated_get(dg); me = ev.to_mesh(); M = T.matrix_world
    vs = {l: [(i, M @ me.vertices[i].co) for i in ix] for l, ix in idx.items()}; ev.to_mesh_clear()
    out = {l: min(p.z for i, p in v) for l, v in vs.items()}
    return (out, vs) if pontos else out

def medir_dip(pes, N, z0, dedos):
    """Rolando na bola do pé (dedos chapados) a malha do tênis entre o pé e os dedos afunda no chão (mistura dos pesos):
    mede, em cada quadro do apoio com o calcanhar subindo, quanto a sola fica abaixo de 0,5 mm → tabela θ → afundamento
    (o pé sobe isso, só na vertical: o ponto que encosta não anda)."""
    T = bpy.data.objects["Tenis_T2_M_unity"]; grp = {g.index: g.name for g in T.vertex_groups}; idx = {"Left": [], "Right": []}
    for v in T.data.vertices:
        if v.groups:
            n = grp[max(v.groups, key=lambda x: x.weight).group]
            for l in idx:
                if n.startswith(l): idx[l].append(v.index)
    for pe in pes.values(): pe.dip_tab = None; pe.corr_tab = None
    pares = {l: [(0.0, 0.0)] for l in pes}; quadros = {l: [] for l in pes}
    for i in range(N):
        phi = i / N; pose(phi, pes, z0, dedos); zm, vz = _sola_min(T, idx, True)
        for l, pe in pes.items():
            f = (phi - (0.0 if l == "Left" else 0.5)) % 1.0
            if f <= PAR["BETA"] and pe.theta(f) < 0: pares[l].append((pe.theta(f), max(0.0, 0.0005 - zm[l])))
            if f <= PAR["BETA"] and f >= PAR["FF"]: quadros[l].append((f, pe.theta(f), vz[l]))
    for l, pe in pes.items():
        t = sorted(pares[l], key=lambda x: -x[0]); m = 0.0; out = []
        for th, d in t: m = max(m, d); out.append((th, m))
        if out[-1][0] > -PAR["TOE_MAX"]: out.append((-PAR["TOE_MAX"] - 1, out[-1][1] + (out[-1][1] - out[-2][1]) if len(out) > 1 else out[-1][1]))
        pe.dip_tab = out
        # o vértice da dobra (o mais baixo no fim do apoio): quanto ele andaria no mundo desde o pé chapado → volta isso
        q = sorted(quadros[l]); vtx = min(q[-1][2], key=lambda kv: kv[1].z)[0]
        ref = None; ct = [(0.0, Vector((0, 0, 0)))]
        for f, th, vs in q:
            w = dict(vs)[vtx] + FWD * pe.S * f; w = Vector((w.x, w.y, 0))       # mundo = no lugar + chão andando
            if th >= 0: ref = w; continue
            if ref is not None: ct.append((th, -(w - ref)))
        ct.sort(key=lambda x: -x[0]); pe.corr_tab = ct + [(-PAR["TOE_MAX"] - 1, ct[-1][1].copy())]
    return {l: [(round(a, 1), round(b * 1000, 1)) for a, b in pe.dip_tab[::3]] for l, pe in pes.items()}

def chaves(f, ossos):
    for b in ossos:
        pb = G.pose.bones[b]; pb.keyframe_insert("location", frame=f); pb.keyframe_insert("rotation_quaternion", frame=f)

def altura_quadril(pes, N, dz0):
    """a maior altura do quadril (m, em relação ao repouso) em que nenhum joelho de apoio/balanço fica mais reto que KNEE_MIN."""
    P = PAR
    lt = (H0("LeftLeg") - H0("LeftUpLeg")).length; ls = (H0("LeftFoot") - H0("LeftLeg")).length
    km = math.radians(P["KNEE_MIN"]); dmax = math.sqrt(lt * lt + ls * ls + 2 * lt * ls * math.cos(km))
    dmax_bal = math.sqrt(lt * lt + ls * ls + 2 * lt * ls * math.cos(math.radians(P["KNEE_MIN_BAL"])))   # fim do balanço: perna quase reta
    lo, hi = -0.25, dz0 + 0.02
    for _ in range(22):
        mid = (lo + hi) / 2; ok = True
        for i in range(N):
            phi = i / N; z, lat, yaw, roll = fase_corpo(phi)
            Rp = rot3(UP, -yaw) @ rot3(FWD, roll) @ rot3(RIGHT, -P["PEL_TILT"])
            h0 = H0("Hips"); hn = h0 + Vector((lat, 0, mid + z))
            for l, pe in pes.items():
                hip = hn + Rp @ (H0(l + "UpLeg") - h0)
                f = (phi - (0.0 if l == "Left" else 0.5)) % 1.0; A = pe.A(f)
                if (A - hip).length > (dmax if f <= P["BETA"] else dmax_bal): ok = False; break
            if not ok: break
        if ok: lo = mid
        else: hi = mid
    return lo

def explorar(combos):
    """[(dict de PAR), ...] → altura do quadril (mm) de cada combinação (só conta, nada é gravado)."""
    geo, zmin = repouso(); dz0 = -zmin + 0.0005; out = []; guard = dict(PAR)
    for c in combos:
        PAR.update(c); N = PAR["N"]; S = PAR["V"] * N / PAR["FPS"]
        pes = {l: Pe(l, geo, dz0, S) for l in ("Left", "Right")}
        out.append((c, round((altura_quadril(pes, N, dz0) - dz0) * 1000, 1)))
        PAR.clear(); PAR.update(guard)
    return out

def angulos_ciclo(pes, N, z0):
    """sem mexer no esqueleto: IK analítico do ciclo → (ext. máx do quadril, flex. máx do quadril, joelho máx, joelho no meio do apoio),
    graus, no referencial da pelve (como o biomecanica.py)."""
    P = PAR; lt = (H0("LeftLeg") - H0("LeftUpLeg")).length; ls = (H0("LeftFoot") - H0("LeftLeg")).length
    ext = flex = jmax = 0.0; jmid = 0.0; h0 = H0("Hips"); tz = [99.0, -99.0]
    rest_tz = math.degrees((H0("LeftFoot") - H0("LeftLeg")).angle(H0("LeftToeBase") - H0("LeftFoot")))
    for i in range(N):
        phi = i / N; z, lat, yaw, roll = fase_corpo(phi)
        Rp = rot3(UP, -yaw) @ rot3(FWD, roll) @ rot3(RIGHT, -P["PEL_TILT"]); hn = h0 + Vector((lat, 0, z0 + z))
        fp = Rp @ FWD; upp = Rp @ UP
        for l, pe in pes.items():
            f = (phi - (0.0 if l == "Left" else 0.5)) % 1.0
            hip = hn + Rp @ (H0(l + "UpLeg") - h0); F = pe.F(f, hip); A = F @ pe.a0
            knee, sv, n, falta = ik(hip, A, F.to_3x3() @ FWD, l); t = (knee - hip).normalized()
            a = math.degrees(math.atan2(t.dot(fp), -t.dot(upp))); ext = min(ext, a); flex = max(flex, a)
            j = math.degrees(t.angle(sv)); jmax = max(jmax, j)
            tq = tz_de(sv, F.to_3x3(), pe); tz[0] = min(tz[0], tq); tz[1] = max(tz[1], tq)
            if abs(f - P["U_MID"]) < 0.5 / N + 1e-9: jmid = max(jmid, j)
    return ext, flex, jmax, jmid, tz

def explorar2(combos):
    geo, zmin = repouso(); dz0 = -zmin + 0.0005; out = []; guard = dict(PAR)
    for c in combos:
        PAR.update(c); N = PAR["N"]; S = PAR["V"] * N / PAR["FPS"]
        pes = {l: Pe(l, geo, dz0, S) for l in ("Left", "Right")}
        global ZTAB
        ZTAB = None; z0 = altura_quadril(pes, N, dz0); preparar_pes(pes, z0)
        for _ in range(4):
            for pe in pes.values(): pe.calc_tab()
            zi = calc_ztab(pes, N); z0 = 0.0; preparar_pes(pes, z0)
        e, fl, jm, jmid, tz = angulos_ciclo(pes, N, z0)
        out.append((c, dict(quadril_mm=(round((zi["min_mm"] - dz0 * 1000), 1), round((zi["max_mm"] - dz0 * 1000), 1)), ext=round(e, 1), flex=round(fl, 1), joelho_max=round(jm, 1), joelho_meio=round(jmid, 1),
                            tornozelo=(round(tz[0], 1), round(tz[1], 1)))))
        PAR.clear(); PAR.update(guard); ZTAB = None
    return out

def gerar(q0=0):
    P = PAR; sc.render.fps = P["FPS"]; sc.render.fps_base = 1.0
    E = bpy.data.objects.get("Esteira")
    if E: E.animation_data_clear(); E.location = (0, 0, 0); upd()          # gera no lugar (a prévia anda depois: montar.preview)
    N = P["N"]; S = P["V"] * N / P["FPS"]
    geo, zmin = repouso()
    dz0 = -zmin + 0.0005                                # sola do tênis 0,5 mm acima do chão no pé chapado
    pes = {l: Pe(l, geo, dz0, S) for l in ("Left", "Right")}
    # dedos (e o resto que não é calculado) vêm do andar aprovado antigo (andar_natural, quadro 0): mão relaxada
    dedos = {}
    an = bpy.data.actions.get("andar_natural")
    if an:
        G.animation_data.action = an
        if G.animation_data.action_slot is None and len(an.slots): G.animation_data.action_slot = an.slots[0]
        sc.frame_set(0); upd()
        for pb in G.pose.bones:
            if any(k in pb.name for k in ("HandThumb", "HandIndex", "HandMiddle", "HandRing", "HandPinky")): dedos[pb.name] = pb.matrix_basis.copy()
        G.animation_data.action = None
    global ZTAB
    ZTAB = None
    z0 = altura_quadril(pes, N, dz0) - P.get("DROP", 0.0); preparar_pes(pes, z0)
    zinfo = None
    for _ in range(4):   # calcanhar (tornozelo ≥ TZ_MIN) ↔ altura do quadril (joelho de apoio no perfil): refaz até assentar
        for pe in pes.values(): pe.calc_tab()
        zinfo = calc_ztab(pes, N); z0 = 0.0; preparar_pes(pes, z0)
    # ação
    if ACAO in bpy.data.actions: bpy.data.actions.remove(bpy.data.actions[ACAO])
    a = bpy.data.actions.new(ACAO); a.use_fake_user = True
    G.animation_data.action = a
    ossos = [pb.name for pb in G.pose.bones if pb.name in ("Root", "Hips", "Spine", "Spine1", "Spine2", "Neck", "Head") or
             any(pb.name == l + b for l in ("Left", "Right") for b in ("UpLeg", "Leg", "Foot", "ToeBase", "Shoulder", "Arm", "ForeArm", "Hand"))] + list(dedos)
    dips = medir_dip(pes, N, z0, dedos)
    for _ in range(3):   # o pé que subiu mudou o alcance: refaz a altura do quadril
        for pe in pes.values(): pe.calc_tab()
        zinfo = calc_ztab(pes, N); preparar_pes(pes, z0)
    for pe in pes.values(): pe.calc_tab()   # termina com o calcanhar calculado no quadril final
    preparar_pes(pes, z0)
    falta = 0.0
    for i in range(N + 1):
        phi = (i % N) / N
        info = pose(phi, pes, z0, dedos)
        falta = max(falta, max(v["falta_mm"] for v in info.values()))
        chaves(q0 + i, ossos)
    for fc in curvas(a):
        for k in fc.keyframe_points: k.interpolation = 'LINEAR'
    a["q0"] = q0; a["n"] = N; a["vel"] = P["V"]; a["passada_m"] = S
    a.use_frame_range = True; a.frame_start = q0; a.frame_end = q0 + N; a.use_cyclic = True
    return dict(acao=ACAO, N=N, fps=P["FPS"], dur=N / P["FPS"], passada_m=round(S, 4), passo_m=round(S / 2, 4),
                cadencia_passos_s=round(2 * P["FPS"] / N, 3), dz0_mm=round(dz0 * 1000, 2), z0_quadril_mm=round(z0 * 1000, 1),
                ik_faltou_mm=round(falta, 2), quadril=zinfo, afundamento_sola_mm=dips)
