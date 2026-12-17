import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
o = bpy.data.objects['Bone_gari']
w = o.modifiers.new('fio', 'WIREFRAME'); w.thickness = 0.0006; w.use_replace = False; w.material_offset = 0
foto.ver('dbg_bone_fio', ['Corpo_F', 'Gari'], '34', perto=((0, 0.0, 1.40), 0.5))
o.modifiers.remove(w)
