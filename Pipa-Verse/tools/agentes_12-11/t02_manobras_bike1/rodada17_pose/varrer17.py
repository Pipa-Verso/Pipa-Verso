# t02 rodada17-pose — varredura de uma ação em passo 0,1 quadro (pose do Unity: slerp entre quadros), todas as partes das pernas
# (pele, tênis, calça do jogo) contra todas as peças da BMX (menos manoplas). Devolve só os pontos com folga < LIM mm.
# Precisa de medir17.py no escopo.
def partes_pernas():
    return {'pernaE': (CORPO, _idx_lado(CORPO, 'Left')), 'pernaD': (CORPO, _idx_lado(CORPO, 'Right')),
            'tenisE': (TENIS, _idx_lado(TENIS, 'Left')), 'tenisD': (TENIS, _idx_lado(TENIS, 'Right')),
            'calcaE': (CALCA, _idx_lado(CALCA, 'Left')), 'calcaD': (CALCA, _idx_lado(CALCA, 'Right'))}

def varrer(acao, acao_bike, q0=None, q1=None, passo=0.1, lim=2.0, partes=None):
    partes = partes or partes_pernas(); fr = bpy.data.actions[acao].frame_range
    a = int(fr[0]) if q0 is None else q0; b = int(fr[1]) if q1 is None else q1
    n = int(round((b - a) / passo)); out = {}; pior = {}
    for k in range(n + 1):
        fq = round(a + k * passo, 3)
        if fq > b: break
        pose_sub(acao, acao_bike, fq); r = resumo_folga(folga_partes(partes))
        for nome, v in r.items():
            if v is None: continue
            if nome not in pior or v[0] < pior[nome][0]: pior[nome] = (v[0], v[1], fq)
            if v[0] < lim: out.setdefault(fq, {})[nome] = v
    fim_sub(acao, acao_bike)
    return out, pior
