CONJ = [('a1_final', ['A1_Jaqueta','A1_Calca'], ('frente','34','lado','costas'), [('gola','34',(0,-0.03,1.15),0.28), ('barra','34',(0.05,-0.05,0.82),0.4), ('punho','34',(0.42,0.07,0.94),0.25), ('tornozelo','34',(0,0,0.15),0.45), ('axila','frente',(0.16,0,0.99),0.25)]), ('a1_final_roxo', ['A1_Jaqueta_Roxo','A1_Calca_Roxo'], ('frente','34','costas'), []), ('a1_final_azul', ['A1_Jaqueta_Azul','A1_Calca_Azul'], ('frente','34','costas'), [('manga','frente',(-0.25,0,1.03),0.3)])]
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
