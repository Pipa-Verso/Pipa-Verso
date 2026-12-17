# Corpo do gato (dados brutos) em pé, frente -Y, chão z=0, tamanho real. Resultado: objeto "Gato" na coleção Gato.
import bpy, math
from mathutils import Vector, Matrix
COMPRIMENTO_CORPO = 0.46   # focinho até a base do rabo
src = [o for o in bpy.data.collections["Gato_assado"].objects if o.type == 'MESH' and 'frip' in o.data.materials[0].name][0]
col = bpy.data.collections.get("Gato") or bpy.data.collections.new("Gato")
if col.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col)
for o in list(col.objects): bpy.data.objects.remove(o, do_unlink=True)
g = src.copy(); g.data = src.data.copy(); g.name = "Gato"; g.data.name = "Gato"; col.objects.link(g); col.hide_viewport = False
for o in col.objects: o.hide_set(False)
# patas para baixo: 180° em torno do eixo do comprimento (x)
g.data.transform(Matrix.Rotation(math.pi, 4, 'X'))
vs = [v.co for v in g.data.vertices]
mn = Vector([min(v[i] for v in vs) for i in range(3)]); mx = Vector([max(v[i] for v in vs) for i in range(3)])
# cabeça = extremo em x com o ponto mais alto perto dele; rabo no outro lado
alto_xmin = max(v.z for v in vs if v.x < mn.x + 0.15 * (mx.x - mn.x)); alto_xmax = max(v.z for v in vs if v.x > mx.x - 0.15 * (mx.x - mn.x))
cabeca_em_xmax = alto_xmax > alto_xmin
print("altura perto de x mín", round(alto_xmin, 1), "x máx", round(alto_xmax, 1), "-> cabeça em", "x+" if cabeca_em_xmax else "x-")
g.data.transform(Matrix.Rotation(math.radians(-90 if cabeca_em_xmax else 90), 4, 'Z'))   # cabeça para -Y
vs = [v.co for v in g.data.vertices]
mn = Vector([min(v[i] for v in vs) for i in range(3)]); mx = Vector([max(v[i] for v in vs) for i in range(3)])
# comprimento do corpo: da ponta do focinho (y mín) até onde o rabo começa (ponto mais alto atrás do quadril cai -> usar 62% do total como referência inicial)
total = mx.y - mn.y
print("tamanho bruto", [round(x, 1) for x in mx - mn])
