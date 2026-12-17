# experimento: sobe o selim SOBE (total) e roda o gerador só em alguns quadros (não grava ação); mede biomecânica nesses quadros
import bpy, math
from mathutils import Vector
D = r"D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t02_manobras_bike1/rodada5_selim/"
T = r"D:/Pipa Verse/Pipa-Verse/tools/"
def rodar(SOBE, quadros=None, extra=None):
    G = bpy.data.objects['Genies']; G.animation_data.action = None
    for pb in G.pose.bones: pb.matrix_basis.identity()
    bpy.context.view_layer.update()
    g = {'SOBE': SOBE}; exec(open(D + 'selim_tubo.py', encoding='utf-8').read(), g)
    dd = g['d']; e = SOBE - 0.08
    gg = {'__name__': '__gen__', 'DESLOC_SELIM': (0, dd.y / dd.z * e, e), 'SO_QUADROS': quadros}
    if extra: gg.update(extra)
    try: exec(compile(open(D + 'pedalar_sentado_selim.py', encoding='utf-8').read(), D + 'pedalar_sentado_selim.py', 'exec'), gg)
    except SystemExit: pass
    return gg
def bio_quadro(gg, i):
    """pose o quadro i e mede todas as juntas"""
    th, info, erros = gg['pose'](i); bpy.context.view_layer.update()
    gb = {}; exec(open(T + 'animacao/biomecanica.py', encoding='utf-8').read(), gb)
    return gb
