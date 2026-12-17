import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import vestir_digo as V, bone_digo as BD, conjuntos as CJ, foto
for m in (V, BD, CJ, foto): importlib.reload(m)
ob = bpy.data.objects
for n, b in ((1, 'Bone_N1_Digo_M'), (3, 'Bone_N3_Digo_M')):
    o = ob[b]; o.data.shape_keys.key_blocks['Base'].data.foreach_set('co', __import__('numpy').array([0.0])) if False else None
for n, b in ((1, 'Bone_N1_Digo_M'), (3, 'Bone_N3_Digo_M')):
    # recomeça do boné do catálogo
    col = bpy.data.collections[f'Digo_conj{n}']; old = ob[b]; col.objects.unlink(old); bpy.data.objects.remove(old)
    with bpy.data.libraries.load(CJ.ARQ) as (a, bb): bb.objects = [b]
    o = bb.objects[0]; o.name = b; col.objects.link(o); mw = o.matrix_world.copy(); o.parent = None; o.matrix_world = mw
    for m in list(o.modifiers): o.modifiers.remove(m)
    V.deformar([o]); print(n, BD.encaixar(o))
for im in bpy.data.images:
    if im.filepath and '_Digo_' in im.filepath: im.reload()
for n in (1, 3):
    CJ.mostrar(n); G = ['Digo_genies', 'Digo_cabeca', 'Digo_roupas', f'Digo_conj{n}']
    foto.ver(f'c{n}_20_bone', G, '34', perto=((0.0, 0.0, 1.40), 0.5)); foto.ver(f'c{n}_20_bone_c', G, '34c', perto=((0.0, 0.0, 1.40), 0.5))
    foto.ver(f'c{n}_20_bone_f', G, 'frente', perto=((0.0, 0.0, 1.38), 0.5)); foto.ver(f'c{n}_20_bone_l', G, 'lado2', perto=((0.0, 0.0, 1.38), 0.5))
CJ.mostrar(0)
bpy.ops.wm.save_mainfile()
