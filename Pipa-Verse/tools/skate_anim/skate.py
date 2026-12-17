# SKATE (14/10/2026) — animações do skatista roteirizadas por ÂNGULOS ARTICULARES (mesmo método do futebol2.py aprovado em 13/10),
# com o skate real do pacote (Skate, 0,81 m, medido em setup_skate2.py) embaixo dos pés. Base regular: pé esquerdo no nose (parafusos
# da frente), pé direito nos parafusos de trás/tail; peito para o lado dos dedos (FWD do corpo) e o nose para a esquerda do corpo.
# Postura atlética (lei 13/10): joelhos 30–45°, tronco 15–25° à frente, braços afastados, cabeça erguida olhando para onde vai.
# Conferências dentro: Biomecanica (todas as juntas), tornozelo (−20…35), pés na MALHA do shape (sola a ≤ 8 mm), tremor, fotos.
# Ações: sk_deslizar, sk_remar, sk_curva, sk_ollie, sk_frear_descer, sk_subir  (ACAO = nome; 'todas' gera as seis).
import bpy, math, os, bmesh
from mathutils import Vector, Quaternion, Matrix
from mathutils.bvhtree import BVHTree
ACAO = globals().get("ACAO", "sk_deslizar")
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\skate_anim\skate_base.py", encoding="utf-8").read())

# ---------------------------------------------------------------- o skate (medidas de setup_skate2.py, raiz na origem)
SK = bpy.data.objects['Skate']
for _n in ('Bola', 'Celular', 'Lata'):
    if bpy.data.objects.get(_n): bpy.data.objects[_n].hide_set(True); bpy.data.objects[_n].hide_render = True
if SK.animation_data: SK.animation_data_clear()
if 'SK_M0' not in SK: SK['SK_M0'] = [list(r) for r in SK.matrix_world]
M0 = Matrix(SK['SK_M0'])                               # raiz no chão de referência: rodas em z=−0,011, nose em −Y, largura em X
SK_C = Vector((-0.079, -0.023, 0.0))                    # centro do shape (na medição)
Z_RODA = 0.011                                         # fundo das rodas abaixo da raiz
Y_PF, Y_PT, Y_TAIL, Y_NOSE = -0.19, 0.19, 0.33, -0.39  # parafusos da frente/trás, tail, nose (eixo longo, nose −Y)
Y_RODA_T, Y_RODA_F = 0.214, -0.230
TOPO_PF, TOPO_TAIL = 0.059, 0.072                      # topo do shape sobre os parafusos e no tail (acima da raiz)
PHI = math.atan2(-RIGHT.x, RIGHT.y)                    # Rz(PHI): +Y do shape → RIGHT do corpo (nose para a esquerda do corpo)
TOPO_CHAO = Z_RODA + TOPO_PF                           # topo do shape acima do chão = 7,0 cm


def deck_M(h=0.0, pitch=0.0, roll=0.0, pivot_y=Y_RODA_T, desloc=Vector((0, 0, 0))):
    """Matriz mundo do skate: centro do shape em ORIG+desloc, rodas no chão (+h), pitch (+ = nose sobe) em volta do contato da
    roda de trás (ou do tail, pivot_y), roll (+ = lado dos dedos/FWD desce) em volta da linha do chão."""
    pv = Vector((0.0, pivot_y - SK_C.y, -Z_RODA))
    Rt = Matrix.Translation(pv) @ Matrix.Rotation(-rad(pitch), 4, 'X') @ Matrix.Translation(-pv) @ Matrix.Translation(Vector((0, 0, -Z_RODA))) @ Matrix.Rotation(rad(roll), 4, 'Y') @ Matrix.Translation(Vector((0, 0, Z_RODA)))
    return Matrix.Translation(Vector((ORIG.x, ORIG.y, CHAO + Z_RODA + h)) + desloc) @ Matrix.Rotation(PHI, 4, 'Z') @ Rt @ Matrix.Translation(-SK_C) @ M0   # h: skate no ar (ollie)


def por_deck(M):
    SK.matrix_world = M; upd()


def deck_pt(M, y, z, x=0.0):
    """Ponto do shape (coordenadas da medição: x largura, y eixo longo, z altura) no mundo."""
    return M @ M0.inverted() @ Vector((SK_C.x + x, y, z))


def deck_R(M): return (M @ M0.inverted()).to_3x3().normalized()


