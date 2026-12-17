# t02 rodada6-parado (13/11/2026) — parado_bmx / montar_bmx com o tênis do jogo. Causa: as aprovadas encostavam a sola do PÉ
# DESCALÇO (Default) no chão (z = +0,4 mm); a sola do Tenis_T2_M fica 21,4 mm abaixo → no jogo o tênis entra 21 mm no chão.
# Correção mínima, em cópias <ação>_TENIS1311 (as _APROVADA ficam intactas):
#  1. o CORPO INTEIRO sobe DZ (21,39 mm, no z do mundo = chão), com as pernas na MESMA geometria (pé com a mesma rotação no mundo,
#     joelho no mesmo plano) e as mãos EXATAMENTE onde estavam nas manoplas (braço refeito por IK, cotovelo do mesmo lado);
#  2. pé a pé: se a malha do tênis/pé ainda ficar abaixo de +0,3 mm (montar q31, a aprovada já pisava 2,4 mm dentro), o pé sobe
#     por IK de 2 ossos até +0,4 mm. Os pés que estão no ar (passinhos, perna que passa por cima do tubo) só sobem junto.
import bpy, math
from mathutils import Vector, Matrix
T = r"D:\Pipa Verse\Pipa-Verse\tools"
exec(open(T + r"\agentes_12-11\t02_manobras_bike1\rodada5_pose\corrigir_pe_pedal.py", encoding="utf-8").read())
exec(open(T + r"\agentes_12-11\t02_manobras_bike1\rodada6_parado\medir_chao.py", encoding="utf-8").read())
DZ = 0.02139; ALVO_CHAO = 0.0004

def corrigir_chao(acao, acao_bike=None, sufixo='_TENIS1311'):
    nova = acao.replace('_APROVADA', '') + sufixo
    if nova in bpy.data.actions: bpy.data.actions.remove(bpy.data.actions[nova])
    a = bpy.data.actions[acao].copy(); a.name = nova; a.use_fake_user = True
    ligar(nova, acao_bike); sc = bpy.context.scene; fr = a.frame_range; log = {}
    d = Vector((0, 0, DZ))
    for f in range(int(fr[0]), int(fr[1]) + 1):
        sc.frame_set(f); upd()
        mao = {l: Wm(l + 'Hand') for l in ('Left', 'Right')}; cot = {l: P(l + 'ForeArm') for l in ('Left', 'Right')}
        pe = {l: Wm(l + 'Foot') for l in ('Left', 'Right')}; joe = {l: P(l + 'Leg') for l in ('Left', 'Right')}
        Mh = Wm('Hips'); Mh.translation = Mh.translation + d; setW('Hips', Mh)
        for l in ('Left', 'Right'):
            ik2(l + 'Arm', l + 'ForeArm', l + 'Hand', mao[l].translation, cot[l] + d); setW(l + 'Hand', mao[l])
            alvo = pe[l].copy(); alvo.translation = pe[l].translation + d
            ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', alvo.translation, joe[l] + d); setW(l + 'Foot', alvo)
        sub = {'Left': 0.0, 'Right': 0.0}
        for _ in range(4):
            s = sola_chao(); mudou = False
            for l in ('Left', 'Right'):
                z = min(s[l]) / 1000.0
                if z < 0.0003:
                    dd = ALVO_CHAO - z; Mf = Wm(l + 'Foot'); K = P(l + 'Leg')
                    ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', Mf.translation + Vector((0, 0, dd)), K)
                    Mn = Mf.copy(); Mn.translation = P(l + 'Foot'); setW(l + 'Foot', Mn); sub[l] += dd; mudou = True
            if not mudou: break
        _key('Hips', f)
        for l in ('Left', 'Right'):
            for b in ('Arm', 'ForeArm', 'Hand', 'UpLeg', 'Leg', 'Foot'): _key(l + b, f)
        log[f] = (round(sub['Left'] * 1000, 1), round(sub['Right'] * 1000, 1))
    return nova, {f: v for f, v in log.items() if v != (0.0, 0.0)}

# ---- mão × manopla (montar q14–21: a mão esquerda já entrava 1–3,8 mm na manopla na aprovada, com a bike a 38°).
# Correção mínima: a mão (com os dedos) sai pela face mais perto da manopla o quanto entra + 0,3 mm; braço por IK (cotovelo igual).
def _fundo_mao(l):
    vc, _ = _vs(CORPO); grips = [bpy.data.objects[n] for n in ('Grip', 'Grip.001')]
    mh = G.matrix_world @ G.pose.bones[l + 'Hand'].head
    gp = min(grips, key=lambda o: (o.matrix_world.translation - mh).length); planos, arv = _arv(gp)
    pior = 0.0; n_pior = None
    for i in _MAO_C[l]:
        p = vc[i]; ss = [(n.dot(p) - d, n) for n, d in planos]; s, n = max(ss, key=lambda x: x[0])
        if s < 0 and -s > pior: pior = -s; n_pior = n
    return pior, n_pior

def tirar_mao(acao, acao_bike=None, lados=('Left', 'Right')):
    ligar(acao, acao_bike); sc = bpy.context.scene; fr = bpy.data.actions[acao].frame_range; log = {}
    for f in range(int(fr[0]), int(fr[1]) + 1):
        sc.frame_set(f); upd(); tot = {}
        for l in lados:
            mov = Vector()
            for _ in range(8):
                pen, n = _fundo_mao(l)
                if pen <= 0.0: break
                Mh = Wm(l + 'Hand'); Mh.translation = Mh.translation + n * (pen + 0.0003); c = P(l + 'ForeArm')
                ik2(l + 'Arm', l + 'ForeArm', l + 'Hand', Mh.translation, c); setW(l + 'Hand', Mh); mov += n * (pen + 0.0003)
            if mov.length > 0:
                for b in ('Arm', 'ForeArm', 'Hand'): _key(l + b, f)
                tot[l] = round(mov.length * 1000, 2)
        if tot: log[f] = tot
    return log
