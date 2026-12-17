import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
exec(open(r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies/p2.py", encoding='utf-8').read().split("import sobrepor")[0])
import olhos_sobr as OS, sobrepor, cabelo
for m in (OS, sobrepor, cabelo): importlib.reload(m)
print(cabelo.fazer()); OS.olhos(); OS.sobrancelha()
for o in bpy.data.collections['Digo_genies'].objects:
    if o.get('papel') == 'pele':
        b = o.data.materials[0].node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (0.70, 0.40, 0.24, 1); b.inputs['Roughness'].default_value = 0.45
for v in ('frente', 'lado2', '34', 'costas'): sobrepor.par('s4_' + v, v)
bpy.ops.wm.save_mainfile()