X_PE = 0.045                                            # tornozelo recuado para o lado dos calcanhares: pé centrado na largura do shape
def pe_no_deck(l, M, y, yaw_g, x=X_PE, topo=None):
    """Pé do lado l em cima do shape no ponto (x, y) do eixo longo: sola na malha, pé virado yaw_g (0 = apontando FWD, atravessado
    no shape; − = virado para o nose), inclinado com o shape (pitch/roll)."""
    R = deck_R(M) @ Matrix.Rotation(-PHI, 3, 'Z'); topo = TOPO_PF if topo is None else topo   # só pitch/roll do shape (sem o yaw que o alinha ao corpo)
    anc = deck_pt(M, y, topo, x)                                      # ponto do topo do shape embaixo do tornozelo
    fora = RIGHT if l == 'Right' else -RIGHT
    qy = Quaternion(UP, rad(-yaw_g)); polo_dir = Quaternion(UP, rad(-yaw_g * 0.6)) @ (FWD * 0.6)   # o joelho acompanha o pé virado
    ponta = anc + R @ (UP * ANK0[l] + qy @ PE0[l])                    # ponta do pé fica no shape; o calcanhar pode levantar
    calc = 0.0; e = 0.0
    for _ in range(3):
        # calcanhar levantado 'calc' graus: o tornozelo gira em volta da ponta (como no pe_apoio do futebol)
        qp = Quaternion(qy @ RIGHT, rad(calc) * SINAL_PLANTAR)
        torn = ponta - R @ (qp @ (qy @ PE0[l]))
        e = ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', torn, PH(l + 'UpLeg') + polo_dir + fora * 0.08 + UP * 0.2)
        m = P[l + 'Foot'].matrix.copy(); r = (R @ qp.to_matrix() @ qy.to_matrix() @ RF[l]).to_4x4(); r.translation = m.translation; P[l + 'Foot'].matrix = r; upd()
        d = torn_real(l)                                              # − = ponta para cima (dorsiflexão)
        novo = min(max(0.0, calc + (-12.0 - d)), 45.0)                # canela inclinada demais → calcanhar sobe (contínuo, sem liga/desliga)
        if abs(novo - calc) < 0.3: break
        calc = novo
    return e


def pe_no_chao(l, ponto, yaw_g=0.0, alt=0.0, calcanhar=0.0):
    """Pé no chão (ou alt acima dele) no ponto do mundo (xy), virado yaw_g; o joelho aponta para onde o pé aponta (perna inteira
    girada com o pé, como na remada com a pelve de frente)."""
    p = Vector((ponto.x, ponto.y, CHAO + alt))
    fora = RIGHT if l == 'Right' else -RIGHT
    qy = Quaternion(UP, rad(-yaw_g)); qp = Quaternion(qy @ RIGHT, rad(calcanhar) * SINAL_PLANTAR)
    torn = (p + UP * ANK0[l] + PE0[l]) - (qp @ qy) @ PE0[l]
    polo = PH(l + 'UpLeg') + qy @ (FWD * 0.6) + qy @ (fora * 0.08) + UP * 0.2
    e = ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', torn, polo)
    m = P[l + 'Foot'].matrix.copy(); r = ((qp @ qy).to_matrix() @ RF[l]).to_4x4(); r.translation = m.translation; P[l + 'Foot'].matrix = r; upd()
    return e


def hips_para_joelho(centro_xy, joelho_alvo, l='Right', tilt=0.0, yaw=0.0, plat=0.0, pes=None, z_ini=None, z_extra=0.0):
    """Põe a pelve sobre centro_xy e acha a altura em que o joelho do lado l fica com joelho_alvo graus, com os pés onde 'pes' manda
    (função que replanta os dois pés). 3 iterações de secante."""
    z = z_ini if z_ini is not None else CHAO + H0 - 0.10
    if CUR_F in Z_FORCADO: z = Z_FORCADO[CUR_F]
    def aplicar(zz):
        m = P['Hips'].matrix.copy(); m.translation = W.inverted() @ Vector((centro_xy.x, centro_xy.y, zz)); P['Hips'].matrix = m; upd()
        P['Hips'].rotation_quaternion = (1, 0, 0, 0); upd()
        girar_em(P['Hips'], UP, rad(-yaw)); girar_em(P['Hips'], RIGHT, rad(-tilt)); girar_em(P['Hips'], FWD, rad(-plat))
        pes()
        return bio.medir()[l + '_joelho_flex']
    if CUR_F in Z_FORCADO: k = aplicar(z); Z_ACHADO[CUR_F] = z; return k
    z0, z1 = z, z - 0.04; k0 = aplicar(z0); k1 = aplicar(z1)
    for _ in range(8):
        if abs(k1 - k0) < 1e-3 or abs(k1 - joelho_alvo) < 0.15: break
        z2 = z1 + (joelho_alvo - k1) * (z1 - z0) / (k1 - k0); z2 = max(CHAO + 0.45, min(CHAO + H0 + 0.05 + z_extra, z2))   # z_extra: apoio levantado (skate no ar)
        z0, k0, z1 = z1, k1, z2; k1 = aplicar(z1)
    Z_ACHADO[CUR_F] = z1
    return k1


