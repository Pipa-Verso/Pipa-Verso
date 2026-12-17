import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, ali_jeans as aj; importlib.reload(aj)
V = aj.A15['azul']
for ap in ('lacos', 'flores'):
    bm = aj.short15(aplique=ap)
    o = camisa.objeto('A15_Short_' + ap, bm, 'A15_Short', (0.2, 0.3, 0.5, 1)); bm.free()
    aj.conferir(o)
    aj.fazer(o.name, aj.cfg_a15(V), aj.pintores_a15(V))
bpy.context.scene.render.engine = 'BLENDER_EEVEE'
bpy.ops.wm.save_mainfile(); print('salvo')
import foto; importlib.reload(foto); foto.hdri()
bpy.data.objects['A15_Short_flores'].hide_viewport = True
foto.ver('aj_F_A15_Short_lacos_zmeio', ['Corpo_F', 'A15_Short'], 'frente', perto=((0.0, -0.03, 0.63), 0.14))
foto.ver('aj_F_A15_Short_lacos_frente', ['Corpo_F', 'A15_Short'], 'frente', perto=((0.0, 0.0, 0.71), 0.55))
bpy.data.objects['A15_Short_flores'].hide_viewport = False
bpy.ops.wm.save_mainfile(); print('salvo2')
