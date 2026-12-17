import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import foto; importlib.reload(foto)
from mathutils import Vector, Matrix
mo = bpy.data.objects['Molde_Digo']; mo.matrix_world = Matrix(); mo.hide_set(False)
for c in bpy.context.view_layer.layer_collection.children: c.hide_viewport = c.name != 'Molde'
alvo = Vector((0, -0.04, 1.22))
for nome, d in (('f', (0, -0.8, -0.6)), ('l', (0.9, -0.3, -0.3))):
    foto.foto('mj_' + nome, None, alvo + Vector(d).normalized() * 0.3, alvo, 50)
mo.hide_set(True)