def bracos(bl, br):
    braco_fk('Left', bl[0], bl[1], bl[2] + 12); braco_fk('Right', br[0], br[1], br[2] + 12); dedos_relaxados()   # cotovelos sempre dobrados


TRAVEL = -RIGHT                                        # para onde o skate anda (nose)
CUR_F = -1; Z_FORCADO = {}; Z_ACHADO = {}                # 2ª passada: altura da pelve suavizada (tira o tremor do solucionador)
def cabeca(f, d, dir_extra=None):
    alvo = (TRAVEL * 1.0 + FWD * 0.35 + UP * -0.05) if dir_extra is None else dir_extra
    olhar(alvo)


# ================================================================ roteiros (quadro, valores) — Catmull-Rom
# deslizar: 60 q em laço, respiração/balanço; joelhos 30–36, tronco 16–20 à frente, 24° girado para o nose, braços abertos
DE = dict(N=60, laco=True, fotos=(0, 15, 30, 45),
          joelho=[(0, 32), (15, 36), (30, 32), (45, 29), (60, 32)], tronco_flex=[(0, 17), (30, 20), (60, 17)], tronco_rot=[(0, 24), (30, 20), (60, 24)],
          tronco_lat=[(0, 0), (15, 2), (45, -2), (60, 0)], pelve_yaw=[(0, 10), (30, 6), (60, 10)], peso=[(0, 0.0), (15, -0.02), (45, 0.02), (60, 0.0)],
          bL=[(0, 20, 32, 30), (30, 26, 36, 36), (60, 20, 32, 30)], bR=[(0, 10, 30, 28), (30, 16, 34, 32), (60, 10, 30, 28)],
          yawF=-32, yawT=-8)
# remar: 40 q em laço; q0–10 empurra (pé direito no chão, do nose para trás), q10–30 volta pelo ar, q30–40 pousa e arma
RE = dict(N=40, laco=True, fotos=(0, 5, 10, 16, 24, 32),
          s=[(0, -0.20), (7, 0.02), (10, 0.05), (14, 0.04), (22, 0.00), (30, -0.18), (34, -0.20), (40, -0.20)],          # ao longo do deck (+ = para trás)
          alt=[(0, 0.0), (7, 0.0), (10, 0.06), (13, 0.11), (22, 0.14), (30, 0.05), (33, 0.0), (40, 0.0)],
          lat=[(0, 0.24), (10, 0.24), (22, 0.17), (34, 0.24), (40, 0.24)],                                    # para o lado dos dedos (FWD)
          joelho=[(0, 40), (6, 58), (10, 70), (20, 50), (30, 42), (40, 40)],                                  # perna da frente (esq.): baixa no fim do empurrão (perna de trás nunca reta)
          tronco_flex=[(0, 20), (10, 26), (22, 20), (40, 20)], tronco_rot=[(0, -6), (10, -2), (24, -6), (40, -6)], tronco_lat=[(0, 2), (10, -3), (24, 2), (40, 2)],
          pelve_yaw=[(0, -72), (10, -70), (24, -74), (40, -72)], peso=[(0, -0.02), (10, -0.04), (24, -0.02), (40, -0.02)],
          bL=[(0, 30, 34, 40), (10, 44, 36, 48), (24, 24, 32, 36), (40, 30, 34, 40)], bR=[(0, 10, 32, 30), (10, -10, 34, 26), (24, 18, 32, 34), (40, 10, 32, 30)],
          yawF=-78, yawT=-8, yawP=-84, calc=[(0, 0), (8, 4), (10, 14), (13, 25), (22, 10), (30, 0), (40, 0)])
# curva frontside: 40 q em laço; o shape rola 14° para o lado dos dedos e o corpo vai junto (quadril para FWD), joelhos 40
CU = dict(N=40, laco=True, fotos=(0, 10, 20, 30),
          roll=[(0, 0), (10, 14), (20, 14), (30, 4), (40, 0)], peso_fwd=[(0, 0.0), (10, 0.09), (20, 0.09), (30, 0.03), (40, 0.0)],
          joelho=[(0, 32), (10, 42), (20, 44), (30, 36), (40, 32)], tronco_flex=[(0, 17), (10, 24), (20, 24), (30, 18), (40, 17)],
          tronco_rot=[(0, 24), (10, 34), (20, 34), (30, 26), (40, 24)], tronco_lat=[(0, 0), (10, -6), (20, -6), (30, -2), (40, 0)],
          pelve_yaw=[(0, 10), (10, 18), (20, 18), (40, 10)], peso=[(0, 0.0), (10, -0.03), (20, -0.03), (40, 0.0)],
          bL=[(0, 20, 32, 30), (10, 50, 40, 20), (20, 50, 40, 20), (40, 20, 32, 30)], bR=[(0, 10, 30, 28), (10, -20, 40, 24), (20, -20, 40, 24), (40, 10, 30, 28)],
          yawF=-32, yawT=-8)
