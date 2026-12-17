import bpy, sys, importlib, time; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import texturas as tx, foto; importlib.reload(tx); importlib.reload(foto)
col = bpy.data.collections['Bones']
o = bpy.data.objects['Bone_N2']; o.hide_viewport = o.hide_render = False
for c in bpy.data.collections:
    lc = bpy.context.view_layer.layer_collection.children.get(c.name)
    if lc and c.name == 'Bones': lc.hide_viewport = False
if o.name not in col.objects: col.objects.link(o)
tx.fazer('Bone_N2', tx.BN[2]); foto.hdri()
for x in col.objects: x.hide_viewport = x.hide_render = (x.name != 'Bone_N2')
for v in ('frente', '34', 'lado'): foto.ver(f'q33_N2_{v}', ['Corpo_F', 'Bones'], v, perto=((0, -0.02, 1.42), 0.42))
for x in col.objects: x.hide_viewport = x.hide_render = x.name.endswith('_base')
bpy.ops.wm.save_mainfile()
