# t02 rodada5-pose — conferência de UMA ação: biomecanica.py (todas as juntas, todos os quadros) + colisao.py (membro × corpo e
# membro × outro membro, na malha) + pé × pedal / mão × manopla (medir_pe_pedal.py). Uso: conferir(acao, acao_bike)
import bpy
T = r"D:\Pipa Verse\Pipa-Verse\tools"
exec(open(T + r"\agentes_12-11\t02_manobras_bike1\rodada5_pose\medir_pe_pedal.py", encoding="utf-8").read())
exec(open(T + r"\animacao\biomecanica.py", encoding="utf-8").read())
W = G.matrix_world; PB = G.pose.bones
def PH(b): return W @ PB[b].head
exec(open(T + r"\animacao\colisao.py", encoding="utf-8").read())

def conferir(acao, acao_bike=None):
    ad = G.animation_data; antes = ad.action; ad.action = None
    for pb in G.pose.bones: pb.matrix_basis.identity()
    bpy.context.view_layer.update(); bio = Biomecanica(G); ad.action = antes
    pior, fora = bio.conferir_acao(acao)
    r = medir_acao(acao, acao_bike)          # deixa a ação e a bike ligadas
    sc = bpy.context.scene; col = {}
    for f in r:
        sc.frame_set(f); bpy.context.view_layer.update()
        c = colisoes()
        col[f] = round(max(v[0] for v in c.values()) * 1000, 1)
    pe = {f: (r[f]['pe_Left']['PE_X_PEDAL_mm'], r[f]['pe_Right']['PE_X_PEDAL_mm']) for f in r}
    mao = {f: (r[f]['mao_Left']['folga_mm'], r[f]['mao_Left']['dentro_mm'], r[f]['mao_Right']['folga_mm'], r[f]['mao_Right']['dentro_mm']) for f in r}
    tor = {k: v for k, v in pior.items() if 'tornozelo' in k or 'joelho_flex' in k or 'quadril_flex' in k}
    return {'bio': Biomecanica.resumo(pior, fora), 'n_fora': len(fora), 'pior': tor, 'pe_pedal_mm': pe,
            'pe_min': min(min(v) for v in pe.values()), 'pe_max': max(max(v) for v in pe.values()),
            'mao_folga_max': max(max(v[0], v[2]) for v in mao.values()), 'mao_dentro_max': max(max(v[1], v[3]) for v in mao.values()),
            'colisao_corpo_mm_max': max(col.values())}
