import os; os.chdir(r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import bpy, sys, importlib, time; sys.path.insert(0, os.getcwd())
import foto, camisa, ali_23 as A; [importlib.reload(m) for m in (foto, camisa, A)]
t0 = time.time()
if not bpy.data.objects.get('A3_Short_forro_rosa'):
    src = bpy.data.objects['A2_Short_roxo']; o = src.copy(); o.data = src.data.copy(); o.name = o.data.name = 'A3_Short_forro_rosa'
    o.data.materials.clear(); c = bpy.data.collections.get('A3_Saia') or bpy.data.collections.new('A3_Saia')
    if c.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(c)
    c.objects.link(o)
bm, campo = A.montar_cropped()
o = camisa.objeto('A3_Top_rosa', bm, 'A3_Top', (0.95, 0.55, 0.75, 1)); bm.free()
print('top tri', sum(len(p.vertices) - 2 for p in o.data.polygons), round(time.time() - t0, 1))
bm, campo, raios = A.montar_saia()
print('folga mínima entre camadas (mm):', round(A.conferir_camadas(raios, A.SAIA) * 1000, 2))
o = camisa.objeto('A3_Saia_prata', bm, 'A3_Saia', (0.7, 0.72, 0.78, 1)); bm.free()
print('saia tri', sum(len(p.vertices) - 2 for p in o.data.polygons), round(time.time() - t0, 1))
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.get('papel') == 'roupa'
bpy.data.objects['A3_Short_forro_rosa'].hide_set(True)
for v in ('frente', '34', 'lado', 'costas'):
    foto.ver('a23_c3_' + v, ['Corpo_F', 'A3_Top', 'A3_Saia'], v, perto=((0, 0, 0.88), 1.5))
foto.ver('a23_c3z_saia', ['Corpo_F', 'A3_Top', 'A3_Saia'], '34', perto=((0, 0, 0.73), 0.6))
foto.ver('a23_c3z_sola', ['Corpo_F', 'A3_Top', 'A3_Saia'], 'sola', perto=((0, 0, 0.73), 0.6))
bpy.data.objects['A3_Short_forro_rosa'].hide_set(False)
bpy.ops.wm.save_mainfile()
