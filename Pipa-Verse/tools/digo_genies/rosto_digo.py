# 29/10/2026 — traços do rosto do Digo esculpidos na malha do Genies (referência máxima: Digo do Meshy, só olhado/medido).
# Feito DEPOIS do corpo (posições finais, Blender), por parte: a pele e as partes do rosto recebem o mesmo campo; o olho e a
# sobrancelha têm ajuste próprio (o olho do Genies é um globo: ele anda e encolhe inteiro, sem deformar).
import numpy as np
import formas_aprovado as FA
g, passo = FA.g, FA.passo

OLHO = np.array([0.036, -0.019, 1.354])      # centro do globo (lado esquerdo)
ABRE = np.array([0.036, -0.060, 1.354])      # meio da abertura do olho
C = dict(olho_dx=0.007, olho_esc=0.86, cranio=0.10, orelha=0.45, orelha_abre=0.25,
         nariz_larg=1.0, nariz_ponta=0.95, nariz_desce=0.004, labio=0.016, labio_baixo=0.005,
         sobr_baixa=0.004, sobr_franze=0.006, sobr_grossa=1.9)


def _esp(P):
    Q = P.copy(); Q[:, 0] = np.abs(P[:, 0]); return Q, np.where(P[:, 0] < 0, -1.0, 1.0)


def olho_transf(P, c=C):
    """Globo do olho: vai para fora e encolhe em volta do próprio centro."""
    Q, sg = _esp(P)
    novo = OLHO + np.array([c['olho_dx'], 0, 0]) + (Q - OLHO) * c['olho_esc']
    D = novo - Q; D[:, 0] *= sg
    return D


def pele(P, c=C):
    x, y, z = P[:, 0], P[:, 1], P[:, 2]
    Q, sg = _esp(P)
    D = np.zeros_like(P)
    # em volta do olho: a pálpebra e a órbita acompanham o globo (mesma conta perto do olho, sumindo até 3,5 cm)
    r = np.linalg.norm(Q - ABRE, axis=1)
    w = 1 - passo(0.018, 0.036, r)
    De = olho_transf(P) * w[:, None]
    D += De
    # crânio mais largo nas têmporas/alto da cabeça (atrás do rosto)
    cr = g((z - 1.42) / 0.05) * passo(0.03, 0.07, np.abs(x)) * passo(-0.06, 0.0, y)
    D[:, 0] += c['cranio'] * x * cr
    # orelhas grandes e abertas (em volta da raiz)
    raiz = np.array([0.100, 0.040, 1.330])
    orelha = passo(0.098, 0.108, Q[:, 0]) * (1 - passo(0.05, 0.075, np.linalg.norm(Q - raiz, axis=1)))
    Do = (c['orelha'] * orelha)[:, None] * (Q - raiz)
    Do[:, 0] += c['orelha_abre'] * orelha * np.maximum(Q[:, 1] - raiz[1], 0)   # a parte de trás abre para fora
    Do[:, 0] *= sg; D += Do
    # nariz grande, largo e redondo
    nar = g((z - 1.300) / 0.016) * passo(-0.07, -0.09, y) * (1 - passo(0.022, 0.04, np.abs(x)))
    D[:, 0] += c['nariz_larg'] * x * nar
    ponta = np.array([0.0, -0.103, 1.298]); rp = np.linalg.norm(P - ponta, axis=1)
    wp = (1 - passo(0.0, 0.030, rp)) * passo(-0.065, -0.08, y)
    D += (c['nariz_ponta'] * wp)[:, None] * (P - ponta)
    D[:, 2] -= c['nariz_desce'] * nar
    D[:, 1] -= 0.005 * wp   # nariz mais para frente
    # lábios em bico (para frente e cheios), o de baixo um pouco caído
    lab = np.exp(-0.5 * (((z - 1.262) / 0.011) ** 2 + (x / 0.024) ** 2)) * passo(-0.05, -0.075, y)
    D[:, 1] -= c['labio'] * lab
    D[:, 2] -= c['labio_baixo'] * lab * (z < 1.262)
    # testa baixa em cima do olho, franzida no meio (sobrancelha pesada do Digo)
    t = g((z - 1.385) / 0.012) * passo(-0.05, -0.08, y) * (1 - passo(0.06, 0.08, np.abs(x)))
    D[:, 2] -= c['sobr_baixa'] * t + c['sobr_franze'] * t * (1 - passo(0.005, 0.03, np.abs(x)))
    D[:, 1] -= 0.003 * t
    return D


def sobrancelha(P, c=C):
    """Sobrancelha: segue a testa e fica bem mais grossa (em volta da própria linha do meio)."""
    D = pele(P, c)
    Q, sg = _esp(P)
    # linha do meio da faixa, ponto a ponto ao longo de x
    xs = np.round(Q[:, 0] / 0.004)
    meio = np.zeros(len(P))
    for k in np.unique(xs):
        m = xs == k; meio[m] = P[m, 2].mean()
    D[:, 2] += (c['sobr_grossa'] - 1) * (P[:, 2] - meio)
    # ponta de dentro desce mais (cara fechada)
    D[:, 2] -= 0.004 * (1 - passo(0.01, 0.035, Q[:, 0]))
    return D


def aplicar(nome_parte, P):
    """Deslocamento final da parte (Blender) pelo nome do papel: olhoD/olhoE, sobrancelha, cilios, pele/boca."""
    if 'olho' in nome_parte: return olho_transf(P)
    if 'sobrancelha' in nome_parte: return sobrancelha(P)
    return pele(P)
