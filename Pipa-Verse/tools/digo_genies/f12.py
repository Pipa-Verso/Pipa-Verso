import bpy, sys, importlib, bmesh, numpy as np; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import foto; importlib.reload(foto)
from mathutils import Vector
C = ['Digo_genies', 'Esqueleto_Esq_Digo_genies', 'Digo_cabeca']
for c in bpy.context.view_layer.layer_collection.children: c.hide_viewport = c.name not in C
for nome, alvo, d in (('sp1', Vector((0.105, 0.03, 1.235)), (0.3, -1, -0.1)), ('sp2', Vector((0.105, 0.03, 1.235)), (1, 0.3, -0.2))):
    foto.foto(nome, None, alvo + Vector(d).normalized() * 0.12, alvo, 50)
