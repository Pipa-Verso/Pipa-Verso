# t02 rodada17-pose (16/11/2026) — MONTAR, perna D passando por cima do quadro (q15–q23). Defeito (prova do Unity): de q18 para
# q19 a coxa D girava 65° num quadro só; no meio-quadro (o Unity faz slerp entre q e q+1) o tênis/perna atravessavam o Frameset.
# Correção: a passada é REFEITA só na perna D, de q15 (pé ainda no chão, fica igual) a q23 (pé já do outro lado, fica igual):
#   1. pontos de passagem = as poses aprovadas q15…q23, mais um ÁPICE entre q18 e q19 (no meio delas, levantado DZ_APICE);
#      cada ponto: tornozelo e joelho em relação ao quadril, no referencial da bike (que fica parada a 38° nesse trecho),
#      rotação do pé (referencial da bike) e do dedão (local);
#   2. a passada é distribuída por "esforço" (soma do giro da coxa, da canela e do pé entre pontos), igual em cada quadro
#      (com um pouco de suavização na saída do chão), em vez de 65° de uma vez;
#   3. cada quadro novo = IK de 2 ossos (tornozelo + joelho de polo) + pé/dedão por slerp. Grava só UpLeg/Leg/Foot/ToeBase D.
# Precisa de medir17.py/varrer17.py no escopo (e dos utilitários da rodada6: P, Wm, setW, ik2, _key, ligar, upd).
import bpy, math
from mathutils import Vector, Matrix, Quaternion

L = 'Right'; OSSOS_P = ('UpLeg', 'Leg', 'Foot', 'ToeBase')

def _estado(f):
    sc = bpy.context.scene; sc.frame_set(f); upd()
    Rm = R.matrix_world; Ri = Rm.inverted(); R3i = Rm.to_3x3().inverted()
    H = Ri @ P(L + 'UpLeg')
    return {'A': Ri @ P(L + 'Foot') - H, 'K': Ri @ P(L + 'Leg') - H,
            'Qf': (R3i @ Wm(L + 'Foot').to_3x3()).to_quaternion(),
            'Qt': G.pose.bones[L + 'ToeBase'].matrix_basis.to_quaternion(), 'H': H}

def _mix(a, b, t):
    return {'A': a['A'].lerp(b['A'], t), 'K': a['K'].lerp(b['K'], t), 'Qf': a['Qf'].slerp(b['Qf'], t), 'Qt': a['Qt'].slerp(b['Qt'], t)}

def _esforco(a, b):
    ta, tb = a['K'], b['K']; sa, sb = a['A'] - a['K'], b['A'] - b['K']
    return (math.degrees(ta.angle(tb)) + math.degrees(sa.angle(sb)) +
            math.degrees(2 * math.acos(min(1.0, abs(a['Qf'].rotation_difference(b['Qf']).w)))))

def _cr(p0, p1, p2, p3, t):
    t2 = t * t; t3 = t2 * t
    return 0.5 * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (-p0 + 3 * p1 - 3 * p2 + p3) * t3)

def montar_pontos(acao, acao_bike, f0=15, f1=23, apice=(18, 19), dz_apice=0.06, dz_extra=None, dx_apice=0.0):
    """pontos de passagem [(estado)] = q f0…f1 originais + ápice entre apice[0] e apice[1]. dz_extra {quadro: m} levanta o
    tornozelo e o joelho daquele ponto (no 'para cima' da bike)."""
    ligar(acao, acao_bike); pts = []
    for f in range(f0, f1 + 1):
        e = _estado(f)
        if dz_extra and f in dz_extra:
            e['A'] = e['A'] + Vector((0, 0, dz_extra[f])); e['K'] = e['K'] + Vector((0, 0, dz_extra[f] * 0.6))
        pts.append(e)
        if f == apice[0]:
            a = _estado(apice[0]); b = _estado(apice[1]); m = _mix(a, b, 0.5)
            m['A'] = m['A'] + Vector((dx_apice, 0, dz_apice)); m['K'] = m['K'] + Vector((dx_apice, 0, dz_apice * 0.6)); pts.append(m)
    return pts

def amostrar(pts, n_quadros, suav=0.3):
    """n_quadros+1 estados (do 1º ao último ponto) igualmente espaçados no esforço; Catmull-Rom nas posições."""
    esf = [0.0]
    for a, b in zip(pts, pts[1:]): esf.append(esf[-1] + _esforco(a, b))
    tot = esf[-1]; out = []
    for k in range(n_quadros + 1):
        u = k / n_quadros; u = (1 - suav) * u + suav * (u * u * (3 - 2 * u)); e = u * tot
        i = max(0, min(len(pts) - 2, next((j for j in range(len(esf) - 1) if esf[j + 1] >= e - 1e-9), len(pts) - 2)))
        t = 0.0 if esf[i + 1] == esf[i] else (e - esf[i]) / (esf[i + 1] - esf[i])
        p0 = pts[max(0, i - 1)]; p1 = pts[i]; p2 = pts[i + 1]; p3 = pts[min(len(pts) - 1, i + 2)]
        out.append({'A': _cr(p0['A'], p1['A'], p2['A'], p3['A'], t), 'K': _cr(p0['K'], p1['K'], p2['K'], p3['K'], t),
                    'Qf': p1['Qf'].slerp(p2['Qf'], t), 'Qt': p1['Qt'].slerp(p2['Qt'], t)})
    return out, tot

def aplicar_passada(acao, acao_bike, est, f0=15):
    """grava os estados nos quadros f0+1 … f0+len-2 (o 1º e o último ficam como estão)."""
    ligar(acao, acao_bike); sc = bpy.context.scene; log = {}
    for k in range(1, len(est) - 1):
        f = f0 + k; sc.frame_set(f); upd(); e = est[k]
        Rm = R.matrix_world; H = Rm.inverted() @ P(L + 'UpLeg')
        A = Rm @ (H + e['A']); K = Rm @ (H + e['K'])
        err = ik2(L + 'UpLeg', L + 'Leg', L + 'Foot', A, K)
        setW(L + 'Foot', Matrix.Translation(P(L + 'Foot')) @ (Rm.to_3x3() @ e['Qf'].to_matrix()).to_4x4())
        pb = G.pose.bones[L + 'ToeBase']; loc = pb.location.copy(); pb.matrix_basis = e['Qt'].to_matrix().to_4x4(); pb.location = loc; upd()
        for b in OSSOS_P: _key(L + b, f)
        log[f] = round(err * 1000, 1)
    return log
