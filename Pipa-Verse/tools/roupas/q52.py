import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
sc = bpy.context.scene; c = bpy.data.collections['TNC_2']
if c.name not in sc.collection.children: sc.collection.children.link(c)
foto.hdri()
foto.ver('q52_ponta', ['TNC_2'], '34', perto=((0.06, -0.17, 0.01), 0.10))
foto.ver('q52_calc', ['TNC_2'], '34c', perto=((0.07, 0.07, 0.02), 0.12))
sc.collection.children.unlink(c)
