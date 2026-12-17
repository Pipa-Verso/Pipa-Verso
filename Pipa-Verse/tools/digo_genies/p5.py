import bpy, json, numpy as np
from mathutils import Vector, Matrix
J = json.load(open(r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies/juntas_genies.json"))
def gj(n, lado):
    v = Vector(J[n]);
    pass  # J já tem os dois lados
    return v
r = bpy.data.objects['Digo_novo_rig']; r.data.pose_position = 'POSE'
for pb in r.pose.bones: pb.matrix_basis = Matrix()
bpy.context.view_layer.update()
CAD = [('Arm', 'Arm', 'ForeArm'), ('ForeArm', 'ForeArm', 'Hand'), ('Hand', 'Hand', 'HandMiddle1'),
       ('UpLeg', 'UpLeg', 'Leg'), ('Leg', 'Leg', 'Foot'), ('Foot', 'Foot', 'ToeBase')]
for lado in ('Left', 'Right'):
    for osso, a, b in CAD:
        pb = r.pose.bones[lado + osso]
        alvo = (gj(lado + b, lado) - gj(lado + a, lado)).normalized()
        alvo_arm = (r.matrix_world.inverted().to_3x3() @ alvo).normalized()
        cur = (pb.tail - pb.head).normalized()
        q = cur.rotation_difference(alvo_arm).to_matrix().to_4x4()
        h = pb.head.copy()
        pb.matrix = Matrix.Translation(h) @ q @ Matrix.Translation(-h) @ pb.matrix
        bpy.context.view_layer.update()
# molde: malha do Digo nesta pose, como objeto solto alinhado ao Genies (x = 0)
d = bpy.data.objects['Digo_novo_malha']
dg = bpy.context.evaluated_depsgraph_get()
me = bpy.data.meshes.new_from_object(d.evaluated_get(dg))
me.transform(d.matrix_world); me.transform(Matrix.Translation((-r.location.x, 0, 0)))
old = bpy.data.objects.get('Molde_Digo')
if old: bpy.data.objects.remove(old)
col = bpy.data.collections.get('Molde') or bpy.data.collections.new('Molde')
if col.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col)
mo = bpy.data.objects.new('Molde_Digo', me); col.objects.link(mo)
P = np.array([v.co[:] for v in me.vertices])
print('molde', len(P), 'vért; z', P[:,2].min().round(3), P[:,2].max().round(3), 'x', P[:,0].min().round(3), P[:,0].max().round(3))
for lado in ('Left',):
    for n in ('Arm', 'ForeArm', 'Hand', 'UpLeg', 'Leg', 'Foot'):
        pb = r.pose.bones[lado + n]; print(n, 'digo', [round(x, 3) for x in (r.matrix_world @ pb.head - Vector((r.location.x, 0, 0)))], 'genies', [round(x, 3) for x in J[lado + n]])
bpy.ops.wm.save_mainfile()
