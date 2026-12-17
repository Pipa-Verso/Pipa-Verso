import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import olhos_sobr as OS, sobrepor, foto
for m in (OS, sobrepor, foto): importlib.reload(m)
OS.olhos(); print('sobrancelha', OS.sobrancelha(), 'vért')
for o in bpy.data.collections['Digo_genies'].objects:
    if o.get('papel') == 'pele':
        b = o.data.materials[0].node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (0.70, 0.40, 0.24, 1); b.inputs['Roughness'].default_value = 0.45
for v in ('frente', 'lado2', '34'): sobrepor.par('s2_' + v, v)
bpy.ops.wm.save_mainfile()
