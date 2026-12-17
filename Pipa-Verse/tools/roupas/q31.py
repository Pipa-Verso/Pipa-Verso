import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
col = bpy.data.collections['Bermudas']; foto.hdri()
for nome in ('Bermuda_jeans_base', 'Bermuda_elastico_base'):
    for o in col.objects: o.hide_viewport = o.hide_render = (o.name != nome)
    G = ['Corpo_F', 'Bermudas']
    foto.ver(f'q30_{nome}_frente', G, 'frente', perto=((0, 0, 0.60), 1.25))
    foto.ver(f'q30_{nome}_lado', G, 'lado', perto=((0, 0, 0.60), 1.25))
    foto.ver(f'q30_{nome}_barra', G, '34', perto=((0.06, 0, 0.45), 0.35))
    foto.ver(f'q30_{nome}_cos', G, '34', perto=((0.02, -0.03, 0.80), 0.35))
