import bpy, sys; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
exec(open(r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies/tex_pescoco.py", encoding="utf-8").read())   # textura de novo a partir da original
import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
exec(open(r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies/tex_cabelo.py", encoding='utf-8').read())
import foto; importlib.reload(foto)
from mathutils import Vector
C = ['Digo_genies', 'Esqueleto_Esq_Digo_genies', 'Digo_cabeca']
for c in bpy.context.view_layer.layer_collection.children: c.hide_viewport = c.name not in C
for o in bpy.context.scene.collection.objects: o.hide_set(True)
alvo = Vector((0, 0.03, 1.33))
for nome, d in (('f', (0, -1, -0.05)), ('l', (1, 0.2, -0.1)), ('t', (0, 1, -0.05)), ('34t', (-0.7, 0.6, -0.1)), ('topo', (0.2, 0.4, 1.0)), ('34', (0.7, -0.7, 0.0))):
    foto.foto('h2_' + nome, None, alvo + Vector(d).normalized() * 0.62, alvo, 50)
bpy.ops.wm.save_mainfile()
exec(open(r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies/uv_vermelho.py", encoding='utf-8').read())
exec(open(r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies/tex_costura.py", encoding='utf-8').read())
for nome, d in (('topo', (0.2, 0.4, 1.0)), ('34', (0.7, -0.7, 0.0))):
    foto.foto('h2_' + nome, None, alvo + Vector(d).normalized() * 0.62, alvo, 50)
bpy.ops.wm.save_mainfile()
