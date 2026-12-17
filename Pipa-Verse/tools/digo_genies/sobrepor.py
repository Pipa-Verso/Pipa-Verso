# Fotos com a mesma câmera: Digo Genies x régua (Digo de referência alinhado por olhos e queixo). Só para comparar.
import bpy, sys, importlib, numpy as np
from mathutils import Matrix, Vector
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import foto; importlib.reload(foto)
S = 0.834; E_REF = Vector((-0.0026, -0.133, 1.3598)); E_GEN = Vector((0.0, -0.0625, 1.354))
def regua():
    mo = bpy.data.objects['Molde_Digo']
    mo.matrix_world = Matrix.Translation(E_GEN) @ Matrix.Scale(S, 4) @ Matrix.Translation(-E_REF)
    return mo
def par(nome, vista, centro=(0, -0.02, 1.35), dist=0.62):
    mo = regua(); mo.hide_render = False
    col = bpy.data.collections['Molde']
    foto.ver(nome + '_gen', ['Digo_genies', 'Esqueleto_Esq_Digo_genies', 'Digo_cabelo'], vista, perto=(centro, dist))
    mo.hide_set(False)
    foto.ver(nome + '_ref', ['Molde'], vista, perto=(centro, dist))
    mo.hide_set(True)
    for c in bpy.context.view_layer.layer_collection.children: c.hide_viewport = c.name in ('Foto', 'Molde')
