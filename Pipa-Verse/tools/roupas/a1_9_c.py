CONJ = [('a11_final', ['A11_Moletom','A11_Calca'], ('frente','34','lado','costas'), [('gola','frente',(0,-0.05,1.10),0.3), ('barra','34',(0.05,-0.05,0.69),0.4), ('barra_virada','34',(0,0,0.14),0.4), ('bolso','34',(0.1,-0.06,0.76),0.3)]), ('a11_final_verde', ['A11_Moletom_Verde','A11_Calca_Verde'], ('frente','34','costas'), []), ('a11_final_amarelo', ['A11_Moletom_Amarelo','A11_Calca_Amarelo'], ('frente','34','costas'), [])]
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
