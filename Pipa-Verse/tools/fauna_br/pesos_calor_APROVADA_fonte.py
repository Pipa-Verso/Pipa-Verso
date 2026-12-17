# Pesos automáticos (calor) com a malha ampliada 20x (o cálculo falha em malha pequena); vértices sem peso → osso mais perto.
import bpy
OBJ = globals().get("OBJ", "Quati"); ARMN = globals().get("ARMN", "Quati_rig")
if bpy.context.screen and bpy.context.screen.is_animation_playing: bpy.ops.screen.animation_cancel(restore_frame=False)
g = bpy.data.objects[OBJ]; arm = bpy.data.objects[ARMN]
for c in bpy.data.collections: c.hide_viewport = (c.name != OBJ + "_jogo")
acao = arm.animation_data.action if arm.animation_data else None
if arm.animation_data: arm.animation_data.action = None
for pb in arm.pose.bones: pb.location = (0, 0, 0); pb.rotation_quaternion = (1, 0, 0, 0); pb.rotation_euler = (0, 0, 0)
for m in list(g.modifiers): g.modifiers.remove(m)
g.vertex_groups.clear(); g.parent = None; arm.hide_set(False); g.hide_set(False)
K = 20.0
for o in (g, arm): o.scale = (K, K, K)
bpy.ops.object.select_all(action='DESELECT')
for o in (g, arm): o.select_set(True)
bpy.context.view_layer.objects.active = arm; bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
bpy.ops.object.select_all(action='DESELECT'); g.select_set(True); arm.select_set(True); bpy.context.view_layer.objects.active = arm
bpy.ops.object.parent_set(type='ARMATURE_AUTO')
g.parent = None
for o in (g, arm): o.scale = (1 / K, 1 / K, 1 / K)
bpy.ops.object.select_all(action='DESELECT')
for o in (g, arm): o.select_set(True)
bpy.context.view_layer.objects.active = arm; bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
g.parent = arm; g.matrix_parent_inverse.identity(); g.modifiers["Armature"].object = arm
if "raiz" in g.vertex_groups: g.vertex_groups.remove(g.vertex_groups["raiz"])
def dseg(p, a, b): ab = b - a; t = max(0, min(1, (p - a).dot(ab) / ab.length_squared)); return (a + ab * t - p).length
sem = 0
for v in g.data.vertices:
    if sum(x.weight for x in v.groups) < 1e-4:
        bn = min((b for b in arm.data.bones if b.name != "raiz"), key=lambda b: dseg(v.co, b.head_local, b.tail_local)); g.vertex_groups[bn.name].add([v.index], 1.0, 'REPLACE'); sem += 1
if acao: arm.animation_data.action = acao
import collections
print("sem peso corrigidos", sem, "| dominante:", dict(collections.Counter(g.vertex_groups[max(v.groups, key=lambda e: e.weight).group].name for v in g.data.vertices if v.groups).most_common()))
bpy.ops.wm.save_mainfile()
