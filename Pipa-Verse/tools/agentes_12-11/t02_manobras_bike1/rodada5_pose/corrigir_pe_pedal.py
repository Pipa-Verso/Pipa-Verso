# t02 rodada5-pose (13/11/2026) — correção MÍNIMA do pé no pedal nas poses aprovadas da BMX (Lei do Eduardo item 5:
# nada entra em nada ≤ 1 mm). Causa: os geradores aprovados encostavam a sola do PÉ DO CORPO (Default, descalço) num topo
# ESTIMADO do pedal (centro + 11,5 mm); no jogo o jogador usa o tênis Tenis_T2_M, mais grosso na sola/biqueira → entra 4–7 mm.
# O que faz, em cada quadro: mede a malha do tênis + pé do corpo contra o casco do SEU pedal; se entra (ou ficou > 1 mm
# acima de onde estava encostado), sobe o tornozelo ao longo do "para cima" da bike o necessário (alvo: 0,3 mm de folga),
# refaz a perna com IK de 2 ossos mantendo o plano do joelho (polo = joelho atual) e devolve ao pé a MESMA rotação no mundo
# (tornozelo não muda de ângulo além do que a canela gira por ~mm). Grava só UpLeg/Leg/Foot do lado corrigido, nas cópias
# <acao>_PEDAL1311 (as _APROVADA ficam intactas no arquivo para comparar).
import bpy, math
from mathutils import Vector, Matrix
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\agentes_12-11\t02_manobras_bike1\rodada5_pose\medir_pe_pedal.py", encoding="utf-8").read())

def upd(): bpy.context.view_layer.update()
def Wm(b): return G.matrix_world @ G.pose.bones[b].matrix
def P(b): return Wm(b).translation.copy()
def setW(b, M): G.pose.bones[b].matrix = G.matrix_world.inverted() @ M; upd()
def rotW(b, q):
    M = Wm(b); p = M.translation.copy(); setW(b, Matrix.Translation(p) @ q.to_matrix().to_4x4() @ Matrix.Translation(-p) @ M)
def ik2(a, b, c, alvo, polo):
    A, B, C = P(a), P(b), P(c); la = (B - A).length; lb = (C - B).length
    d = alvo - A; dist = min(d.length, (la + lb) * 0.999); n = d.normalized()
    ca = max(-1, min(1, (la * la + dist * dist - lb * lb) / (2 * la * dist))); sa = math.sqrt(1 - ca * ca)
    pp = polo - A; pp = (pp - n * pp.dot(n)).normalized()
    rotW(a, (B - A).rotation_difference(n * la * ca + pp * la * sa)); B, C = P(b), P(c); rotW(b, (C - B).rotation_difference(A + n * dist - B))
    return (P(c) - alvo).length

ALVO = 0.0003   # folga desejada (m) entre a malha do pé e o pedal

def copiar(acao):
    nova = acao.replace('_APROVADA', '') + '_PEDAL1311'
    old = bpy.data.actions.get(nova)
    if old: bpy.data.actions.remove(old)
    a = bpy.data.actions[acao].copy(); a.name = nova; a.use_fake_user = True; return nova

def _key(b, f):
    pb = G.pose.bones[b]; pb.keyframe_insert('location', frame=f)
    pb.keyframe_insert('rotation_quaternion' if pb.rotation_mode == 'QUATERNION' else 'rotation_euler', frame=f)

