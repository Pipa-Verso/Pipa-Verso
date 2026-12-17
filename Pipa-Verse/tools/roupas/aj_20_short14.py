import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, ali_jeans as aj; importlib.reload(aj)
import foto; importlib.reload(foto)
for cor in ('azul', 'preto'):
    V = aj.A14[cor]
    bm = aj.short14(barra=V['barra'])
    o = camisa.objeto('A14_Short_' + cor, bm, 'A14_Short', (0.2, 0.3, 0.5, 1)); bm.free()
    aj.conferir(o)
    aj.previa(o.name, aj.cfg_a14(V), aj.pintores_a14(V))
bpy.data.objects['A14_Short_preto'].location.x = 0.0
bpy.data.objects['A14_Short_preto'].hide_viewport = True
foto.ver('aj_14p_frente', ['Corpo_F', 'A14_Short'], 'frente', perto=((0.0, 0.0, 0.70), 0.55))
foto.ver('aj_14p_34', ['Corpo_F', 'A14_Short'], '34', perto=((0.0, 0.0, 0.70), 0.55))
foto.ver('aj_14p_costas', ['Corpo_F', 'A14_Short'], 'costas', perto=((0.0, 0.0, 0.70), 0.55))
foto.ver('aj_14p_barra', ['Corpo_F', 'A14_Short'], '34', perto=((0.08, -0.03, 0.63), 0.20))
bpy.data.objects['A14_Short_preto'].hide_viewport = False; bpy.data.objects['A14_Short_azul'].hide_viewport = True
foto.ver('aj_14p_preto', ['Corpo_F', 'A14_Short'], '34', perto=((0.0, 0.0, 0.70), 0.55))
foto.ver('aj_14p_cano', ['Corpo_F', 'A14_Short'], '34', perto=((0.08, -0.03, 0.63), 0.20))
bpy.data.objects['A14_Short_azul'].hide_viewport = False
