import bpy, sys, importlib, os; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import importar_pecas as ip, foto; importlib.reload(ip); importlib.reload(foto)
alvo = r"D:/Pipa Verse/Pipa-Verse/Roupas/Quebrada/Moletons_QuebradaStore.blend"
if os.path.basename(bpy.data.filepath) != 'Moletons_QuebradaStore.blend':
    bpy.ops.wm.save_mainfile()
    for c in [c for c in bpy.data.collections if c.name in ('Vitrine_QS', 'QS') or c.name.startswith('QSC_')]:
        for o in list(c.objects): bpy.data.objects.remove(o)
        bpy.data.collections.remove(c)
    bpy.ops.wm.save_as_mainfile(filepath=alvo)
print('arquivo', bpy.data.filepath)
REFS = [('WardrobeGear/9347d7d122a19568', 'Ref_hoodie_F'), ('WardrobeGear/976d13497f65ae04', 'Ref_zipjacket_F'),
        ('WardrobeGear/32120a4df3eee4eb', 'Ref_sweater_F'), ('WardrobeGear/reciCL9gnBg7fACgu', 'Ref_track_F')]
esq = bpy.data.objects['Esq_F']
for pid, nome in REFS:
    c = bpy.data.collections.get(nome)
    if c:
        for o in list(c.objects): bpy.data.objects.remove(o)
        bpy.data.collections.remove(c)
    objs = ip.importar(pid, nome, False)
    for ob in objs:
        ob.parent = esq; md = ob.modifiers.new('Esqueleto', 'ARMATURE'); md.object = esq
        print('REF', ob.name, len(ob.data.vertices), [round(x, 3) for x in ob.dimensions])
foto.hdri()
for pid, nome in REFS:
    foto.ver(f'q10_{nome}', ['Corpo_F', nome], 'frente', perto=((0, 0, 1.0), 1.4))
    foto.ver(f'q10_{nome}_34', ['Corpo_F', nome], '34', perto=((0, 0, 1.0), 1.4))
bpy.ops.wm.save_mainfile()
