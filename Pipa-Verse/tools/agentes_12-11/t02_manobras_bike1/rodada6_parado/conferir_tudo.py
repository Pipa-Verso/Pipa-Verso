# t02 rodada6-parado — conferência completa de uma ação, TODOS os quadros: biomecanica.py (todas as juntas), colisao.py
# (membro × corpo e × outro membro, na malha), corpo × cada peça da BMX (colisao.corpo_x_obj: triângulos que se cruzam;
# mão × manopla fica de fora porque a mão segura a manopla — essa é medida à parte), sola × chão z=0, pé × pedal, mão × manopla.
import bpy
T = r"D:\Pipa Verse\Pipa-Verse\tools"
exec(open(T + r"\agentes_12-11\t02_manobras_bike1\rodada5_pose\conferir.py", encoding="utf-8").read())
exec(open(T + r"\agentes_12-11\t02_manobras_bike1\rodada6_parado\medir_chao.py", encoding="utf-8").read())

def conferir_tudo(acao, acao_bike=None):
    c = conferir(acao, acao_bike)
    ligar(acao, acao_bike); sc = bpy.context.scene; fr = bpy.data.actions[acao].frame_range
    pecas = [o for o in R.children if o.type == 'MESH']; cb = {}
    for f in range(int(fr[0]), int(fr[1]) + 1):
        sc.frame_set(f); bpy.context.view_layer.update(); q = {}
        for o in pecas:
            r = corpo_x_obj(o)
            if o.name.startswith('Grip'): r = {k: v for k, v in r.items() if 'mao' not in k and 'Hand' not in k}
            if r: q[o.name] = r
        if q: cb[f] = q
    m = medir(acao, acao_bike)
    ch = [min(v['chao_tenis_E'], v['chao_corpo_E'], v['chao_tenis_D'], v['chao_corpo_D']) for v in m.values()]
    pl = [v[k] for v in m.values() for k in ('pedal_E', 'pedal_D')]
    c.pop('pe_pedal_mm', None)
    c.update({'corpo_x_bike': cb, 'chao_min_mm': min(ch), 'pedal_min_mm': min(pl)})
    return c
