import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import ali_jeans as aj; importlib.reload(aj)
V = aj.A9['azul']; aj.fazer('A9_Calca_azul', aj.cfg_a9(V), aj.pintores_a9(V))
src = bpy.data.objects['A9_Calca_azul']; o = bpy.data.objects.get('A9_Calca_cinza')
if o: bpy.data.objects.remove(o, do_unlink=True)
o = src.copy(); o.data = src.data.copy(); o.name = 'A9_Calca_cinza'; o.data.name = 'A9_Calca_cinza'; o.location.x = 0
bpy.data.collections['A9_Calca'].objects.link(o)
V = aj.A9['cinza']; aj.fazer('A9_Calca_cinza', aj.cfg_a9(V), aj.pintores_a9(V))
bpy.context.scene.render.engine = 'BLENDER_EEVEE'
bpy.ops.wm.save_mainfile(); print('salvo')
