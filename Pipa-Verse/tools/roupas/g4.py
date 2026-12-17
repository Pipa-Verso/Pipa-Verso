import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, camiseta, blusa, foto
for m in (camisa, camiseta, blusa, foto): importlib.reload(m)
o = bpy.data.objects.get('Cand_lilac_crop_0_roupa')
if o: o.name = 'Ref_babylook_F_0_roupa'; o.location = (0, 0, 0)
r = bpy.data.objects['Ref_babylook_F_0_roupa']; r.hide_viewport = True
bm = blusa.montar()
ob = camisa.objeto('Blusa_teste', bm, 'Blusas', (0.85, 0.2, 0.5, 1)); bm.free()
print('tri', sum(len(p.vertices) - 2 for p in ob.data.polygons))
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.get('papel') == 'roupa'
for vista in ('frente', '34', 'lado', 'costas'):
    foto.ver('g4_' + vista, ['Corpo_F', 'Blusas'], vista, perto=((0, 0, 0.95), 1.3))
foto.ver('g4_gola', ['Corpo_F', 'Blusas'], 'frente', perto=((0, -0.05, 1.10), 0.45))
bpy.ops.wm.save_mainfile()
