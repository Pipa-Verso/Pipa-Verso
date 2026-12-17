import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, jeans, shorts, ali_jeans as aj; importlib.reload(aj)
import foto; importlib.reload(foto)
bm = aj.calca_flare()
o = camisa.objeto('A9_Calca_azul', bm, 'A9_Calca', (0.2, 0.3, 0.5, 1)); bm.free()
aj.previa_tags(o, {3: '#6F8CB8', 5: '#4E6A96', 6: '#F2EEE6', 10: '#3E5680', 12: '#FFFFFF'})
aj.conferir(o)
for c in bpy.data.objects['Corpo_F_6_pele'].users_collection: pass
for n in [x.name for x in bpy.data.collections['Corpo_F'].objects if x.name.endswith('roupa')]: bpy.data.objects[n].hide_viewport = True
foto.ver('aj_9_frente', ['Corpo_F', 'A9_Calca'], 'frente')

foto.ver('aj_9_barra', ['Corpo_F', 'A9_Calca'], '34', perto=((0.03, 0.0, 0.14), 0.30))
exec(open(r'D:/Pipa Verse/Pipa-Verse/tools/roupas/aj_11_medir.py',encoding='utf-8').read())
