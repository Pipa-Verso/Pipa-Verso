import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, ali_jeans as aj; importlib.reload(aj)
for cor in ('azul', 'preto'):
    V = aj.A14[cor]
    bm = aj.short14(barra=V['barra'])
    o = camisa.objeto('A14_Short_' + cor, bm, 'A14_Short', (0.2, 0.3, 0.5, 1)); bm.free()
    aj.conferir(o)
    aj.fazer(o.name, aj.cfg_a14(V), aj.pintores_a14(V))
bpy.context.scene.render.engine = 'BLENDER_EEVEE'
bpy.ops.wm.save_mainfile(); print('salvo')
