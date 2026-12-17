# 29/10/2026 — corpo do Digo novo no padrão Genies (pedido do Eduardo: "bem parecido com o do Meshy, mãos gordas e braços
# bem arredondados"). Base = menino aprovado (formas_aprovado.campo_menino) + tipo de corpo Forte (Heavy) do jogo +
# este campo extra. O Digo de hoje (Meshy) é SÓ referência de medida/foto: nenhuma malha dele entra aqui.
# Coordenadas do Blender (x lado, -y frente, z cima), pose de ligação do Genies; lado esquerdo espelhado.
import numpy as np
import formas_aprovado as FA

g, passo = FA.g, FA.passo

# juntas de ligação (lado esquerdo), lidas do esqueleto Esq_Digo_genies
QUADRIL = np.array([0.0612, 0.0228, 0.7441]); JOELHO = np.array([0.0612, 0.0229, 0.3858]); TORNOZ = np.array([0.0612, 0.0356, 0.0765])
PUNHO = FA.PUNHO; OMBRO = FA.OMBRO
DEDOS = {  # junta 1, 2, 3 de cada dedo
    'Thumb': [(0.5015, 0.0342, 0.8831), (0.5082, 0.0027, 0.8653), (0.5261, -0.0263, 0.8472)],
    'Index': [(0.5584, 0.016, 0.8558), (0.586, 0.0134, 0.8362), (0.6059, 0.0115, 0.8219)],
    'Middle': [(0.5611, 0.0367, 0.8561), (0.5928, 0.0337, 0.8335), (0.6156, 0.0316, 0.8173)],
    'Ring': [(0.5601, 0.0585, 0.8543), (0.5893, 0.0558, 0.8334), (0.6091, 0.0539, 0.8193)],
    'Pinky': [(0.5572, 0.0764, 0.8502), (0.5799, 0.0743, 0.834), (0.5957, 0.0728, 0.8227)],
}
SEGS = []
for f, js in DEDOS.items():
    j = [np.array(p) for p in js]; ponta = j[2] + (j[2] - j[1]) * 0.9
    for a, b in zip([j[0], j[1], j[2]], [j[1], j[2], ponta]): SEGS.append((a, b, f))

# 29/10 (Eduardo): "mais gordo que atlético", pernas mais grossas; depois "não tão barrigudo, jogo infantil, engraçado"
P_ = dict(
    tronco_larg=0.09, tronco_peito=0.04, barriga=0.022, costas=0.008, quadril=0.05,
    braco=0.24, biceps=0.06, antebraco_bojo=0.06,
    mao_espessura=0.55, dedo_raio=0.30, palma_larg=0.08,
    coxa=0.32, panturrilha=0.20, pescoco=0.16,
)
MEMBROS = dict(ombro_dx=0.012, braco=1.0, mao=1.22, pe=(1.14, 1.18, 1.05))   # ombro só um pouco mais largo: gordo, não em V


def _eixo(Q, a, b):
    e = b - a; L = np.linalg.norm(e); e = e / L
    t = np.clip((Q - a) @ e, 0, L)
    return a + t[:, None] * e, t / L


