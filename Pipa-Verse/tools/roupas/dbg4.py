import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
o = bpy.data.objects['Bone_gari']
w = o.modifiers.new('fio', 'WIREFRAME'); w.thickness = 0.0005; w.use_replace = False
foto.ver('dbg_bone_lado', ['Corpo_F', 'Gari'], 'lado', perto=((0.05, 0.0, 1.43), 0.30))
foto.ver('dbg_bone_costas', ['Corpo_F', 'Gari'], 'costas', perto=((0, 0.05, 1.43), 0.40))
o.modifiers.remove(w)
foto.ver('dbg_manga_baixo', ['Corpo_F', 'Gari'], '34', perto=((-0.25, 0.0, 0.98), 0.30))
