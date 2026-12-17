# t02 rodada5-selim — passos do gerador do pedalar sentado (rodar pelo MCP, em pedaços para não estourar o tempo):
#   etapa('contato', quadros)  → acha AJ (pés), AJH (bunda), KO (joelho), LAD (bacia) por quadro
#   etapa('suavizar')          → suaviza AJH/LAD/KO no tempo (laço de 36 q, sem tranco)
#   etapa('refinar', quadros)  → com o resto fixo, corrige a altura da bunda (alvo 0,5 mm) e suaviza leve
#   etapa('gravar')            → grava pedalar_sentado_bmx_SELIM1311 com tudo fixo (só o pé ainda é conferido)
import bpy, math, json
D = r"D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t02_manobras_bike1/rodada5_selim/"
exec(open(D + 'teste_e.py', encoding='utf-8').read())
SOBE_F = 0.135; INCL = (31.3, 25.8, 21.4); KO_MAX = 0.0   # 13/11: joelho aberto passava joelho_rot de 45°; a coxa sai do selim só com a bacia de lado (LAD)
ns = bpy.app.driver_namespace
if 't02b' not in ns: ns['t02b'] = {'AJ': {}, 'AJH': {}, 'KO': {}, 'LAD': {}, 'C': {}}
S = ns['t02b']
def _sv(v, sig):
    n = 36; out = []
    for i in range(n):
        acc = w = 0
        for j in range(n):
            d = min(abs(i - j), n - abs(i - j)); k = math.exp(-d * d / (2 * sig * sig)); acc += v[j] * k; w += k
        out.append(acc / w)
    return out + [out[0]]
def _q(k): return k[0] if isinstance(k, tuple) else k
def etapa(nome, quadros=None, bunda=True):
    if nome == 'contato' or nome == 'refinar' or nome == 'gravar':
        ex = {'INCL_TRONCO_G': INCL, 'KO_MAX': KO_MAX, 'AJ_G': S['AJ'], 'AJH_G': S['AJH'], 'KO_G': S['KO'], 'LAD_G': S['LAD'],
              'BUNDA': nome == 'contato'}
        gg = rodar(SOBE_F, None if nome == 'gravar' else quadros, ex)
        qs = set(gg['CONTATO'])
        for k in ('AJ', 'AJH', 'KO', 'LAD'):
            if nome == 'contato' or k == 'AJ': S[k].update({kk: v for kk, v in gg[k].items() if _q(kk) in qs})
        S['C'].update(gg['CONTATO']); return gg
    if nome == 'suavizar':
        aj = [S['AJH'].get(i, 0.0) for i in range(36)]
        S['AJH'] = dict(enumerate(_sv([max(aj[(i + k) % 36] for k in (-1, 0, 1)) for i in range(36)], 1.5)))
        la = [S['LAD'].get(i, 0.0) for i in range(36)]
        S['LAD'] = dict(enumerate(_sv([max((la[(i + k) % 36] for k in (-1, 0, 1)), key=abs) for i in range(36)], 1.5)))
        ko = {}
        for l in ('Left', 'Right'):
            v = [S['KO'].get((i, l), 0.0) for i in range(36)]
            s = _sv([max(v[(i + k) % 36] for k in (-1, 0, 1)) for i in range(36)], 1.5)
            for i in range(37): ko[(i, l)] = max(s[i], v[i % 36])
        S['KO'] = ko