def corrigir(acao, acao_bike=None, passadas=5):
    nova = copiar(acao); sc = bpy.context.scene
    G.animation_data.action = bpy.data.actions[nova]
    if G.animation_data.action_slot is None: G.animation_data.action_slot = G.animation_data.action.slots[0]
    R.animation_data_create(); R.animation_data.action = bpy.data.actions[acao_bike] if acao_bike else None
    if acao_bike and R.animation_data.action_slot is None: R.animation_data.action_slot = R.animation_data.action.slots[0]
    fr = bpy.data.actions[nova].frame_range; log = {}
    for f in range(int(fr[0]), int(fr[1]) + 1):
        sc.frame_set(f); upd(); sub = {'Left': 0.0, 'Right': 0.0}
        for _ in range(passadas):
            m = medir_quadro(); mudou = False
            up = (R.matrix_world.to_3x3() @ Vector((0, 0, 1))).normalized()
            for l in ('Left', 'Right'):
                pp = m['pe_' + l]
                if pp['sobe_mm'] > 0: delta = pp['sobe_mm'] / 1000.0 + ALVO
                elif pp['PE_X_PEDAL_mm'] > 0.9: delta = -(pp['PE_X_PEDAL_mm'] / 1000.0 - ALVO)   # flutuando > 1 mm: desce
                else: continue
                Mf = Wm(l + 'Foot'); K = P(l + 'Leg')
                ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', Mf.translation + up * delta, K + (K - (P(l + 'UpLeg') + Mf.translation) * 0.5) * 0.5)
                Mn = Mf.copy(); Mn.translation = P(l + 'Foot'); setW(l + 'Foot', Mn)
                sub[l] += delta; mudou = True
            if not mudou: break
        for l in ('Left', 'Right'):
            if sub[l] != 0:
                for b in ('UpLeg', 'Leg', 'Foot'): _key(l + b, f)
        log[f] = (round(sub['Left'] * 1000, 2), round(sub['Right'] * 1000, 2))
    return nova, log


# ---- versão 2 (13/11): só subir o pé 22–36 mm dobra mais o joelho e a canela gira → tornozelo passou de −20° (lei).
# Então o CORPO INTEIRO sobe junto o quanto os pés subiram (média dos dois, suavizada no tempo): pernas ficam com a mesma
# geometria da pose aprovada (mesmos ângulos), as mãos ficam exatamente onde estavam nas manoplas (braço refeito por IK com o
# cotovelo no mesmo lado) e o resto (±mm) é acertado pé a pé pelo laço de contato.
def _suave(vals, sigma=2.0, laco=True):
    n = len(vals); out = []
    for i in range(n):
        acc = w = 0.0
        for j in range(n):
            d = abs(i - j)
            if laco: d = min(d, n - 1 - d) if n > 1 else d
            k = math.exp(-(d * d) / (2 * sigma * sigma)); acc += vals[j] * k; w += k
        out.append(acc / w)
    return out

def corrigir2(acao, acao_bike=None, laco=True, fator=1.0, passadas=6, soma=None, lado=None):
    """lado: {quadro: m} desloca o quadril para a ESQUERDA da bike (+) / direita (−), p/ a coxa sair do selim."""
    nova1, log1 = corrigir(acao, acao_bike, passadas)          # 1ª passada só para saber quanto cada pé precisa subir
    fs = sorted(log1); media = [(log1[f][0] + log1[f][1]) / 2000.0 * fator for f in fs]
    if laco: media[-1] = media[0]
    dz = dict(zip(fs, _suave(media, 2.0, laco)))
    if soma: dz = {f: dz[f] + soma.get(f, 0.0) for f in dz}
    if laco: dz[fs[-1]] = dz[fs[0]]
    nova = copiar(acao); sc = bpy.context.scene
    G.animation_data.action = bpy.data.actions[nova]
    R.animation_data_create(); R.animation_data.action = bpy.data.actions[acao_bike] if acao_bike else None
    if acao_bike and R.animation_data.action_slot is None: R.animation_data.action_slot = R.animation_data.action.slots[0]
    log = {}
    for f in fs:
        sc.frame_set(f); upd()
        up = (R.matrix_world.to_3x3() @ Vector((0, 0, 1))).normalized(); d = dz[f] * up + (lado.get(f, 0.0) if lado else 0.0) * (R.matrix_world.to_3x3() @ Vector((1, 0, 0))).normalized()
        mao = {l: Wm(l + 'Hand') for l in ('Left', 'Right')}; cot = {l: P(l + 'ForeArm') for l in ('Left', 'Right')}
        pe = {l: Wm(l + 'Foot') for l in ('Left', 'Right')}; joe = {l: P(l + 'Leg') for l in ('Left', 'Right')}
        Mh = Wm('Hips'); Mh.translation = Mh.translation + d; setW('Hips', Mh)
        for l in ('Left', 'Right'):
            ik2(l + 'Arm', l + 'ForeArm', l + 'Hand', mao[l].translation, cot[l] + d)
            setW(l + 'Hand', mao[l])
            alvo = pe[l].copy(); alvo.translation = pe[l].translation + d
            ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', alvo.translation, joe[l] + d)
            setW(l + 'Foot', alvo)
        sub = {'Left': 0.0, 'Right': 0.0}
        for _ in range(passadas):
            m = medir_quadro(); mudou = False
            for l in ('Left', 'Right'):
                pp = m['pe_' + l]
                if pp['sobe_mm'] > 0: delta = pp['sobe_mm'] / 1000.0 + ALVO
                elif pp['PE_X_PEDAL_mm'] > 0.9: delta = -(pp['PE_X_PEDAL_mm'] / 1000.0 - ALVO)
                else: continue
                Mf = Wm(l + 'Foot'); K = P(l + 'Leg')
                ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', Mf.translation + up * delta, K)
                Mn = Mf.copy(); Mn.translation = P(l + 'Foot'); setW(l + 'Foot', Mn)
                sub[l] += delta; mudou = True
            if not mudou: break
        _key('Hips', f)
        for l in ('Left', 'Right'):
            for b in ('Arm', 'ForeArm', 'Hand', 'UpLeg', 'Leg', 'Foot'): _key(l + b, f)
        log[f] = (round(dz[f] * 1000, 1), round(sub['Left'] * 1000, 1), round(sub['Right'] * 1000, 1))
    bpy.data.actions.remove(bpy.data.actions[nova1]) if nova1 != nova and nova1 in bpy.data.actions else None
    return nova, log


