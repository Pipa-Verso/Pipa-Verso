# P01c 23/11/2026 — EMENDAS entre os clipes da remada (andar → entrada → laço → saída → andar).
# Medido: em relação ao shape (é pelo shape que o Skate.cs encaixa cada clipe), o pé de apoio ficava em lugares diferentes em cada
# clipe (tornozelo esquerdo: andar y −176 mm, entrada −82…−144, laço +34, saída −208…−244) e ainda escorregava dentro do clipe.
# Regra nova, igual nos quatro clipes:
#   • o SHAPE segue o tornozelo do pé de apoio (trilha do shape por quadro): o pé de apoio fica SEMPRE no mesmo ponto do shape, o
#     do andar (tornozelo esquerdo A; na saída, depois que o pé direito assenta, o tornozelo direito no ponto dele do andar);
#   • perto de cada emenda a pose de partida é misturada com a do clipe vizinho (rotações de todos os ossos + altura do quadril), e
#     depois de gerado o quadro da emenda recebe EXATAMENTE a pose do vizinho (v2), com a diferença diluída nos quadros ao lado.
# Funções: fonte(), trilha(), emenda_exata(). Usadas por emendas_fazer_*.py.
import bpy, math
from mathutils import Vector, Quaternion, Matrix
G = bpy.data.objects['Genies']; SK = bpy.data.objects['Skate']; sc = bpy.context.scene; P = G.pose.bones
M0 = Matrix(SK['SK_M0'])


def _upd(): bpy.context.view_layer.update()
def _usar(o, a):
    o.animation_data.action = a
    if o.animation_data.action_slot is None and a.slots: o.animation_data.action_slot = a.slots[0]
def _cb(a): return a.layers[0].strips[0].channelbag(a.slots[0])
def _ossos(a): return sorted({fc.data_path.split('"')[1] for fc in _cb(a).fcurves if fc.data_path.startswith('pose.bones["')})
def _ss(x): x = max(0.0, min(1.0, x)); return x * x * (3 - 2 * x)


def base(acao, f):
    """{osso: (location, quaternion)} + altura do quadril (espaço da armadura) da ação no quadro f."""
    a = bpy.data.actions[acao]; _usar(G, a); sc.frame_set(int(f), subframe=f - int(f)); _upd()      # f pode ser fracionário
    return {b: (P[b].location.copy(), P[b].rotation_quaternion.copy()) for b in _ossos(a)}, P['Hips'].matrix.translation.z


def fonte(orig, nome, misturas):
    """Cópia de `orig` com os quadros de emenda misturados: misturas = [(ação_ref, quadro_ref, {quadro: peso})].
    Mistura as rotações de todos os ossos e a ALTURA do quadril (a posição horizontal do corpo não importa: o shape segue o pé)."""
    velha = bpy.data.actions.get(nome)
    if velha: bpy.data.actions.remove(velha)
    a = bpy.data.actions[orig].copy(); a.name = nome; a.use_fake_user = True; ossos = _ossos(a)
    for mis in misturas:
        ref_a, ref_q, pesos = mis[:3]; fixos = mis[3] if len(mis) > 3 else ()      # ossos que usam sempre o quadro ref_q (não acompanham o movimento do vizinho)
        ref_fix = base(ref_a, ref_q)[0] if fixos else {}
        for f, w in pesos.items():
            rq = ref_q
            if isinstance(w, tuple): w, rq = w                       # (peso, quadro do vizinho): a mistura acompanha o MOVIMENTO do vizinho
            ref, zref = base(ref_a, rq)
            if fixos and len(mis) > 4 and f in mis[4]: ref_fix = base(ref_a, mis[4][f])[0]      # os ossos 'fixos' seguem o vizinho numa fase própria (freando)
            _usar(G, a); sc.frame_set(f); _upd()
            for b in ossos:
                if b not in ref: continue
                q0 = P[b].rotation_quaternion.copy(); q1 = (ref_fix[b][1] if b in fixos else ref[b][1]).copy()
                if q0.dot(q1) < 0: q1.negate()
                P[b].rotation_quaternion = q0.slerp(q1, w)
                if b != 'Hips': P[b].location = P[b].location.lerp(ref[b][0], w)
            _upd(); m = P['Hips'].matrix.copy(); m.translation.z = m.translation.z * (1 - w) + zref * w; P['Hips'].matrix = m; _upd()
            for b in ossos:
                P[b].keyframe_insert("rotation_quaternion", frame=f); P[b].keyframe_insert("location", frame=f)
    return a


