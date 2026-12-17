# 30/10/2026 — nariz do Digo (pedido do Eduardo): menos empinado e a ponte entre a testa e o nariz reta.
# Medido no perfil do meio do rosto: testa/sobrancelha y≈-0,089 em z 1,375; cova da ponte -0,085 em z 1,35;
# começo da ponta -0,116 em z 1,322; ponta -0,1195 em z 1,30-1,31.
#  1. ponte: a frente vira uma reta da sobrancelha até o começo da ponta (só preenche a cova, nunca afunda);
#  2. ponta e narinas giram 9° para baixo em volta da raiz do nariz (menos empinado); boca e bochechas paradas.
# Roda na malha da cabeça logo depois do tubo.py (antes das texturas e dos olhos).
import bpy, numpy as np, math
from mathutils import Matrix

GIRO = math.radians(4.0)    # 30/10: 9° + ponte cheia achatou o nariz (reprovado); agora ajuste leve
PONTE = 0.40                # quanto da cova da ponte é preenchido (antes 100 %)
RAIZ = np.array([0.0, -0.100, 1.326])          # pivô do giro (raiz da ponta)
A_ = np.array([1.376, -0.090])                  # (z, y) na sobrancelha
B_ = np.array([1.320, -0.117])                  # (z, y) no começo da ponta


def passo(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


def campo(P):
    x, y, z = P[:, 0], P[:, 1], P[:, 2]
    D = np.zeros_like(P)
    # 1) ponte reta
    t = np.clip((z - B_[0]) / (A_[0] - B_[0]), 0, 1)
    y_reta = B_[1] + t * (A_[1] - B_[1])
    janela = passo(B_[0] - 0.010, B_[0] + 0.010, z) * (1 - passo(A_[0] - 0.010, A_[0] + 0.006, z))
    lado = np.exp(-0.5 * (x / 0.011) ** 2)
    frente = passo(-0.06, -0.08, y)
    preenche = np.minimum(0.0, y_reta - y) * janela * lado * frente * PONTE
    D[:, 1] += preenche
    # 2) ponta menos empinada: gira em volta do eixo x pela raiz
    q = P - RAIZ
    d = np.linalg.norm(P - np.array([0.0, -0.112, 1.296]), axis=1)
    w = (1 - passo(0.022, 0.036, d)) * passo(1.262, 1.272, z) * (z < RAIZ[2] + 0.004) * passo(-0.085, -0.100, y)
    c, s = math.cos(GIRO), math.sin(GIRO)
    rq = np.c_[q[:, 0], q[:, 1] * c - q[:, 2] * s, q[:, 1] * s + q[:, 2] * c]   # Rx(+): frente desce
    Dg = (rq - q) * w[:, None]
    Dg[:, 1] = np.minimum(Dg[:, 1], 0.0)   # o giro não pode puxar a ponta para trás (manter a projeção do nariz)
    D += Dg
    return D


def fazer():
    ob = bpy.data.objects['Digo_cabeca']; me = ob.data
    P = np.array([v.co[:] for v in me.vertices])
    D = campo(P)
    me.vertices.foreach_set('co', (P + D).ravel())
    if me.shape_keys:
        for k in me.shape_keys.key_blocks:
            K = np.array([x.co[:] for x in k.data]); k.data.foreach_set('co', (K + D).ravel())
    me.update()
    return dict(ponte_mm=round(float(-D[:, 1].min()) * 1000, 1), mexidos=int((np.linalg.norm(D, axis=1) > 1e-4).sum()))
