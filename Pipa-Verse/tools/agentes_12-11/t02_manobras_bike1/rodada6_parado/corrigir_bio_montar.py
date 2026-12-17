# t02 rodada6-parado (13/11/2026) — montar_bmx: a APROVADA já tinha 5 juntas fora da lei (biomecanica.py):
#   punho_lat E +31…32° (q0–3), joelho D 153° (q19), joelho_rot D −54° (q20–29, pé fora do plano da perna),
#   quadril_abd D 62° (q22–23), punho D −93° (q24–29). Correção mínima por quadro, com envelope suave no tempo (sem tranco):
#   joelho: abre a dobra no eixo do joelho (pé no ar, tornozelo igual);   pé fora do plano: gira o pé em volta da canela;
#   quadril: aduz a coxa em volta da frente do quadril;                     punho: gira o cotovelo em volta do eixo ombro–mão
#   (mão FIXA na manopla). Quantidade de cada uma = a menor que põe a junta 0,3° dentro do limite (bisseção).
import bpy, math
from mathutils import Vector, Matrix, Quaternion
T = r"D:\Pipa Verse\Pipa-Verse\tools"
exec(open(T + r"\agentes_12-11\t02_manobras_bike1\rodada6_parado\corrigir_tenis_chao.py", encoding="utf-8").read())
exec(open(T + r"\animacao\biomecanica.py", encoding="utf-8").read())

def _bio():
    ad = G.animation_data; a = ad.action; ad.action = None
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd(); b = Biomecanica(G); ad.action = a; return b

def rot_em(b, eixo, ponto, graus):
    M = Wm(b); q = Quaternion(eixo.normalized(), math.radians(graus))
    setW(b, Matrix.Translation(ponto) @ q.to_matrix().to_4x4() @ Matrix.Translation(-ponto) @ M)

def op(l, tipo, g):
    if tipo == 'joelho':                         # abre o joelho g° (positivo = menos dobrado)
        H, K, A = P(l + 'UpLeg'), P(l + 'Leg'), P(l + 'Foot'); n = (K - H).cross(A - K)
        if n.length < 1e-6: return
        rot_em(l + 'Leg', n, K, -g)
    elif tipo == 'pe':                           # gira o pé em volta da canela
        K, A = P(l + 'Leg'), P(l + 'Foot'); rot_em(l + 'Foot', A - K, A, g)
    elif tipo == 'quadril':                      # coxa em volta da frente do corpo, pelo quadril
        fp = (G.matrix_world @ G.pose.bones['Hips'].matrix).to_3x3() @ Vector((0, -1, 0))
        H = P(l + 'UpLeg'); rot_em(l + 'UpLeg', fp, H, g)
    elif tipo == 'cotovelo':                     # cotovelo gira em volta de ombro–mão, mão fixa
        Mh = Wm(l + 'Hand'); S = P(l + 'Arm'); E = P(l + 'ForeArm'); ax = (Mh.translation - S).normalized()
        polo = S + Quaternion(ax, math.radians(g)) @ (E - S)
        ik2(l + 'Arm', l + 'ForeArm', l + 'Hand', Mh.translation, polo); setW(l + 'Hand', Mh)

JUNTA = {'joelho': 'joelho_flex', 'pe': 'joelho_rot', 'quadril': 'quadril_abd', 'cotovelo': ('punho', 'punho_lat')}

def _excesso(bio, l, tipo):
    m = bio.medir(); ks = JUNTA[tipo]; ks = ks if isinstance(ks, tuple) else (ks,); e = 0.0
    for k in ks:
        lo, hi = LIMITES[k]; v = m[l + '_' + k]; e = max(e, v - (hi - 0.3), (lo + 0.3) - v)
    if tipo == 'cotovelo':                       # não pode estragar o resto do braço
        for k in ('cotovelo_flex', 'ombro_flex', 'ombro_abd'):
            lo, hi = LIMITES[k]; v = m[l + '_' + k]; e = max(e, v - hi, lo - v, e)
    return e

