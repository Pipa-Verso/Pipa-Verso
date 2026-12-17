"""Ajusta as proporcoes do corpo base MPFB as de uma geracao Hunyuan.

Roda dentro do Blender ao vivo. Mede o Hunyuan (virilha, pescoco, linha dos
bracos, alcance da mao) e procura valores de morphs do MPFB que reproduzam as
mesmas razoes em relacao a altura. A escala final para a altura certa e feita
depois, uniforme.
"""
import os
import bpy
import numpy as np
from bl_ext.blender_org.mpfb.services.targetservice import TargetService
from bl_ext.blender_org.mpfb.services.locationservice import LocationService

LIMITE = 1.5  # estilo cartoon passa do limite padrao (1.0) dos morphs
TARGETS = os.path.join(LocationService.get_mpfb_data('targets'))

# parametro -> lista de (arquivo base sem -incr/-decr, sinal)
PARAMS = {
    'pernas': ['legs/l-upperleg-scale-vert', 'legs/r-upperleg-scale-vert',
               'legs/l-lowerleg-scale-vert', 'legs/r-lowerleg-scale-vert'],
    'cabeca': ['head/head-scale-vert', 'head/head-scale-horiz', 'head/head-scale-depth'],
    'tronco': ['torso/torso-scale-vert'],
    'bracos': ['arms/measure-upperarm-length', 'arms/measure-lowerarm-length'],
    'pescoco': ['neck/neck-scale-vert'],
}


def carregar_targets(corpo):
    """Carrega cada par incr/decr como shape key (peso 0) e devolve os nomes."""
    nomes = {}
    for p, bases in PARAMS.items():
        nomes[p] = []
        for base in bases:
            par = []
            for lado in ('incr', 'decr'):
                arq = os.path.join(TARGETS, f'{base}-{lado}.target.gz')
                nome = 'fit-' + os.path.basename(base) + '-' + lado
                if corpo.data.shape_keys is None or nome not in corpo.data.shape_keys.key_blocks:
                    TargetService.load_target(corpo, arq, weight=0.0, name=nome)
                par.append(nome)
            nomes[p].append(par)
    return nomes


def aplicar(corpo, nomes, valores):
    kb = corpo.data.shape_keys.key_blocks
    for p, pares in nomes.items():
        v = valores.get(p, 0.0)
        for inc, dec in pares:
            kb[inc].value = max(v, 0.0)
            kb[dec].value = max(-v, 0.0)
    bpy.context.view_layer.update()


def _co(obj, grupo=None):
    dg = bpy.context.evaluated_depsgraph_get()
    ev = obj.evaluated_get(dg)
    me = ev.to_mesh()
    co = np.empty(len(me.vertices) * 3)
    me.vertices.foreach_get('co', co)
    co = co.reshape(-1, 3)
    ev.to_mesh_clear()
    mw = np.array(obj.matrix_world)
    co = co @ mw[:3, :3].T + mw[:3, 3]
    co[:, 0] -= obj.location.x  # medidas relativas ao proprio objeto
    co[:, 1] -= obj.location.y
    return co


def _grupo_idx(obj, nome):
    gi = obj.vertex_groups[nome].index
    return np.array([v.index for v in obj.data.vertices if any(g.group == gi for g in v.groups)])


def virilha(co, H):
    """Subindo a partir das canelas: primeiro z em que o vao central entre as
    pernas some e continua sumido por 3 fatias seguidas."""
    x, z = co[:, 0], co[:, 2]
    seguidas, primeiro = 0, None
    for zz in np.arange(0.2 * H, 0.7 * H, 0.005 * H):
        s = (z > zz) & (z < zz + 0.008 * H) & (np.abs(x) < 0.1 * H)
        tem_vao = False
        if s.sum() >= 4:
            xs = np.sort(x[s])
            g = np.diff(xs)
            k = np.argmax(g)
            tem_vao = g[k] > 0.012 * H and abs((xs[k] + xs[k + 1]) / 2) < 0.03 * H
        if tem_vao:
            seguidas, primeiro = 0, None
        else:
            primeiro = zz if primeiro is None else primeiro
            seguidas += 1
            if seguidas >= 3:
                return primeiro
    return 0.47 * H


