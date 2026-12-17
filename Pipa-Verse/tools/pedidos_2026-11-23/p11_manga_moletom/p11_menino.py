# P11 (25/11/2026) — a forma "menino" do jogo, FORA do Unity (cópia fiel de FormaCorpo.cs: CampoMenino + Membros, lida só para
# medir). No jogo a malha de toda roupa e da pele recebe em tempo de execução:  v' = v + campo(v) − Σ_b w_b·campo(junta_b)
# e as juntas do esqueleto vão para junta_b + campo(junta_b); as bindposes não mudam. Por isso a pose de um vértice é
#     P_i = Σ_b w_ib · G_b · ( v_i + campo(v_i) − Σ_c w_ic·d_c + d_b )        (d_b = campo(junta_b), G_b = osso rígido do quadro)
# Com este modelo os ossos G_b ajustados na ROUPA gravada servem para a PELE (mesmos ossos), o que o ajuste afim simples do
# P07 sobre o repouso do asset não garante (erro de 4–5 mm de mediana e até 20–38 mm na pele da axila).
import numpy as np


def _passo(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def _g(t): return np.exp(-0.5 * t * t)

OMBRO = np.array([0.128, 0.067, 1.107]); PUNHO = np.array([0.481, 0.056, 0.903]); TORN = np.array([0.061, 0.036, 0.077])
MENINO = dict(ombroDx=0.030, braco=1.12, mao=1.22, pe=np.array([1.0, 1.0, 1.0]))


def _membros(p, c):
    sg = np.where(p[:, 0] < 0, -1.0, 1.0); q = p.copy(); q[:, 0] = np.abs(p[:, 0])
    d = PUNHO - OMBRO; L = np.linalg.norm(d); d = d / L
    t = (q - OMBRO) @ d; zb = _passo(0.15, 0.19, q[:, 0])
    tp = (q - PUNHO) @ d; wm = _passo(-0.03, 0.0, tp) * zb
    dm = (c["mao"] - 1) * wm[:, None] * (q - PUNHO)
    eixo = OMBRO + np.clip(t, 0, L)[:, None] * d
    wb = zb * _passo(0.02, 0.06, t) * (1 - wm)
    db = (c["braco"] - 1) * wb[:, None] * (q - eixo)
    dq = dm + db; dq[:, 0] *= sg
    zona = np.maximum(_passo(0.94, 1.03, p[:, 2]) * (1 - _passo(1.17, 1.21, p[:, 2])), zb)
    dq[:, 0] += sg * c["ombroDx"] * _passo(0.03, 0.16, q[:, 0]) * zona
    piv = np.array([TORN[0], TORN[1], 0.0]); wp = (1 - _passo(0.07, 0.12, p[:, 2])) * _passo(0.0, 0.02, q[:, 0])
    dp = (c["pe"] - 1) * (q - piv) * wp[:, None]; dp[:, 0] *= sg
    return dq + dp


def campo_menino_blender(p):
    p = np.asarray(p, float); x, y, z = p[:, 0], p[:, 1], p[:, 2]
    D = _membros(p, MENINO); t = 1 - _passo(0.13, 0.18, np.abs(x))
    sx = 1 + 0.10 * _g((z - 1.03) / 0.07) + 0.10 * _g((z - 0.88) / 0.05) - 0.06 * _g((z - 0.72) / 0.05)
    D[:, 0] += (sx - 1) * x * t
    frente = _passo(-0.04, -0.07, y) * _g((z - 1.0) / 0.06) * (1 - _passo(0.09, 0.13, np.abs(x)))
    D[:, 1] += 0.004 * frente
    r = np.sqrt(x * x + (y - 0.045) ** 2)
    pz = _passo(1.11, 1.15, z) * (1 - _passo(1.21, 1.24, z)) * (1 - _passo(0.05, 0.075, r))
    D[:, 0] += 0.12 * x * pz; D[:, 1] += 0.10 * (y - 0.045) * pz
    cab = _passo(1.19, 1.21, z); lado = _passo(0.015, 0.05, np.abs(x)) * (1 - _passo(0.03, 0.08, y))
    D[:, 0] += 0.20 * x * _g((z - 1.245) / 0.025) * lado * cab
    D[:, 2] -= 0.006 * _g((z - 1.245) / 0.02) * lado * cab
    queixo = _g((z - 1.225) / 0.015) * _passo(-0.04, -0.07, y) * cab
    D[:, 0] += 0.35 * x * queixo; D[:, 1] -= 0.003 * queixo
    return D


def campo(u):
    """Deslocamento do campo menino no espaço da malha do Unity (x lado, y cima, z frente)."""
    u = np.atleast_2d(np.asarray(u, float)); b = np.stack([-u[:, 0], -u[:, 2], u[:, 1]], 1); d = campo_menino_blender(b)
    return np.stack([-d[:, 0], d[:, 2], -d[:, 1]], 1)


class Corpo:
    """Malha (R, D, juntas po) com a forma menino: repouso efetivo por osso e a mesma soma de ossos do jogo."""
    def __init__(s, R, D, po):
        s.R = np.asarray(R, float); s.D = np.asarray(D, float); s.nv, s.nb = s.D.shape
        s.d = campo(po); s.base = s.R + campo(s.R) - s.D @ s.d            # v' (o que FormaCorpo grava na malha)
        s.forma = s.R + campo(s.R)                                         # a superfície menino em repouso
    def feicoes(s):
        X = s.base[:, None, :] + s.d[None, :, :]                           # nv × nb × 3
        H = np.concatenate([X, np.ones((s.nv, s.nb, 1))], 2)
        return (s.D[:, :, None] * H).reshape(s.nv, s.nb * 4)
    def posar(s, A): return s.feicoes() @ A
    def ajustar(s, P):
        X = s.feicoes(); A, *_ = np.linalg.lstsq(X, P, rcond=None); e = np.linalg.norm(X @ A - P, axis=1)
        return A, e