# ollie: 45 q; q0–10 agacha (joelhos 70), q10–13 bate o tail (pitch 24°, nose sobe), q13–29 voo (0,35 m, shape nivela no pico,
# pernas recolhem 95°), q29 pousa, q29–36 amortece (joelhos 72), q36–45 volta à base
OL = dict(N=45, laco=False, fotos=(0, 10, 13, 17, 21, 25, 29, 36, 44), voo=(13, 29), h_max=0.35,
          pitch=[(0, 0), (9, 0), (11, 9), (14, 24), (17, 15), (21, 0), (25, -4), (29, 0), (45, 0)],
          joelho=[(0, 32), (6, 55), (10, 70), (13, 42), (17, 72), (21, 90), (25, 72), (29, 50), (33, 70), (38, 50), (45, 32)],
          tronco_flex=[(0, 17), (10, 34), (13, 29), (17, 29), (21, 30), (29, 24), (33, 34), (45, 17)], tronco_rot=[(0, 24), (10, 14), (21, 10), (45, 24)], tronco_lat=[(0, 0), (45, 0)],
          pelve_yaw=[(0, 10), (10, 4), (21, 0), (45, 10)], peso=[(0, 0.0), (10, 0.06), (13, 0.04), (21, -0.02), (29, 0.0), (45, 0.0)],
          bL=[(0, 20, 32, 30), (10, -30, 30, 20), (12, 10, 36, 20), (14, 40, 40, 20), (21, 70, 50, 30), (29, 40, 40, 30), (33, 20, 30, 40), (45, 20, 32, 30)],
          bR=[(0, 10, 30, 28), (10, -40, 30, 20), (12, 0, 38, 20), (14, 30, 44, 20), (21, 60, 56, 30), (29, 30, 40, 30), (33, 10, 30, 40), (45, 10, 30, 28)],
          yawF=-32, yawT=-8, pe_tras_y=[(0, Y_PT), (6, 0.26), (10, 0.31), (29, 0.31), (36, 0.26), (45, Y_PT)],
          pop=(10, 16), joelho_tras=[(10, 62), (11, 48), (12, 32), (13, 20), (14, 22), (15, 32), (16, 48)])   # no pop a pelve é resolvida pela perna de TRÁS (estica empurrando o tail)
# frear e descer: 50 q; q0–8 pé de trás sai do tail e vai ao chão ao lado, q8–24 arrasta a sola (freio), q24–34 pé da frente desce,
# q34–50 fica em pé ao lado do skate (lado dos dedos)
FR = dict(N=50, laco=False, fotos=(0, 8, 16, 24, 30, 36, 50),
          s=[(0, Y_PT), (8, 0.12), (24, 0.12), (50, 0.12)], alt=[(0, 0.0), (4, 0.09), (8, 0.0), (50, 0.0)], lat=[(0, 0.0), (8, 0.30), (50, 0.30)],
          sF=[(0, Y_PF), (24, Y_PF), (30, -0.18), (36, -0.14), (50, -0.14)], altF=[(0, 0.0), (24, 0.0), (30, 0.10), (36, 0.0), (50, 0.0)], latF=[(0, 0.0), (24, 0.0), (36, 0.32), (50, 0.32)],
          joelho=[(0, 32), (8, 40), (16, 40), (24, 36), (34, 24), (42, 12), (50, 10)],
          tronco_flex=[(0, 17), (8, 24), (24, 22), (34, 12), (50, 4)], tronco_rot=[(0, 24), (8, 16), (24, 10), (34, 4), (50, 0)], tronco_lat=[(0, 0), (8, -4), (24, -4), (50, 0)],
          pelve_yaw=[(0, 10), (8, 4), (34, 0), (50, 0)], peso=[(0, 0.0), (8, -0.08), (24, -0.08), (34, 0.0), (50, 0.0)],
          bL=[(0, 20, 32, 30), (8, 36, 36, 36), (24, 30, 34, 36), (34, 16, 26, 30), (50, 8, 14, 16)], bR=[(0, 10, 30, 28), (8, 4, 40, 36), (24, 0, 36, 30), (34, 6, 26, 28), (50, 8, 14, 16)],
          yawF=-32, yawT=-8, chao_T=8, chao_F=34)