def pescoco(co, H, z_ombro):
    x, z = co[:, 0], co[:, 2]
    melhor, zb = 1e9, None
    for zz in np.arange(z_ombro + 0.02 * H, H - 0.1 * H, 0.004 * H):
        s = (z > zz) & (z < zz + 0.006 * H) & (np.abs(x) < 0.12 * H)
        if s.sum() < 6:
            continue
        w = np.percentile(x[s], 95) - np.percentile(x[s], 5)
        if w < melhor:
            melhor, zb = w, zz
    return zb


def medir_hunyuan(hy, desconto_cabelo=0.0):
    co = _co(hy)
    H = co[:, 2].max() - desconto_cabelo
    x, z = co[:, 0], co[:, 2]
    span = np.abs(x).max()
    fora = np.abs(x) > 0.55 * span
    z_braco = float(np.median(z[fora]))
    ponta = float(np.percentile(np.abs(x[fora]), 99.5))
    return dict(H=H, virilha=virilha(co, H), pescoco=pescoco(co, H, z_braco), ombro=z_braco, ponta=ponta)


def medir_corpo(corpo, idx):
    co = _co(corpo)
    co[:, 2] -= co[idx['body'], 2].min()  # morphs de perna nao re-apoiam o pe no chao
    corpo_vis = co[idx['body']]
    H = corpo_vis[:, 2].max()
    ombro = co[idx['joint-l-shoulder']].mean(0)
    ponta = co[idx['joint-l-finger-3-4']].mean(0)
    return dict(H=H, virilha=virilha(corpo_vis, H), pescoco=pescoco(corpo_vis, H, ombro[2]),
                ombro=float(ombro[2]), ombro_x=float(ombro[0]),
                alcance=float(np.linalg.norm(ponta - ombro)))


def erro(mc, mh):
    """Diferenca das razoes (corpo vs hunyuan), em fracao da altura."""
    alcance_h = mh['ponta'] - mc['ombro_x'] * mh['H'] / mc['H']  # T-pose: ombro->ponta
    termos = {
        'virilha': mc['virilha'] / mc['H'] - mh['virilha'] / mh['H'],
        'pescoco': mc['pescoco'] / mc['H'] - mh['pescoco'] / mh['H'],
        'ombro': mc['ombro'] / mc['H'] - mh['ombro'] / mh['H'],
        'alcance': mc['alcance'] / mc['H'] - alcance_h / mh['H'],
    }
    return sum(v * v for v in termos.values()), termos


def ajustar(corpo, hy, desconto_cabelo=0.03, passos=(0.4, 0.2, 0.1, 0.05), redesenhar=None):
    nomes = carregar_targets(corpo)
    mascaras = [m for m in corpo.modifiers if m.type == 'MASK']
    for m in mascaras:
        m.show_viewport = False  # indices de vertice iguais aos da malha
    idx = {g: _grupo_idx(corpo, g) for g in ('body', 'joint-l-shoulder', 'joint-l-finger-3-4')}
    mh = medir_hunyuan(hy, desconto_cabelo)
    valores = {p: 0.0 for p in PARAMS}
    aplicar(corpo, nomes, valores)
    e, termos = erro(medir_corpo(corpo, idx), mh)
    print('inicio', round(e, 6), {k: round(v, 3) for k, v in termos.items()})
    for passo in passos:
        melhorou = True
        while melhorou:
            melhorou = False
            for p in PARAMS:
                for d in (passo, -passo):
                    tent = dict(valores)
                    tent[p] = float(np.clip(tent[p] + d, -LIMITE, LIMITE))
                    aplicar(corpo, nomes, tent)
                    e2, t2 = erro(medir_corpo(corpo, idx), mh)
                    if e2 < e - 1e-7:
                        valores, e, termos, melhorou = tent, e2, t2, True
                        if redesenhar:
                            redesenhar()
                        break
    aplicar(corpo, nomes, valores)
    for m in mascaras:
        m.show_viewport = True
    print('fim', round(e, 6), {k: round(v, 3) for k, v in termos.items()})
    print('valores', {k: round(v, 2) for k, v in valores.items()})
    return valores, mh