def precisa(bio, f, l, tipo, gmax):
    sc = bpy.context.scene; sc.frame_set(f); upd()
    if _excesso(bio, l, tipo) <= 0: return 0.0
    melhor = None
    for s in (1, -1):                            # acha o sentido e a menor quantidade que resolve
        lo, hi = 0.0, gmax; sc.frame_set(f); upd(); op(l, tipo, s * gmax)
        if _excesso(bio, l, tipo) > 0: continue
        for _ in range(10):
            mid = (lo + hi) / 2; sc.frame_set(f); upd(); op(l, tipo, s * mid)
            if _excesso(bio, l, tipo) > 0: lo = mid
            else: hi = mid
        if melhor is None or hi < abs(melhor): melhor = s * hi
    return melhor if melhor is not None else float('nan')

def corrigir_bio(acao, acao_bike, plano):
    """plano: [(lado, tipo, gmax, quadros)] na ordem de aplicação. Grava na própria ação."""
    bio = _bio(); ligar(acao, acao_bike); sc = bpy.context.scene; fr = bpy.data.actions[acao].frame_range
    fs = list(range(int(fr[0]), int(fr[1]) + 1)); n = len(fs); log = {}
    for l, tipo, gmax, qs in plano:
        pre = [precisa(bio, f, l, tipo, gmax) if f in qs else 0.0 for f in fs]
        if any(x != x for x in pre): log[(l, tipo)] = ('SEM SOLUÇÃO', pre); continue
        sg = 1.0 if sum(pre) >= 0 else -1.0; ab = [abs(x) for x in pre]
        env = [max(ab[min(n - 1, max(0, i + k))] for k in range(-2, 3)) for i in range(n)]
        sm = _suave(env, 1.5, False); apl = [sg * max(a, b) for a, b in zip(sm, ab)]
        for i, f in enumerate(fs):
            if abs(apl[i]) < 0.05: continue
            sc.frame_set(f); upd(); op(l, tipo, apl[i])
            ossos = {'joelho': ('Leg',), 'pe': ('Foot',), 'quadril': ('UpLeg', 'Leg', 'Foot'), 'cotovelo': ('Arm', 'ForeArm', 'Hand')}[tipo]
            for b in ossos: _key(l + b, f)
        log[l + '_' + tipo] = {f: round(apl[i], 1) for i, f in enumerate(fs) if abs(apl[i]) >= 0.05}
    return log

# ---- v2: abrir o joelho girando a canela empurrava o pé para baixo, para dentro do quadro (q19, 55 pares perna D × Frameset).
# Agora o pé (no ar) se afasta do quadril na direção DIR escolhida (sem bater na bike), IK de 2 ossos, pé com a mesma rotação.
DIR_JOELHO = {}
def _pe_desloca(l, v):
    Mf = Wm(l + 'Foot'); K = P(l + 'Leg'); ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', Mf.translation + v, K)
    Mn = Mf.copy(); Mn.translation = P(l + 'Foot'); setW(l + 'Foot', Mn)

_op1 = op
def op(l, tipo, g):
    if tipo == 'joelho2': _pe_desloca(l, DIR_JOELHO[l] * (g / 1000.0))   # g em mm
    else: _op1(l, tipo, g)
JUNTA['joelho2'] = 'joelho_flex'

def bate_bike(partes=('perna_Right', 'perna_Left')):
    n = 0
    for o in R.children:
        if o.type != 'MESH': continue
        r = corpo_x_obj(o); n += sum(v for k, v in r.items() if k in partes)
    return n

def escolher_dir(f, l, dirs, gmax=120.0):
    """para o quadro f: em cada direção, menor deslocamento (mm) que tira o joelho da lei; fica a que não bate na bike."""
    bio = _bio(); sc = bpy.context.scene; out = []
    for nome, d in dirs.items():
        DIR_JOELHO[l] = d.normalized(); g = precisa(bio, f, l, 'joelho2', gmax)
        if g != g or g < 0: out.append((nome, None, None)); continue
        sc.frame_set(f); upd(); op(l, 'joelho2', g); out.append((nome, round(g, 1), bate_bike()))
    return out
