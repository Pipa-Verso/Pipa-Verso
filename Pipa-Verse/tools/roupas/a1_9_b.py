CONJ = [('a6_final', ['A6_Jaqueta','A6_Calca'], ('frente','34','lado','costas'), [('gola','34',(0,-0.03,1.15),0.28), ('barra','34',(0.05,-0.05,0.9),0.4), ('manga','cima',(0.25,0.05,1.05),0.45), ('fita_calca','lado',(0.13,0.03,0.45),0.5)]), ('a6_final_top', ['A6_Top','A6_Calca'], ('frente','34','costas'), [('top','34',(0,0,1.0),0.6)]), ('a6_final_lilas', ['A6_Jaqueta_Lilas','A6_Calca_Lilas'], ('frente','34','costas'), []), ('a6_final_verde', ['A6_Jaqueta_Verde','A6_Calca_Verde'], ('frente','34','costas'), []), ('a6_final_azul', ['A6_Jaqueta_Azul','A6_Calca_Azul'], ('frente','34','costas'), [])]
import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
foto.hdri()
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
tmp = bpy.data.collections.get('A1_Ver') or bpy.data.collections.new('A1_Ver')
if tmp.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(tmp)
for nm, objs, vistas, zooms in CONJ:
    for o in list(tmp.objects): tmp.objects.unlink(o)
    for n in objs:
        o = bpy.data.objects[n]; tmp.objects.link(o); o.hide_viewport = o.hide_render = False
    for v in vistas: foto.ver(f'{nm}_{v}', ['Corpo_F', 'A1_Ver'], v, perto=((0, 0, 0.70), 2.7))
    for zn, vista, c, d in zooms: foto.ver(f'{nm}_z_{zn}', ['Corpo_F', 'A1_Ver'], vista, perto=(c, d))
for o in list(tmp.objects): tmp.objects.unlink(o)
bpy.data.collections.remove(tmp)