# subir: 45 q; q0 em pé ao lado (lado dos dedos), q0–12 pé esquerdo sobe nos parafusos da frente, q12–24 pé direito dá um
# empurrão curto no chão, q24–36 vai para os parafusos de trás, q36–45 assenta na base de deslizar
SU = dict(N=45, laco=False, fotos=(0, 8, 12, 18, 24, 30, 36, 44),
          sF=[(0, -0.14), (4, -0.16), (12, Y_PF), (45, Y_PF)], altF=[(0, 0.0), (6, 0.12), (12, 0.0), (45, 0.0)], latF=[(0, 0.32), (12, 0.0), (45, 0.0)],
          s=[(0, 0.12), (12, 0.12), (16, -0.10), (24, 0.42), (28, 0.42), (36, Y_PT), (45, Y_PT)], alt=[(0, 0.0), (12, 0.0), (14, 0.06), (16, 0.0), (24, 0.0), (28, 0.12), (36, 0.0), (45, 0.0)],
          lat=[(0, 0.30), (24, 0.30), (36, 0.0), (45, 0.0)],
          joelho=[(0, 10), (6, 20), (12, 34), (18, 42), (24, 46), (36, 36), (45, 32)],
          tronco_flex=[(0, 4), (12, 16), (24, 24), (36, 18), (45, 17)], tronco_rot=[(0, 0), (12, 14), (24, 14), (36, 22), (45, 24)], tronco_lat=[(0, 0), (12, -3), (24, -4), (36, 0), (45, 0)],
          pelve_yaw=[(0, 0), (12, 30), (24, 40), (36, 14), (45, 10)], peso=[(0, 0.0), (12, -0.06), (24, -0.05), (36, 0.0), (45, 0.0)],
          bL=[(0, 8, 14, 16), (12, 24, 30, 30), (24, 44, 36, 48), (36, 26, 34, 32), (45, 20, 32, 30)], bR=[(0, 8, 14, 16), (12, 10, 28, 26), (24, -10, 34, 26), (36, 14, 32, 30), (45, 10, 30, 28)],
          yawF=-32, yawT=-8, chao_T=24)


def comum(f, d, M, peso_lat, peso_fwd=0.0, joelho_lado='Left'):
    """Pelve, tronco, cabeça e braços a partir das chaves; devolve o centro xy da pelve."""
    c = ORIG + RIGHT * cr(d['peso'], f) * ESC + FWD * (peso_fwd * ESC)
    return c


def pose_deslizar(f, d, extra=None):
    M = deck_M(); por_deck(M); zerar()
    pes = lambda: (pe_no_deck('Left', M, Y_PF, d['yawF']), pe_no_deck('Right', M, Y_PT, d['yawT']))
    hips_para_joelho(ORIG - FWD * (X_PE * 0.8) + RIGHT * (cr(d['peso'], f) * ESC), cr(d['joelho'], f), 'Left', yaw=cr(d['pelve_yaw'], f), pes=pes)
    tronco(cr(d['tronco_flex'], f), cr(d['tronco_lat'], f), cr(d['tronco_rot'], f)); cabeca(f, d)
    bracos(tuple(cr(d['bL'], f, i) for i in (1, 2, 3)), tuple(cr(d['bR'], f, i) for i in (1, 2, 3)))
    return 0.0


def pose_curva(f, d, extra=None):
    M = deck_M(roll=cr(d['roll'], f)); por_deck(M); zerar()
    pes = lambda: (pe_no_deck('Left', M, Y_PF, d['yawF']), pe_no_deck('Right', M, Y_PT, d['yawT']))
    hips_para_joelho(ORIG - FWD * (X_PE * 0.8) + RIGHT * (cr(d['peso'], f) * ESC) + FWD * (cr(d['peso_fwd'], f) * ESC), cr(d['joelho'], f), 'Left', yaw=cr(d['pelve_yaw'], f), plat=0.0, pes=pes)
    tronco(cr(d['tronco_flex'], f), cr(d['tronco_lat'], f), cr(d['tronco_rot'], f)); cabeca(f, d)
    bracos(tuple(cr(d['bL'], f, i) for i in (1, 2, 3)), tuple(cr(d['bR'], f, i) for i in (1, 2, 3)))
    return 0.0


def pose_remar(f, d, extra=None):
    M = deck_M(); por_deck(M); zerar()
    s, alt, lat = cr(d['s'], f), cr(d['alt'], f), cr(d['lat'], f)
    pt = ORIG + RIGHT * (s * ESC) + FWD * (lat * ESC)
    pes = lambda: (pe_no_deck('Left', M, Y_PF, d['yawF']), pe_no_chao('Right', pt, yaw_g=d['yawP'], alt=alt * ESC, calcanhar=cr(d['calc'], f)))
    hips_para_joelho(ORIG - FWD * (X_PE * 0.8) + RIGHT * (cr(d['peso'], f) * ESC) + FWD * (0.06 * ESC), cr(d['joelho'], f), 'Left', yaw=cr(d['pelve_yaw'], f), pes=pes)
    tronco(cr(d['tronco_flex'], f), cr(d['tronco_lat'], f), cr(d['tronco_rot'], f)); cabeca(f, d)
    bracos(tuple(cr(d['bL'], f, i) for i in (1, 2, 3)), tuple(cr(d['bR'], f, i) for i in (1, 2, 3)))
    return 0.0


