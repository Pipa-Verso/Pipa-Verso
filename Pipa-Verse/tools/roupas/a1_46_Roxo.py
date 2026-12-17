SUF = '_Roxo'
import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
foto.hdri()
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
SUF = globals().get('SUF', '')
tmp = bpy.data.collections.get('A1_Ver') or bpy.data.collections.new('A1_Ver')
if tmp.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(tmp)
for o in list(tmp.objects): tmp.objects.unlink(o)
for n in ('A1_Jaqueta' + SUF, 'A1_Calca' + SUF):
    o = bpy.data.objects[n]; tmp.objects.link(o); o.hide_viewport = o.hide_render = False
C = ['Corpo_F', 'A1_Ver']; nm = 'a1_final' + SUF.lower()
for v in ('frente', '34', 'lado', 'costas'):
    foto.ver(f'{nm}_{v}', C, v, perto=((0, 0, 0.70), 2.7))
if not SUF:
    foto.ver(nm + '_z_gola', C, '34', perto=((0.0, -0.03, 1.15), 0.28))
    foto.ver(nm + '_z_barra', C, '34', perto=((0.05, -0.05, 0.82), 0.40))
    foto.ver(nm + '_z_punho', C, '34', perto=((0.42, 0.07, 0.94), 0.25))
    foto.ver(nm + '_z_tornozelo', C, '34', perto=((0.0, 0.0, 0.15), 0.45))
    foto.ver(nm + '_z_ombro_costas', C, 'costas', perto=((0.0, 0.05, 1.07), 0.45))
for o in list(tmp.objects): tmp.objects.unlink(o)
bpy.data.collections.remove(tmp)
