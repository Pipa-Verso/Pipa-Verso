# 11/11/2026 — mãos do Digo menores (Eduardo: "mão de macaco", "as mãos estão do mesmo tamanho do antebraço").
# Na forma 'Digo' aprovada (v14) a mão mede 0,234 m do punho da PELE à ponta do dedo médio, mais que o antebraço
# (0,200 m, cotovelo->punho da pele). Aqui a mão encolhe por um mapa SUAVE a partir do punho da pele:
#   - ao longo do eixo punho->ponta: comprimento novo = integral de s(t), com s indo de 1 (no punho) a S_LEN em R m
#     (sem degrau: o punho e o antebraço não mudam, a compressão entra aos poucos na palma);
#   - em volta do eixo (largura/espessura): escala S_PERP, maior que S_LEN para a mão continuar gordinha.
# Os ossos dos dedos vão junto pelo MESMO mapa (no referencial da pele, que no braço inteiro fica deslocada T do osso),
# sem girar (a orientação dos ossos *Bind fica a mesma). Só muda a shape key 'Digo' do corpo; Base/Forte, roupas e
# antebraço ficam iguais (moletom chega a -1,3 cm do punho: nada antes do punho se mexe).
import bpy, numpy as np

ALVO = 0.150      # m, punho da pele -> ponta do dedo médio (antebraço da pele = 0,200 -> 0,75)
R = 0.06          # m de transição na palma
S_PERP = 0.84
CORPO = 'Digo_genies_6_pele'
ESQ = 'Esq_Digo_genies'
W0 = np.array([0.4813, 0.0559, 0.9028]); E0 = np.array([0.3068, 0.0711, 1.0036])   # punho/cotovelo do osso (lado E)


def passo(t):
    t = np.clip(t, 0, 1); return t * t * (3 - 2 * t)


def int_passo(t):   # integral de passo de 0 a t (t em unidades de R), t>=0
    tc = np.clip(t, 0, 1)
    return np.where(t < 1, tc ** 3 - tc ** 4 / 2, 0.5 + (t - 1))


def quadro(D, B, sg):
    """punho da pele, eixo e comprimento atual, para o lado sg (+1 E, -1 D)."""
    W = W0 * [sg, 1, 1]; E = E0 * [sg, 1, 1]
    ax = (W - E) / np.linalg.norm(W - E)
    L = (B[:, 0] * sg) > 0
    t = (B - W) @ ax; pp = B - W - np.outer(t, ax)
    m = L & (np.abs(t) < 0.005) & (np.linalg.norm(pp, axis=1) < 0.08)
    Ws = D[m].mean(0)
    return W, Ws


def mapa(X, Ws, e, s_len):
    t = (X - Ws) @ e
    perp = X - Ws - np.outer(t, e)
    tp = np.maximum(t, 0)
    u = tp / R
    tau = R * (u - (1 - s_len) * int_passo(u))           # integral de 1-(1-s)*passo
    sp = 1 - (1 - S_PERP) * passo(u)
    novo = Ws + np.outer(np.where(t > 0, tau, t), e) + perp * sp[:, None]
    return novo


def aplicar(alvo=ALVO):
    o = bpy.data.objects[CORPO]; me = o.data; kb = me.shape_keys.key_blocks; n = len(me.vertices)
    x = np.zeros(n * 3); kb['Digo'].data.foreach_get('co', x); D = x.reshape(-1, 3)
    x = np.zeros(n * 3); kb['Base'].data.foreach_get('co', x); B = x.reshape(-1, 3)
    arm = bpy.data.objects[ESQ]
    rel = {}
    novoD = D.copy()
    jun = {}
    for sg, lado in ((1, 'Left'), (-1, 'Right')):
        W, Ws = quadro(D, B, sg); T = Ws - W
        gi = o.vertex_groups[lado + 'HandMiddle3Bind'].index
        idx = [v.index for v in me.vertices for g in v.groups if g.group == gi and g.weight > 0.3]
        tip = D[idx][np.argmax(np.linalg.norm(D[idx] - Ws, axis=1))]
        L0 = float(np.linalg.norm(tip - Ws)); e = (tip - Ws) / L0
        # comprimento novo = R*(u - (1-s)*0.5) com u = L0/R  ->  s
        s_len = 1 - (L0 / R - alvo / R) / (L0 / R - 0.5)
        lado_ok = (B[:, 0] * sg) > 0.30
        dist_eixo = np.linalg.norm((D - Ws) - np.outer((D - Ws) @ e, e), axis=1)
        sel = lado_ok & (dist_eixo < 0.15) & (((D - Ws) @ e) > -0.001)
        novoD[sel] = mapa(D[sel], Ws, e, s_len)
        jun[lado] = (Ws, e, s_len, T)
        rel[lado] = dict(antes=L0, s_len=round(float(s_len), 4), n=int(sel.sum()), T=np.round(T, 4).tolist())
    kb['Digo'].data.foreach_set('co', novoD.ravel())
    me.update()
    # ossos dos dedos (e ponta do osso da mão) pelo mesmo mapa, no referencial da pele
    bpy.context.view_layer.objects.active = arm
    for ob in bpy.context.selected_objects: ob.select_set(False)
    arm.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    for b in arm.data.edit_bones:
        for lado, (Ws, e, s_len, T) in jun.items():
            if b.name.startswith(lado + 'Hand') and b.name != lado + 'HandBind':
                h = np.array(b.head); v = np.array(b.tail) - h
                hn = mapa((h + T)[None], Ws, e, s_len)[0] - T
                b.head = tuple(map(float, hn)); b.tail = tuple(map(float, hn + v))
    bpy.ops.object.mode_set(mode='OBJECT')
    return rel


