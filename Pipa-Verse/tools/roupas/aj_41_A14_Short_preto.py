# Assa as texturas de uma peça: edite ALVO antes de mandar para a fila.
import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import ali_jeans as aj; importlib.reload(aj)
ALVO = 'A14_Short_preto'
if ALVO == 'A9_Calca_cinza':
    src = bpy.data.objects['A9_Calca_azul']
    o = bpy.data.objects.get(ALVO)
    if o: bpy.data.objects.remove(o, do_unlink=True)
    o = src.copy(); o.data = src.data.copy(); o.name = ALVO; o.data.name = ALVO
    bpy.data.collections['A9_Calca'].objects.link(o)
    V = aj.A9['cinza']; aj.fazer(ALVO, aj.cfg_a9(V), aj.pintores_a9(V))
elif ALVO.startswith('A14_Short_'):
    V = aj.A14[ALVO.split('_')[-1]]; aj.fazer(ALVO, aj.cfg_a14(V), aj.pintores_a14(V))
elif ALVO.startswith('A15_Short_'):
    V = aj.A15['azul']; aj.fazer(ALVO, aj.cfg_a15(V), aj.pintores_a15(V))
bpy.context.scene.render.engine = 'BLENDER_EEVEE'
bpy.ops.wm.save_mainfile()
print('salvo')
