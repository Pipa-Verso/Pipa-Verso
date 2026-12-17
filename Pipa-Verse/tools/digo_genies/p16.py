import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import cabeca_meshy, pescoco, unir, tubo, foto
for m in (cabeca_meshy, pescoco, unir, tubo, foto): importlib.reload(m)
print(tubo.fazer())
from mathutils import Vector
C = ['Digo_genies', 'Esqueleto_Esq_Digo_genies', 'Digo_cabeca']
for c in bpy.context.view_layer.layer_collection.children: c.hide_viewport = c.name not in C
for o in bpy.context.scene.collection.objects: o.hide_set(True)   # nada solto na raiz da cena
alvo = Vector((0, 0.03, 1.25))
for nome, d in (('f', (0, -1, -0.1)), ('l', (1, 0, -0.1)), ('34', (0.7, -0.7, -0.15)), ('t', (0, 1, -0.1)), ('bf', (0, -0.8, -0.6)), ('bl', (0.7, -0.3, -0.65)), ('bt', (0.3, 0.7, -0.6)), ('34t', (-0.7, 0.6, -0.1))):
    foto.foto('n13_' + nome, None, alvo + Vector(d).normalized() * 0.62, alvo, 50)
bpy.ops.wm.save_mainfile()