def _rel(osso):
    """Posição do osso em relação ao shape (mm não: metros), quadro atual."""
    return (SK.matrix_world @ M0.inverted()).inverted() @ (G.matrix_world @ P[osso].head)


def trilha(corpo, skate_orig, nome, regra):
    """Ação do shape `nome` (cópia de skate_orig) com location por quadro: regra(f) → (osso âncora, ponto alvo em relação ao shape) ou
    None (quadro livre: interpola a posição do shape entre os vizinhos com âncora). O shape só anda no plano (x, y)."""
    velha = bpy.data.actions.get(nome)
    if velha: bpy.data.actions.remove(velha)
    s = bpy.data.actions[skate_orig].copy(); s.name = nome; s.use_fake_user = True
    a = bpy.data.actions[corpo]; n = int(a.frame_range[1]) + 1; _usar(G, a); _usar(SK, s); loc = {}
    base_loc = None
    for f in range(n):
        sc.frame_set(f); _upd()
        if base_loc is None: base_loc = SK.location.copy()
        r = regra(f)
        if r is None: continue
        osso, alvo = r; d = _rel(osso) - Vector(alvo); l = SK.location.copy(); l.x += d.x; l.y += d.y; loc[f] = l
    fs = sorted(loc)
    for f in range(n):
        if f in loc: continue
        a_ = max([x for x in fs if x < f], default=None); b_ = min([x for x in fs if x > f], default=None)
        if a_ is None: loc[f] = loc[b_].copy()
        elif b_ is None: loc[f] = loc[a_].copy()
        else: loc[f] = loc[a_].lerp(loc[b_], _ss((f - a_) / (b_ - a_)))
    for f in range(n):
        SK.location = loc[f]; SK.keyframe_insert("location", frame=f)
    for fc in _cb(s).fcurves:
        if fc.data_path == "location":
            for kp in fc.keyframe_points: kp.interpolation = 'LINEAR'
    return s


def emenda_exata(acao, quadro, ref_acao, ref_quadro, vizinhos):
    """O quadro `quadro` de `acao` recebe exatamente a pose de ref_acao[ref_quadro] (rotações de todos os ossos + altura do quadril); a
    diferença é diluída nos vizinhos {quadro: peso}. Tudo nas curvas (sem tocar na posição horizontal do corpo)."""
    a = bpy.data.actions[acao]; r = bpy.data.actions[ref_acao]; ca = _cb(a); cr = _cb(r)
    Rh = G.data.bones['Hips'].matrix_local.to_3x3()
    alvo = dict(vizinhos); alvo[quadro] = 1.0
    for b in _ossos(a):
        dp = f'pose.bones["{b}"].rotation_quaternion'
        fa = [ca.fcurves.find(dp, index=i) for i in range(4)]; fr = [cr.fcurves.find(dp, index=i) for i in range(4)]
        if None in fa or None in fr: continue
        qe = Quaternion([fc.evaluate(quadro) for fc in fa]); qr = Quaternion([fc.evaluate(ref_quadro) for fc in fr])
        if qe.dot(qr) < 0: qr.negate()
        dq = qr @ qe.inverted()                                     # rotação que leva a pose da borda à do vizinho
        for f, w in alvo.items():
            q = Quaternion([fc.evaluate(f) for fc in fa]); q2 = (Quaternion().slerp(dq, w) @ q) if w < 1.0 else qr.copy()
            if q2.dot(q) < 0: q2.negate()
            for i, fc in enumerate(fa):
                for kp in fc.keyframe_points:
                    if round(kp.co[0]) == f: kp.co[1] = q2[i]; kp.handle_left[1] = q2[i]; kp.handle_right[1] = q2[i]
        for fc in fa: fc.update()
    # altura do quadril: só a componente vertical (mundo) da location
    dp = 'pose.bones["Hips"].location'; fa = [ca.fcurves.find(dp, index=i) for i in range(3)]; fr = [cr.fcurves.find(dp, index=i) for i in range(3)]
    if None not in fa and None not in fr:
        le = Vector([fc.evaluate(quadro) for fc in fa]); lr = Vector([fc.evaluate(ref_quadro) for fc in fr]); dw = Rh @ (lr - le); dl = Rh.inverted() @ Vector((0, 0, dw.z))
        for f, w in alvo.items():
            for i, fc in enumerate(fa):
                for kp in fc.keyframe_points:
                    if round(kp.co[0]) == f: kp.co[1] += dl[i] * w; kp.handle_left[1] += dl[i] * w; kp.handle_right[1] += dl[i] * w
        for fc in fa: fc.update()
