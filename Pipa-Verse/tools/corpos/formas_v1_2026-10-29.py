# 29/10/2026 — diferença física entre o menino e a menina (pedido do Eduardo: "o menino não tem diferença alguma para a menina").
# Menino: peito reto, tronco e rosto quadrados, ombros largos, mãos e pés maiores.
# Menina: rosto arredondado, curvas acentuadas (busto, cintura fina, quadril largo), mãos e pés menores.
#
# Tudo é UM campo de deslocamento suave na pose de ligação (shape key "Forma"), função só da posição de repouso:
#  - a mesma conta vale para a roupa (acompanha busto, cintura, quadril, ombro sem atravessar);
#  - no Unity, cada junta do esqueleto vai para P + campo(P) (bindposes novas), então o braço gira no ombro novo,
#    a mão maior gira no punho e a sola continua em z=0. (Misturar osso deslocado + malha dava calombo no ombro.)
# Reaplicável: zera a pose e recria a shape key a cada execução.
import bpy, numpy as np
from mathutils import Matrix


def g(t):
    return np.exp(-0.5 * t * t)


def passo(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


# juntas de repouso (lado esquerdo, x>0), lidas do esqueleto: ombro (ArmTwist1Bind), punho (HandBind), tornozelo (FootBind)
OMBRO = np.array([0.128, 0.067, 1.107])
PUNHO = np.array([0.481, 0.056, 0.903])
TORNOZELO = np.array([0.061, 0.036, 0.077])

CFG = {
    'menino': dict(ombro_dx=0.030, braco=1.12, mao=1.22, pe=(1.14, 1.20, 1.05)),
    'menina': dict(ombro_dx=-0.012, braco=0.94, mao=0.84, pe=(0.88, 0.84, 0.95)),
}


def membros(P, c):
    """Ombro (desloca o braço inteiro), grossura do braço, mão e pé — comum aos dois, muda só a medida."""
    x, y, z = P[:, 0], P[:, 1], P[:, 2]
    sg = np.where(x < 0, -1.0, 1.0)
    Q = P.copy(); Q[:, 0] = np.abs(x)               # espelha para o lado esquerdo
    D = np.zeros_like(P)
    d = (PUNHO - OMBRO); L = np.linalg.norm(d); d /= L
    t = (Q - OMBRO) @ d                              # posição ao longo do braço
    braco_zona = passo(0.15, 0.19, Q[:, 0])
    # mão: escala em volta do punho
    tp = (Q - PUNHO) @ d
    wm = passo(-0.03, 0.0, tp) * braco_zona
    Dm = (c['mao'] - 1) * (Q - PUNHO) * wm[:, None]
    # braço: grossura em volta do eixo (sem mudar o comprimento)
    eixo = OMBRO + np.clip(t, 0, L)[:, None] * d
    wb = braco_zona * passo(0.02, 0.06, t) * (1 - wm)
    Db = (c['braco'] - 1) * (Q - eixo) * wb[:, None]
    Dq = Dm + Db; Dq[:, 0] *= sg
    D += Dq
    # ombro: o braço inteiro desloca; o tronco abre aos poucos até ele (só da altura do peito para cima)
    zona = np.maximum(passo(0.94, 1.03, z) * (1 - passo(1.17, 1.21, z)), braco_zona)
    D[:, 0] += sg * c['ombro_dx'] * passo(0.03, 0.16, Q[:, 0]) * zona
    # pé: escala em volta do ponto do chão sob o tornozelo -> a sola fica em z=0
    piv = np.array([TORNOZELO[0], TORNOZELO[1], 0.0])
    wp = (1 - passo(0.07, 0.12, z)) * passo(0.0, 0.02, Q[:, 0])
    Dp = (np.array(c['pe']) - 1) * (Q - piv) * wp[:, None]; Dp[:, 0] *= sg
    D += Dp
    return D


def tronco(P):
    """1 no tronco, 0 nos braços (A-pose: o braço sai do tronco em |x| > ~0,14)."""
    return 1 - passo(0.13, 0.18, np.abs(P[:, 0]))


def campo_menino(P):
    x, y, z = P[:, 0], P[:, 1], P[:, 2]
    D = membros(P, CFG['menino'])
    t = tronco(P)
    # tronco quadrado em V: peitoral/costas largos, cintura reta (sem afinar), quadril estreito
    sx = 1 + 0.10 * g((z - 1.03) / 0.07) + 0.10 * g((z - 0.88) / 0.05) - 0.06 * g((z - 0.72) / 0.05)
    D[:, 0] += (sx - 1) * x * t
    # peito reto
    frente = passo(-0.04, -0.07, y) * g((z - 1.0) / 0.06) * (1 - passo(0.09, 0.13, np.abs(x)))
    D[:, 1] += 0.004 * frente
    # pescoço mais grosso (só o cilindro do pescoço)
    r = np.hypot(x, y - 0.045)
    pz = passo(1.11, 1.15, z) * (1 - passo(1.21, 1.24, z)) * (1 - passo(0.05, 0.075, r))
    D[:, 0] += 0.12 * x * pz
    D[:, 1] += 0.10 * (y - 0.045) * pz
    # rosto quadrado: mandíbula larga com ângulo marcado, queixo largo e reto
    cab = passo(1.19, 1.21, z)
    lado = passo(0.015, 0.05, np.abs(x)) * (1 - passo(0.03, 0.08, y))
    D[:, 0] += 0.20 * x * g((z - 1.245) / 0.025) * lado * cab
    D[:, 2] -= 0.006 * g((z - 1.245) / 0.02) * lado * cab
    queixo = g((z - 1.225) / 0.015) * passo(-0.04, -0.07, y) * cab
    D[:, 0] += 0.35 * x * queixo
    D[:, 1] -= 0.003 * queixo
    return D


def campo_menina(P):
    x, y, z = P[:, 0], P[:, 1], P[:, 2]
    D = membros(P, CFG['menina'])
    t = tronco(P)
    # busto: dois volumes à frente do peito
    for s in (-1, 1):
        r2 = ((x - s * 0.052) / 0.036) ** 2 + ((z - 1.0) / 0.034) ** 2
        b = np.exp(-0.5 * r2) * passo(-0.02, -0.06, y)
        D[:, 1] -= 0.030 * b
        D[:, 2] += 0.004 * b
    # cintura fina, quadril largo, glúteo
    sx = 1 - 0.17 * g((z - 0.88) / 0.05) + 0.17 * g((z - 0.73) / 0.06)
    D[:, 0] += (sx - 1) * x * t
    sy = 1 - 0.07 * g((z - 0.88) / 0.045)
    D[:, 1] += (sy - 1) * (y - 0.01) * t
    D[:, 1] += 0.026 * g((z - 0.71) / 0.045) * passo(0.03, 0.08, y) * (1 - passo(0.12, 0.16, np.abs(x)))
    # rosto redondo: bochecha baixa cheia, ângulo da mandíbula suave, queixo curto e redondo
    cab = passo(1.19, 1.21, z)
    lado = passo(0.015, 0.05, np.abs(x)) * (1 - passo(0.03, 0.08, y))
    D[:, 0] += 0.13 * x * g((z - 1.268) / 0.024) * lado * cab
    D[:, 1] -= 0.004 * g((z - 1.27) / 0.02) * lado * passo(-0.03, -0.07, y) * cab
    D[:, 0] -= 0.03 * x * g((z - 1.235) / 0.015) * lado * cab
    queixo = g((z - 1.222) / 0.012) * passo(-0.04, -0.07, y) * cab
    D[:, 0] += 0.06 * x * queixo
    D[:, 2] += 0.003 * queixo
    return D


# ---------------------------------------------------------------- aplicar
def forma(objs, campo):
    for o in objs:
        me = o.data
        if me.shape_keys:
            o.shape_key_clear()
        o.shape_key_add(name='Base', from_mix=False)
        k = o.shape_key_add(name='Forma', from_mix=False)
        P = np.array([v.co[:] for v in me.vertices])
        k.data.foreach_set('co', (P + campo(P)).ravel())
        k.value = 1.0


def aplicar():
    for col, campo in (('Menino_novo', campo_menino), ('Menina_nova', campo_menina)):
        for pb in bpy.data.objects['Esq_' + col].pose.bones:
            pb.matrix_basis = Matrix()
        forma([o for o in bpy.data.collections[col].objects if o.type == 'MESH'], campo)
    bpy.context.view_layer.update()


def medir():
    """Sola no chão (z mínimo), maior esticamento/encolhimento de aresta (novo / antes) e deslocamento máximo."""
    dg = bpy.context.evaluated_depsgraph_get()
    rel = {}
    for novo, antes in (('Menino_novo', 'Menino_antes'), ('Menina_nova', 'Menina_antes')):
        r = {}
        for o in bpy.data.collections[novo].objects:
            if o.type != 'MESH': continue
            a = bpy.data.objects[o.name.replace(novo, antes)]
            ev = o.evaluated_get(dg).to_mesh(); A = np.array([v.co[:] for v in ev.vertices]); o.evaluated_get(dg).to_mesh_clear()
            ea = a.evaluated_get(dg).to_mesh(); B = np.array([v.co[:] for v in ea.vertices]); a.evaluated_get(dg).to_mesh_clear()
            E = np.array([e.vertices[:] for e in o.data.edges])
            q = np.linalg.norm(A[E[:, 0]] - A[E[:, 1]], axis=1) / np.maximum(np.linalg.norm(B[E[:, 0]] - B[E[:, 1]], axis=1), 1e-6)
            r[o.name.split('_', 2)[2]] = dict(esticar_max=round(float(q.max()), 2), encolher_min=round(float(q.min()), 2),
                                              desloc_max_mm=round(float(np.linalg.norm(A - B, axis=1).max()) * 1000, 1),
                                              zmin_mm=round(float(A[:, 2].min()) * 1000, 1))
        rel[novo] = r
    return rel
