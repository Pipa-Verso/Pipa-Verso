import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, camiseta, moletom, detalhes
for m in (camisa, camiseta, detalhes, moletom): importlib.reload(m)
for n in ('Moletom_M5_base', 'Moletom_M6_base', 'Moletom_M5', 'Moletom_M6', 'T_M5', 'T_M6'):
    o = bpy.data.objects.get(n)
    if o: bpy.data.objects.remove(o)
c = bpy.data.collections.get('Moletons_teste')
if c: bpy.data.collections.remove(c)
b6 = camisa.objeto('Moletom_M6_base', moletom.montar_capuz(moletom.CAPUZ, False, 'inteiro', com_cordao=False), 'Moletons', (0.6, 0.05, 0.06, 1))
b5 = camisa.objeto('Moletom_M5_base', moletom.montar_capuz(moletom.CAPUZ, True, 'dividido'), 'Moletons', (0.04, 0.06, 0.15, 1))
for b in (b5, b6): b.hide_viewport = b.hide_render = True
print('bases novas ok')