def h_voo(f, d):
    a, b = d['voo']
    if f <= a or f >= b: return 0.0
    T = (b - a) / 30.0; t = (f - a) / 30.0; g = 8 * d['h_max'] / (T * T)        # gravidade que dá h_max no meio do voo
    h = (g * T / 2) * t - g * t * t / 2
    return h * ss((f - a) / 2.0) * ss((b - f) / 2.0)             # descola e pousa sem tranco (2 q), como no bunny hop aprovado


def pose_ollie(f, d, extra=None):
    h = h_voo(f, d); pitch = cr(d['pitch'], f)
    M = deck_M(h=h * ESC, pitch=pitch); por_deck(M); zerar()
    yT = cr(d['pe_tras_y'], f); topoT = TOPO_PF + (TOPO_TAIL - TOPO_PF) * max(0.0, (yT - Y_PT) / (Y_TAIL - Y_PT))
    pes = lambda: (pe_no_deck('Left', M, Y_PF, d['yawF']), pe_no_deck('Right', M, yT, d['yawT'], topo=topoT))
    a_, b_ = d['pop']; lado = 'Right' if a_ <= f <= b_ else 'Left'; alvo_j = cr(d['joelho_tras'], f) if lado == 'Right' else cr(d['joelho'], f)
    hips_para_joelho(ORIG - FWD * (X_PE * 0.8) + RIGHT * (cr(d['peso'], f) * ESC), alvo_j, lado, yaw=cr(d['pelve_yaw'], f), pes=pes, z_ini=CHAO + H0 - 0.12 + h * ESC, z_extra=h * ESC + 0.1)
    tronco(cr(d['tronco_flex'], f), cr(d['tronco_lat'], f), cr(d['tronco_rot'], f)); cabeca(f, d)
    bracos(tuple(cr(d['bL'], f, i) for i in (1, 2, 3)), tuple(cr(d['bR'], f, i) for i in (1, 2, 3)))
    return 0.0


def pose_frear(f, d, extra=None):
    M = deck_M(); por_deck(M); zerar()
    s, alt, lat = cr(d['s'], f), cr(d['alt'], f), cr(d['lat'], f); sF, altF, latF = cr(d['sF'], f), cr(d['altF'], f), cr(d['latF'], f)
    def pes():
        if f <= 24: pe_no_deck('Left', M, sF, d['yawF'])
        else: pe_no_chao('Left', ORIG + RIGHT * (sF * ESC) + FWD * (latF * ESC), yaw_g=-10 * (1 - ss((f - 34) / 10)), alt=altF * ESC)
        if f == 0: pe_no_deck('Right', M, Y_PT, d['yawT'])
        else: pe_no_chao('Right', ORIG + RIGHT * (s * ESC) + FWD * (lat * ESC), yaw_g=-6, alt=alt * ESC)
    hips_para_joelho(ORIG - FWD * (X_PE * 0.8) + RIGHT * (cr(d['peso'], f) * ESC) + FWD * ((0.0 if f < 24 else 0.30 * ss((f - 24) / 12)) * ESC), cr(d['joelho'], f), 'Left', yaw=cr(d['pelve_yaw'], f), pes=pes)
    tronco(cr(d['tronco_flex'], f), cr(d['tronco_lat'], f), cr(d['tronco_rot'], f)); cabeca(f, d, dir_extra=(FWD * (1.0 if f > 30 else 0.4) + TRAVEL * (1.0 if f <= 30 else 0.2) - UP * 0.05))
    bracos(tuple(cr(d['bL'], f, i) for i in (1, 2, 3)), tuple(cr(d['bR'], f, i) for i in (1, 2, 3)))
    return 0.0


def pose_subir(f, d, extra=None):
    M = deck_M(); por_deck(M); zerar()
    s, alt, lat = cr(d['s'], f), cr(d['alt'], f), cr(d['lat'], f); sF, altF, latF = cr(d['sF'], f), cr(d['altF'], f), cr(d['latF'], f)
    def pes():
        if f >= 12: pe_no_deck('Left', M, Y_PF, d['yawF'])
        else: pe_no_chao('Left', ORIG + RIGHT * (sF * ESC) + FWD * (latF * ESC), yaw_g=-10 - 22 * ss(f / 12), alt=altF * ESC)
        if f >= 36: pe_no_deck('Right', M, Y_PT, d['yawT'])
        else: pe_no_chao('Right', ORIG + RIGHT * (s * ESC) + FWD * (lat * ESC), yaw_g=-6 - 30 * ss((f - 12) / 12) * (1 - ss((f - 28) / 8)), alt=alt * ESC)
    fwd_c = 0.30 * (1 - ss(f / 14)) * ESC
    hips_para_joelho(ORIG - FWD * (X_PE * 0.8) + RIGHT * (cr(d['peso'], f) * ESC) + FWD * fwd_c, cr(d['joelho'], f), 'Left' if f >= 12 else 'Right', yaw=cr(d['pelve_yaw'], f), pes=pes)
    tronco(cr(d['tronco_flex'], f), cr(d['tronco_lat'], f), cr(d['tronco_rot'], f)); cabeca(f, d, dir_extra=(FWD * (0.4 + 0.6 * (1 - ss(f / 12))) + TRAVEL * (0.3 + 0.7 * ss(f / 12)) - UP * 0.1))
    bracos(tuple(cr(d['bL'], f, i) for i in (1, 2, 3)), tuple(cr(d['bR'], f, i) for i in (1, 2, 3)))
    return 0.0