# ---- coxa × selim (13/11): no sprint a bike balança ±6° e a coxa de dentro raspa o bico do selim (já na aprovada: até 6,5 mm;
# com o corpo 28 mm mais alto: até 15,6 mm). Correção mínima: o joelho abre para FORA girando a perna em volta do eixo
# quadril–tornozelo (pé fica onde está, mesma rotação), 0,5° por passo até a coxa sair do selim (≤ 0,5 mm).
_DIRS6 = [Vector(v) for v in ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1))]
_GRC = {g.index: g.name for g in CORPO.vertex_groups}
_DONOC = [(_GRC[max(v.groups, key=lambda x: x.weight).group] if v.groups else '') for v in CORPO.data.vertices]
_COXA = {l: [v.index for v in CORPO.data.vertices if v.groups and _GRC[max(v.groups, key=lambda x: x.weight).group].startswith(l + 'UpLeg')] for l in ('Left', 'Right')}

def coxa_no_selim(l, seat):
    vc, _ = _vs(CORPO); sv, sp = _vs(seat); arv = BVHTree.FromPolygons(sv, sp); pior = 0.0
    for i in _COXA[l]:
        p = vc[i]; loc, nrm, idx, d = arv.find_nearest(p, 0.05)
        if loc is None: continue
        n = sum(1 for dd in _DIRS6 if (h := arv.ray_cast(p + dd * 0.0005, dd, 0.5))[0] is not None and h[1].dot(dd) > 0)
        if n >= 5: pior = max(pior, d)
    # e o contrário: vértice do selim dentro da coxa (a quina do selim atravessa a face da coxa entre dois vértices)
    cp = [tuple(pg.vertices) for pg in CORPO.data.polygons]
    ab = BVHTree.FromPolygons(vc, cp)
    for p in sv:
        loc, nrm, idx, d = ab.find_nearest(p, 0.05)
        if loc is None or not _DONOC[cp[idx][0]].startswith(l + 'UpLeg'): continue
        n = sum(1 for dd in _DIRS6 if (h := ab.ray_cast(p + dd * 0.0005, dd, 0.6))[0] is not None and h[1].dot(dd) > 0)
        if n >= 5: pior = max(pior, d)
    return pior

