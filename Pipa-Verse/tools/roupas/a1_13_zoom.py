import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
foto.ver('a1_z_golaf', ['A1_Jaqueta'], 'frente', perto=((0.0, -0.05, 1.16), 0.20))
foto.ver('a1_z_golat', ['A1_Jaqueta'], 'cima', perto=((0.0, 0.0, 1.16), 0.30))
foto.ver('a1_z_golal', ['A1_Jaqueta'], '34', perto=((0.0, 0.0, 1.16), 0.25))