MOVS = {'sk_deslizar': (DE, pose_deslizar), 'sk_remar': (RE, pose_remar), 'sk_curva': (CU, pose_curva), 'sk_ollie': (OL, pose_ollie),
        'sk_frear_descer': (FR, pose_frear), 'sk_subir': (SU, pose_subir)}


# ================================================================ sola na malha do shape (contato) e penetração
def _bvh_deck():
    dg = bpy.context.evaluated_depsgraph_get(); vs = []; polys = []
    for o in SK.children_recursive:
        if o.type != 'MESH' or not o.name.startswith('Skating'): continue
        me = o.evaluated_get(dg).to_mesh(); Mo = o.matrix_world; base = len(vs)
        vs += [Mo @ v.co for v in me.vertices]; polys += [tuple(base + i for i in p.vertices) for p in me.polygons]; o.evaluated_get(dg).to_mesh_clear()
    return BVHTree.FromPolygons(vs, polys)


def sola(l):
    """Pontos da sola (calcanhar e meio do pé) a partir dos ossos: tornozelo e ponta descidos ANK0 ao longo do 'baixo' do pé."""
    a, b = PH(l + 'Foot'), PH(l + 'ToeBase'); Rf = (W @ P[l + 'Foot'].matrix).to_3x3().normalized() @ RF[l].inverted()
    baixo = (Rf @ -UP).normalized()
    return [a + baixo * ANK0[l] + (b - a) * k for k in (0.1, 0.5, 0.9)]