def abrir_joelho(acao, acao_bike=None, max_graus=20.0):
    from mathutils import Quaternion
    seat = bpy.data.objects['Seat']; sc = bpy.context.scene
    G.animation_data.action = bpy.data.actions[acao]
    R.animation_data_create(); R.animation_data.action = bpy.data.actions[acao_bike] if acao_bike else None
    fr = bpy.data.actions[acao].frame_range; log = {}
    for f in range(int(fr[0]), int(fr[1]) + 1):
        sc.frame_set(f); upd(); g = {}
        for l in ('Left', 'Right'):
            ang = 0.0; pen = coxa_no_selim(l, seat)
            if pen <= 0.0005: continue
            Mf = Wm(l + 'Foot'); H = P(l + 'UpLeg'); A = Mf.translation.copy(); eixo = (A - H).normalized()
            fora = (R.matrix_world.to_3x3() @ Vector((1 if l == 'Left' else -1, 0, 0))).normalized()   # x = esquerda da bike
            while pen > 0.0005 and ang < max_graus:
                K = P(l + 'Leg'); kr = K - H; kr_perp = kr - eixo * kr.dot(eixo)
                s = 1.0 if kr_perp.cross(eixo).dot(fora) * 0 + (Quaternion(eixo, math.radians(0.5)) @ kr_perp).dot(fora) > kr_perp.dot(fora) else -1.0
                q = Quaternion(eixo, math.radians(0.5 * s)); polo = H + q @ kr
                ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', A, polo); setW(l + 'Foot', Mf)
                ang += 0.5; pen = coxa_no_selim(l, seat)
            for b in ('UpLeg', 'Leg', 'Foot'): _key(l + b, f)
            g[l] = (round(ang, 1), round(pen * 1000, 1))
        if g: log[f] = g
    return log


def _girar_joelho(l, graus):
    from mathutils import Quaternion
    Mf = Wm(l + 'Foot'); H = P(l + 'UpLeg'); A = Mf.translation.copy(); eixo = (A - H).normalized()
    fora = (R.matrix_world.to_3x3() @ Vector((1 if l == 'Left' else -1, 0, 0))).normalized()
    kr = P(l + 'Leg') - H; kp = kr - eixo * kr.dot(eixo)
    s = 1.0 if (Quaternion(eixo, math.radians(1.0)) @ kp).dot(fora) > kp.dot(fora) else -1.0
    ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', A, H + Quaternion(eixo, math.radians(graus * s)) @ kr); setW(l + 'Foot', Mf)

def abrir_joelho2(acao, acao_bike=None, max_graus=35.0, laco=True):
    """Acha, quadro a quadro, quantos graus cada joelho precisa abrir para a coxa sair do selim; envelope suave no tempo
    (máximo local ±2 q + gaussiana σ 1,5) para não dar tranco; aplica e grava."""
    seat = bpy.data.objects['Seat']; sc = bpy.context.scene
    G.animation_data.action = bpy.data.actions[acao]
    R.animation_data_create(); R.animation_data.action = bpy.data.actions[acao_bike] if acao_bike else None
    fr = bpy.data.actions[acao].frame_range; fs = list(range(int(fr[0]), int(fr[1]) + 1)); prec = {'Left': [], 'Right': []}
    for f in fs:
        for l in ('Left', 'Right'):
            sc.frame_set(f); upd(); a = 0.0
            if coxa_no_selim(l, seat) > 0.0005:
                lo, hi = 0.0, max_graus
                for _ in range(8):
                    mid = (lo + hi) / 2; sc.frame_set(f); upd(); _girar_joelho(l, mid)
                    if coxa_no_selim(l, seat) > 0.0003: lo = mid
                    else: hi = mid
                a = hi
            prec[l].append(a)
    n = len(fs); apl = {}
    for l in ('Left', 'Right'):
        env = [max(prec[l][(i + k) % n if laco else min(n - 1, max(0, i + k))] for k in range(-2, 3)) for i in range(n)]
        sm = _suave(env, 1.5, laco); apl[l] = [max(a, b) for a, b in zip(sm, prec[l])]
    for i, f in enumerate(fs):
        sc.frame_set(f); upd(); mud = False
        for l in ('Left', 'Right'):
            if apl[l][i] > 0.05:
                _girar_joelho(l, apl[l][i]); mud = True
        if mud:
            for l in ('Left', 'Right'):
                for b in ('UpLeg', 'Leg', 'Foot'): _key(l + b, f)
    return {f: (round(prec['Left'][i], 1), round(apl['Left'][i], 1), round(prec['Right'][i], 1), round(apl['Right'][i], 1)) for i, f in enumerate(fs) if apl['Left'][i] > 0.05 or apl['Right'][i] > 0.05}
