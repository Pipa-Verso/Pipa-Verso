import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, ali_jeans as aj; importlib.reload(aj)
import foto; importlib.reload(foto)
V = aj.A14['preto']
bm = aj.short14(barra=V['barra'])
o = camisa.objeto('A14_Short_preto', bm, 'A14_Short', (0.2, 0.3, 0.5, 1)); bm.free()
aj.conferir(o)
# pernas: vértices da perna direita do lado esquerdo e vice-versa abaixo da virilha
import numpy as np
P = np.array([v.co[:] for v in o.data.vertices]); print('  cano no meio (|x|<1,5 mm, z<0,63):', int(((abs(P[:,0]) < 0.0015) & (P[:,2] < 0.63)).sum()))
aj.fazer(o.name, aj.cfg_a14(V), aj.pintores_a14(V))
bpy.context.scene.render.engine = 'BLENDER_EEVEE'
foto.hdri()
bpy.data.objects['A14_Short_azul'].hide_viewport = True
foto.ver('aj_F_A14_Short_preto_frente', ['Corpo_F', 'A14_Short'], 'frente', perto=((0.0, 0.0, 0.71), 0.55))
foto.ver('aj_F_A14_Short_preto_zmeio', ['Corpo_F', 'A14_Short'], 'frente', perto=((0.0, -0.03, 0.62), 0.14))
bpy.data.objects['A14_Short_azul'].hide_viewport = False
bpy.ops.wm.save_mainfile(); print('salvo')
