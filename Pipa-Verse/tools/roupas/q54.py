import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import poses as P, foto
for m in (P, foto): importlib.reload(m)
alvo = sys.argv[sys.argv.index('--') + 1] if '--' in sys.argv else 'Camiseta_J1'
sc = bpy.context.scene; foto.hdri()
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
for x in bpy.data.collections['Corpo_M'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
tmp = bpy.data.collections.get('Foto_peca') or bpy.data.collections.new('Foto_peca')
if tmp.name not in sc.collection.children: sc.collection.children.link(tmp)
for o in list(tmp.objects): tmp.objects.unlink(o)
for nome, s, x0 in ((ALVO := alvo, 'F', 0.0), (alvo + '_M', 'M', 1.2)):
    o = bpy.data.objects[nome]; tmp.objects.link(o); o.hide_viewport = o.hide_render = False
for s, x0 in (('F', 0.0), ('M', 1.2)):
    esq = bpy.data.objects['Esq_' + s]
    for ps in ('bracos_cima', 'passo', 'agachar'):
        P.aplicar(esq, ps)
        foto.ver(f'q54_{alvo}_{s}_{ps}', ['Corpo_' + s, 'Foto_peca'], '34', perto=((x0, -0.02, 0.95), 1.5))
    P.zerar(esq)
for o in list(tmp.objects): tmp.objects.unlink(o)
sc.collection.children.unlink(tmp)
