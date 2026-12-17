import bpy, sys, importlib, os, numpy as np; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import importar_pecas as ip, foto; importlib.reload(ip); importlib.reload(foto)
alvo = r"D:/Pipa Verse/Pipa-Verse/Roupas/Quebrada/Tenis_QuebradaStore.blend"
if os.path.basename(bpy.data.filepath) != 'Tenis_QuebradaStore.blend':
    bpy.ops.wm.save_mainfile()
    for c in [c for c in bpy.data.collections if c.name in ('Vitrine_Bones', 'Bones') or c.name.startswith('BNC_')]:
        for o in list(c.objects): bpy.data.objects.remove(o)
        bpy.data.collections.remove(c)
    bpy.ops.wm.save_as_mainfile(filepath=alvo)
print('arquivo', bpy.data.filepath)
esq = bpy.data.objects['Esq_F']
for pid, nome in (('WardrobeGear/c3a89bc45f9a9ad9', 'Ref_tenis_F'), ('WardrobeGear/reclI93yVNY1Giqf3', 'Ref_slide_F'), ('WardrobeGear/330cc0fb7c7c5752', 'Ref_canvas_F')):
    c = bpy.data.collections.get(nome)
    if c:
        for o in list(c.objects): bpy.data.objects.remove(o)
        bpy.data.collections.remove(c)
    try:
        obs = ip.importar(pid, nome, False)
    except Exception as e:
        import traceback; print('FALHOU', nome, repr(e)); traceback.print_exc(); continue
    for ob in obs:
        ob.parent = esq; md = ob.modifiers.new('Esqueleto', 'ARMATURE'); md.object = esq
        v = np.array([ob.matrix_world @ x.co for x in ob.data.vertices])
        print('REF', ob.name, len(v), v.min(0).round(3), v.max(0).round(3))
pe = bpy.data.objects['Corpo_F_6_pele']; v = np.array([x.co[:] for x in pe.data.vertices]); p = v[(v[:, 2] < 0.12) & (v[:, 0] > 0)]
print('PE', p.min(0).round(3), p.max(0).round(3))
foto.hdri()
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
for nome in [n for n in ('Ref_tenis_F', 'Ref_slide_F', 'Ref_canvas_F') if bpy.data.collections.get(n) and bpy.data.collections[n].objects]:
    foto.ver(f'q35_{nome}', ['Corpo_F', nome], '34', perto=((0.07, -0.03, 0.06), 0.30))
    foto.ver(f'q35_{nome}_lado', ['Corpo_F', nome], 'lado', perto=((0.07, -0.03, 0.06), 0.30))
bpy.ops.wm.save_mainfile()
