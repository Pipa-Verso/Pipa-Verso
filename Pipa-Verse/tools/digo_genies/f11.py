import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import foto; importlib.reload(foto)
from mathutils import Vector
C = ['Digo_genies', 'Esqueleto_Esq_Digo_genies', 'Digo_cabeca']
for c in bpy.context.view_layer.layer_collection.children: c.hide_viewport = c.name not in C
alvo = Vector((0.06, -0.03, 1.215))
foto.foto('jaw1', None, alvo + Vector((0.8, -0.5, -0.35)).normalized() * 0.16, alvo, 50)
alvo = Vector((-0.06, -0.03, 1.215))
foto.foto('jaw2', None, alvo + Vector((-0.8, -0.5, -0.35)).normalized() * 0.16, alvo, 50)
