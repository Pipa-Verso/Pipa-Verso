# antes x depois do nariz, mesmos ângulos (antes = sem o passo do nariz)
import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import tubo, nariz, foto
for m in (tubo, nariz, foto): importlib.reload(m)
from mathutils import Vector
def fotos(pref):
    C = ['Digo_genies', 'Esqueleto_Esq_Digo_genies', 'Digo_cabeca']
    for c in bpy.context.view_layer.layer_collection.children: c.hide_viewport = c.name not in C
    for o in bpy.context.scene.collection.objects: o.hide_set(True)
    for nome, d in (('lado', (1, 0, 0.05)), ('34', (0.7, -0.7, 0.05)), ('frente', (0, -1, 0.02))):
        c = Vector((0, -0.1, 1.31)); foto.foto(pref + nome, None, c + Vector(d).normalized() * 0.30, c, 50)
tubo.fazer(); fotos('na_antes_')
print('nariz', nariz.fazer()); fotos('na_depois_')