def gerar(ACAO):
    global CUR_F, Z_FORCADO, Z_ACHADO
    d, pose = MOVS[ACAO]; N = d['N']
    # 1ª passada: só a altura da pelve que o solucionador acha em cada quadro; depois suaviza (média móvel de 5, cíclica no laço)
    Z_FORCADO = {}; Z_ACHADO = {}
    for f in range(N): CUR_F = f; pose(f, d)
    zs = [Z_ACHADO.get(f, CHAO + H0 - 0.1) for f in range(N)]; suave = {}
    for f in range(N):
        if d.get('laco'): janela = [zs[(f + k) % N] for k in (-2, -1, 0, 1, 2)]
        else: janela = [zs[min(N - 1, max(0, f + k))] for k in (-2, -1, 0, 1, 2)]
        suave[f] = sum(janela) / len(janela)
    Z_FORCADO = suave
    quadros = []; decks = []; LOG = []; trem_pos = {}; medidas = []; contato = []
    for f in range(N):
        CUR_F = f; pose(f, d)
        m = bio.medir(); fora = bio.fora(m)
        for l in ('Right', 'Left'):
            tr = torn_real(l)
            if tr < -20 or tr > 35: fora.append((l + '_tornozelo', round(tr, 1), (-20, 35)))
        medidas.append((f, m, fora))
        quadros.append({pb.name: (pb.location.copy(), pb.rotation_quaternion.copy()) for pb in P})
        decks.append(SK.matrix_world.copy())
        trem_pos[f] = {b: PH(b) for b in ('Hips', 'Head', 'LeftHand', 'RightHand', 'LeftFoot', 'RightFoot', 'LeftLeg', 'RightLeg')}
        # contato da sola com o shape (pé que deveria estar no shape): distância assinada da sola à malha
        arv = _bvh_deck()
        for l in ('Left', 'Right'):
            dists = []
            for p in sola(l):
                loc, nrm, idx, dist = arv.find_nearest(p, 0.2)
                if loc is not None: dists.append(((p - loc).dot(nrm), dist))
            contato.append((f, l, min(dists, key=lambda x: x[1]) if dists else None))
        if f in d['fotos'] or fora:
            LOG.append(f"q{f:2d} joelhos {m['Left_joelho_flex']:.0f}/{m['Right_joelho_flex']:.0f} quadril {m['Left_quadril_flex']:+.0f}/{m['Right_quadril_flex']:+.0f} torn {m['Left_tornozelo']:+.0f}/{m['Right_tornozelo']:+.0f} coluna {m['coluna_flex']:+.0f}/{m['coluna_lat']:+.0f}/{m['coluna_rot']:+.0f} pescoço rot {m.get('pescoco_rot', 0):+.0f}" + (f"  FORA: {fora}" if fora else ""))
    # tremor
    OS = list(trem_pos[0]); trem = []
    for b in OS:
        acc = [((trem_pos[min(k + 1, N - 1)][b] - trem_pos[k][b]) - (trem_pos[k][b] - trem_pos[max(k - 1, 0)][b])) for k in range(N)]
        for k in range(1, N - 1):
            if min(acc[k].length, acc[k - 1].length, acc[k + 1].length) > 0.004 and acc[k].dot(acc[k - 1]) < 0 and acc[k].dot(acc[k + 1]) < 0: trem.append((b, k))
    # grava a ação do corpo e a do skate
    for nome, dono in ((ACAO, arm), (ACAO + '_skate', SK)):
        old = bpy.data.actions.get(nome)
        if old: bpy.data.actions.remove(old)
    act = bpy.data.actions.new(ACAO); act.use_fake_user = True; arm.animation_data.action = act
    seq = quadros + ([quadros[0]] if d.get('laco') else [])
    for f, q in enumerate(seq):
        for pb in P:
            if pb.name.endswith('Bind'): continue
            pb.location, pb.rotation_quaternion = q[pb.name]
            pb.keyframe_insert('location', frame=f); pb.keyframe_insert('rotation_quaternion', frame=f)
    if SK.animation_data is None: SK.animation_data_create()
    SK.animation_data.action = bpy.data.actions.new(ACAO + '_skate'); SK.animation_data.action.use_fake_user = True
    SK.rotation_mode = 'QUATERNION'
    for f, Mw in enumerate(decks + ([decks[0]] if d.get('laco') else [])):
        SK.matrix_world = Mw; SK.keyframe_insert('location', frame=f); SK.keyframe_insert('rotation_quaternion', frame=f); SK.keyframe_insert('scale', frame=f)
    sc.frame_start, sc.frame_end = 0, len(seq) - 1; sc.render.fps = 30; sc.frame_set(0); upd()
    # fotos
    w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]; sp = area.spaces.active; rv = sp.region_3d
    sp.overlay.show_overlays = False; sp.shading.type = 'SOLID'; sc.render.resolution_x, sc.render.resolution_y = 560, 640
    for fr in d['fotos']:
        sc.frame_set(fr); upd(); c = PH('Hips'); c.z = CHAO + 0.55 * H0
        for nome, dv in (('lado', RIGHT + UP * 0.12), ('frente', FWD + UP * 0.1), ('tres', (FWD + RIGHT * 0.8 + UP * 0.3)), ('pes', FWD * 0.6 - RIGHT * 0.8 + UP * 0.5)):
            rv.view_location = c if nome != 'pes' else (c - UP * 0.45 * H0); rv.view_distance = 2.5 if nome != 'pes' else 1.3; rv.view_perspective = 'PERSP'; rv.view_rotation = dv.normalized().to_track_quat('Z', 'Y')
            with bpy.context.temp_override(window=w, area=area): bpy.ops.render.opengl(view_context=True)
            bpy.data.images['Render Result'].save_render(os.path.join(PASTA, f"{ACAO}_{nome}_{fr:02d}.png"))
    sp.overlay.show_overlays = True; sc.frame_set(0)
    print("\n".join(LOG))
    todas_fora = [(f, k, v, lim) for f, m, fora in medidas for (k, v, lim) in fora]
    pior = {}
    for f, m, _ in medidas:
        for k, v in m.items():
            if k not in pior or abs(v) > abs(pior[k][0]): pior[k] = (round(v, 1), f)
    print(Biomecanica.resumo(pior, todas_fora))
    # contato: pés que deviam estar no shape (todos, menos os quadros em que o pé está no chão) — pior afastamento e pior afundamento
    pior_longe = max((c[2][1] for c in contato if c[2] and c[2][1] < 0.06), default=0); pior_dentro = min((c[2][0] for c in contato if c[2]), default=0)
    print(f"tremor {len(trem)} {trem[:6]} | sola×shape: mais longe {pior_longe*1000:.0f} mm, mais afundada {pior_dentro*1000:.0f} mm (inclui pés no chão)")
    print('tornozelo (+ = ponta p/ baixo) esq', [round(m['Left_tornozelo']) for f, m, _ in medidas if f in d['fotos']], '| dir', [round(m['Right_tornozelo']) for f, m, _ in medidas if f in d['fotos']], '| joelhos máx', round(max(m['Left_joelho_flex'] for _, m, _ in medidas)), round(max(m['Right_joelho_flex'] for _, m, _ in medidas)))
    return len(todas_fora), len(trem)


if ACAO == 'todas':
    res = {}
    for a in MOVS: res[a] = gerar(a)
    print("RESUMO:", res)
else:
    gerar(ACAO)
bpy.ops.wm.save_mainfile(filepath=bpy.data.filepath); print("salvo")
