import bpy, os
Q = r"D:/Pipa Verse/Pipa-Verse/Roupas/Meninas/"
bpy.ops.wm.save_mainfile()
alvo = Q + "Conjuntos_Ali.blend"
bpy.ops.wm.save_as_mainfile(filepath=alvo)
# os aprovados ficam como referência, escondidos; os testes e candidatos saem
for o in list(bpy.data.objects):
    if o.name.endswith('_teste'): bpy.data.objects.remove(o, do_unlink=True)
c = bpy.data.collections.get('Candidatos')
if c:
    for ch in list(c.children):
        for o in list(ch.objects): bpy.data.objects.remove(o, do_unlink=True)
        bpy.data.collections.remove(ch)
    bpy.data.collections.remove(c)
for n in ('Blusas', 'Shorts'):
    lc = bpy.context.view_layer.layer_collection.children.get(n)
    if lc: lc.hide_viewport = True
bpy.ops.wm.save_mainfile(); print('arquivo', bpy.data.filepath, [c.name for c in bpy.context.scene.collection.children])