def restaurar():
    """Volta a mão ao v14: forma 'Digo' e ossos da mão copiados do Digo de referência (ANTES_*)."""
    src = bpy.data.objects['ANTES_' + CORPO].data.shape_keys.key_blocks['Digo']
    dst = bpy.data.objects[CORPO].data.shape_keys.key_blocks['Digo']
    n = len(src.data); x = np.zeros(n * 3); src.data.foreach_get('co', x); dst.data.foreach_set('co', x)
    bpy.data.objects[CORPO].data.update()
    ref = bpy.data.objects['ANTES_Esq_Digo'].data.bones
    arm = bpy.data.objects[ESQ]
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode='EDIT')
    for b in arm.data.edit_bones:
        if 'Hand' in b.name:
            b.head = ref[b.name].head_local; b.tail = ref[b.name].tail_local
    bpy.ops.object.mode_set(mode='OBJECT')


def juntas_no_anel(T_por_lado=None):
    """Recoloca cada junta dos dedos no MESMO lugar relativo à pele que ela tem no corpo Base do Genies (onde as juntas
    encaixam): anel de pele em volta da junta no Base (fatia de 3 mm, raio 1,4 cm) -> centro do mesmo anel na forma
    'Digo' nova + desvio da junta ao centro no Base (escalado pelo raio do anel). Osso = ponto na pele - T (o braço da
    forma 'Digo' inteira fica deslocado T do esqueleto: assim a mão guarda a mesma relação que punho e cotovelo)."""
    o = bpy.data.objects[CORPO]; me = o.data; kb = me.shape_keys.key_blocks; n = len(me.vertices)
    x = np.zeros(n * 3); kb['Digo'].data.foreach_get('co', x); D = x.reshape(-1, 3)
    x = np.zeros(n * 3); kb['Base'].data.foreach_get('co', x); B = x.reshape(-1, 3)
    arm = bpy.data.objects[ESQ]; ref = bpy.data.objects['ANTES_Esq_Digo'].data.bones
    rel = {}
    novos = {}
    for sg, lado in ((1, 'Left'), (-1, 'Right')):
        A0 = bpy.data.objects['ANTES_' + CORPO].data.shape_keys.key_blocks['Digo']
        y = np.zeros(n * 3); A0.data.foreach_get('co', y); DA = y.reshape(-1, 3)
        W, Ws = quadro(DA, B, sg); T = Ws - W
        for f in ('Thumb', 'Index', 'Middle', 'Ring', 'Pinky'):
            J = [np.array(ref[f'{lado}Hand{f}{i}Bind'].head_local) for i in (1, 2, 3)]
            for i in range(3):
                d = (J[i + 1] - J[i]) if i < 2 else (J[2] - J[1]); d /= np.linalg.norm(d)
                t = (B - J[i]) @ d; pp = np.linalg.norm(B - J[i] - np.outer(t, d), axis=1)
                for k in (1.0, 1.5, 2.0, 3.0):   # alarga a fatia até ter pele em volta (polegar 1 fica na palma)
                    m = (np.abs(t) < 0.003 * k) & (pp < 0.014 * k) & ((B[:, 0] * sg) > 0.3)
                    if m.sum() >= 6: break
                cB = B[m].mean(0); cN = D[m].mean(0)
                rB = np.linalg.norm(B[m] - cB, axis=1).mean(); rN = np.linalg.norm(D[m] - cN, axis=1).mean()
                novos[f'{lado}Hand{f}{i + 1}Bind'] = cN + (J[i] - cB) * (rN / rB) - T
                rel[f'{lado}Hand{f}{i + 1}Bind'] = int(m.sum())
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode='EDIT')
    for nome, h in novos.items():
        b = arm.data.edit_bones[nome]; v = np.array(ref[nome].tail_local) - np.array(ref[nome].head_local)
        b.head = tuple(map(float, h)); b.tail = tuple(map(float, h + v))
    bpy.ops.object.mode_set(mode='OBJECT')
    return rel