def extra(P, c=P_):
    x, y, z = P[:, 0], P[:, 1], P[:, 2]
    sg = np.where(x < 0, -1.0, 1.0)
    Q = P.copy(); Q[:, 0] = np.abs(x)
    D = np.zeros_like(P)
    tr = FA.tronco(P)
    # ---- tronco gordinho: largo, barriga, costas cheias
    sx = 1 + c['tronco_larg'] * g((z - 0.88) / 0.10) + c['tronco_peito'] * g((z - 1.03) / 0.06) + c['quadril'] * g((z - 0.74) / 0.05)
    D[:, 0] += (sx - 1) * x * tr
    frente = passo(0.0, -0.05, y)
    fb = passo(0.05, -0.07, y)   # barriga: rampa larga da lateral para a frente (sem esticar a lateral)
    D[:, 1] -= c['barriga'] * np.exp(-0.5 * (((z - 0.86) / 0.075) ** 2 + (x / 0.11) ** 2)) * fb
    D[:, 1] -= 0.012 * g((z - 1.0) / 0.05) * frente * (1 - passo(0.06, 0.12, np.abs(x)))
    D[:, 1] += c['costas'] * g((z - 0.95) / 0.12) * passo(0.03, 0.08, y) * tr
    # ---- braço redondo e grosso (em volta do eixo do braço, sem mudar o comprimento)
    zona_b = passo(0.15, 0.19, Q[:, 0])
    d = PUNHO - OMBRO; L = np.linalg.norm(d); d = d / L
    t = (Q - OMBRO) @ d
    tp = (Q - PUNHO) @ d
    wm = passo(-0.03, 0.0, tp) * zona_b
    eixo = OMBRO + np.clip(t, 0, L)[:, None] * d
    s = c['braco'] + c['biceps'] * g((t - 0.10) / 0.05) + c['antebraco_bojo'] * g((t - 0.29) / 0.05)
    wb = zona_b * passo(0.02, 0.06, t) * (1 - wm)
    Db = (s * wb)[:, None] * (Q - eixo)
    # ---- mão gorda: palma e dedos grossos
    w_dir = np.array([0.0, 1.0, 0.0])
    meio = np.array(DEDOS['Middle'][0])
    nrm = np.cross(meio - PUNHO, w_dir); nrm /= np.linalg.norm(nrm)
    centro = (PUNHO + meio) / 2
    hm = passo(-0.02, 0.01, tp) * zona_b
    dist_n = (Q - centro) @ nrm
    Dm = (c['mao_espessura'] * dist_n * hm)[:, None] * nrm[None, :]
    lat = (Q - centro) @ w_dir
    Dm += (c['palma_larg'] * lat * hm)[:, None] * w_dir[None, :]
    # dedos: raio em volta do segmento mais próximo
    best = np.full(len(Q), 1e9); proj = np.zeros_like(Q)
    for a, b, f in SEGS:
        pa, _ = _eixo(Q, a, b); dd = np.linalg.norm(Q - pa, axis=1)
        m = dd < best; best[m] = dd[m]; proj[m] = pa[m]
    nos = (Q - np.array(DEDOS['Middle'][0])) @ ((meio - PUNHO) / np.linalg.norm(meio - PUNHO))
    wd = hm * passo(-0.01, 0.01, nos) * (best < 0.02)
    Dm += (c['dedo_raio'] * wd)[:, None] * (Q - proj)
    # ---- pernas cheias (por dentro menos, para as coxas não se atravessarem)
    perna = (1 - passo(0.70, 0.76, z)) * passo(0.09, 0.13, z) * (1 - passo(0.14, 0.18, np.abs(x)))
    ec, tc = _eixo(Q, QUADRIL, JOELHO); ek, tk = _eixo(Q, JOELHO, TORNOZ)
    sc_ = c['coxa'] * (0.7 + 0.3 * g((tc - 0.4) / 0.3)); sk_ = c['panturrilha'] * (0.5 + 0.5 * g((tk - 0.3) / 0.25))
    wcx = passo(JOELHO[2] - 0.05, JOELHO[2] + 0.05, z)          # coxa -> canela sem degrau no joelho
    Dc = sc_[:, None] * (Q - ec); Dk = sk_[:, None] * (Q - ek)
    Dleg = wcx[:, None] * Dc + (1 - wcx)[:, None] * Dk
    eix = wcx[:, None] * ec + (1 - wcx)[:, None] * ek
    dentro = 0.35 + 0.65 * passo(-0.02, 0.02, Q[:, 0] - eix[:, 0])   # por dentro cresce menos (coxas não se atravessam)
    sl = dentro
    Dl = (sl * perna * passo(0.005, 0.045, Q[:, 0]))[:, None] * Dleg   # some no meio (virilha): os dois lados não se cruzam
    # ---- pescoço grosso
    r = np.hypot(x, y - 0.045)
    pz = passo(1.11, 1.15, z) * (1 - passo(1.21, 1.24, z)) * (1 - passo(0.05, 0.08, r))
    D[:, 0] += c['pescoco'] * x * pz
    D[:, 1] += c['pescoco'] * (y - 0.045) * pz
    Dq = Db + Dm + Dl; Dq[:, 0] *= sg
    return D + Dq


def rosto(P):
    """Rosto bem redondo do Digo: bochechas e papada cheias, queixo redondo, nariz largo e redondo, orelhas maiores."""
    x, y, z = P[:, 0], P[:, 1], P[:, 2]
    D = np.zeros_like(P)
    cab = passo(1.19, 1.21, z)
    lado = passo(0.012, 0.05, np.abs(x)) * (1 - passo(0.04, 0.09, y))
    # bochechas cheias e baixas (largura) + volume para frente
    D[:, 0] += 0.34 * x * g((z - 1.255) / 0.036) * lado * cab
    D[:, 1] -= 0.014 * np.exp(-0.5 * (((z - 1.265) / 0.024) ** 2 + ((np.abs(x) - 0.055) / 0.026) ** 2)) * passo(-0.02, -0.06, y)
    # mandíbula sem ângulo: o contorno de baixo arredonda (mais largo e mais cheio embaixo)
    D[:, 0] += 0.22 * x * g((z - 1.228) / 0.018) * lado * cab
    D[:, 2] -= 0.004 * g((z - 1.228) / 0.014) * lado * cab
    # queixo redondo e papada (enche a frente do pescoço debaixo do queixo)
    D[:, 0] += 0.10 * x * g((z - 1.222) / 0.012) * passo(-0.04, -0.07, y) * cab
    pap = np.exp(-0.5 * (((z - 1.205) / 0.014) ** 2 + (x / 0.045) ** 2)) * passo(0.03, -0.03, y) * passo(1.17, 1.19, z)
    D[:, 1] -= 0.014 * pap; D[:, 2] -= 0.003 * pap
    # nariz, lábios, orelhas, olhos e sobrancelha: rosto_digo.py (depois do corpo, por parte)
    return D


def campo_digo(P):
    # cabeça = a do Digo de referência (Meshy), encaixada no pescoço: o rosto do Genies não é esculpido
    return FA.membros(P, MEMBROS) + extra(P)
