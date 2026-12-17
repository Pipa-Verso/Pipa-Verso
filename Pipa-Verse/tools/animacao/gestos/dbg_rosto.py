import bpy
from mathutils import Vector
arm = bpy.data.objects['Genies']; P = arm.pose.bones; corpo = bpy.data.objects['Default']
dg = bpy.context.evaluated_depsgraph_get(); ev = corpo.evaluated_get(dg); me = ev.to_mesh()
Ainv = arm.matrix_world.inverted(); Mc = Ainv @ corpo.matrix_world
cab = P['Head'].head
vs = [Mc @ v.co for v in me.vertices]
print("n", len(vs), "cab", tuple(round(x, 3) for x in cab), "perto(<25cm)", sum(1 for v in vs if (v - cab).length < 0.25))
mn = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs))); mx = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
print("caixa corpo (espaço armadura)", tuple(round(x, 3) for x in mn), tuple(round(x, 3) for x in mx))
print("matrix corpo", [tuple(round(x, 3) for x in r) for r in corpo.matrix_world], "pai", corpo.parent.name if corpo.parent else None)
ev.to_mesh_clear()
