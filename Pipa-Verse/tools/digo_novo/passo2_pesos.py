# Passo 2 (Digo novo): pesos. Calor dos ossos numa cópia fechada (voxel 1 cm) → transferidos para a malha de 424 mil vértices.
import bpy, sys, importlib, math, time
from mathutils import Matrix, Euler
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo"); import foto_lib; importlib.reload(foto_lib)
t0 = time.time()
N = bpy.data.objects["Digo_novo_malha"]; R = bpy.data.objects["Digo_novo_rig"]
for n in ("head_end", "headfront"): R.data.bones[n].use_deform = False   # cabeça inteira no Head
area = next(a for w in bpy.context.window_manager.windows for a in w.screen.areas if a.type == 'VIEW_3D')
win = next(w for w in bpy.context.window_manager.windows if area in w.screen.areas[:])
def ctx(**k): return bpy.context.temp_override(window=win, area=area, **k)
P = bpy.data.objects.get("Digo_novo_proxy")
if P: bpy.data.objects.remove(P, do_unlink=True)
P = N.copy(); P.data = N.data.copy(); P.name = "Digo_novo_proxy"; bpy.data.collections["Digo_novo"].objects.link(P)
for m in list(P.modifiers): P.modifiers.remove(m)
P.vertex_groups.clear()
rm = P.modifiers.new("remesh", 'REMESH'); rm.mode = 'VOXEL'; rm.voxel_size = 0.01; rm.adaptivity = 0.0
with ctx(object=P, active_object=P): bpy.ops.object.modifier_apply(modifier="remesh")
print("proxy", len(P.data.vertices), "vértices", round(time.time() - t0, 1), "s")
# o calor do Blender falha em objetos pequenos: faz tudo em cópias 10× maiores e copia os pesos pelo índice do vértice
P10 = P.copy(); P10.data = P.data.copy(); P10.name = "_proxy10"; bpy.data.collections["Digo_novo"].objects.link(P10)
R10 = R.copy(); R10.data = R.data.copy(); R10.name = "_rig10"; bpy.data.collections["Digo_novo"].objects.link(R10)
S = Matrix.Scale(10, 4)
P10.data.transform(S); P10.matrix_world = Matrix.Identity(4)
for o in bpy.context.view_layer.objects: o.select_set(False)
R10.select_set(True); bpy.context.view_layer.objects.active = R10
with ctx(active_object=R10, object=R10):
    bpy.ops.object.mode_set(mode='EDIT')
    for e in R10.data.edit_bones: e.head = e.head * 10; e.tail = e.tail * 10
    bpy.ops.object.mode_set(mode='OBJECT')
for o in bpy.context.view_layer.objects: o.select_set(False)
P10.select_set(True); R10.select_set(True); bpy.context.view_layer.objects.active = R10
with ctx(active_object=R10, object=R10, selected_objects=[P10, R10], selected_editable_objects=[P10, R10]):
    bpy.ops.object.parent_set(type='ARMATURE_AUTO')
for g in P10.vertex_groups: P.vertex_groups.new(name=g.name)
for v in P10.data.vertices:
    for ge in v.groups: P.vertex_groups[P10.vertex_groups[ge.group].name].add([v.index], ge.weight, 'REPLACE')
bpy.data.objects.remove(P10, do_unlink=True); bpy.data.objects.remove(R10, do_unlink=True)
vazios = sum(1 for v in P.data.vertices if not v.groups)
print("calor feito", round(time.time() - t0, 1), "s; vértices sem peso no proxy:", vazios)
# transfere para a malha final
N.vertex_groups.clear()
for m in list(N.modifiers): N.modifiers.remove(m)
dt = N.modifiers.new("pesos", 'DATA_TRANSFER'); dt.object = P; dt.use_vert_data = True; dt.data_types_verts = {'VGROUP_WEIGHTS'}; dt.vert_mapping = 'POLYINTERP_NEAREST'
for o in bpy.context.view_layer.objects: o.select_set(False)
N.select_set(True); bpy.context.view_layer.objects.active = N
with ctx(object=N, active_object=N):
    bpy.ops.object.datalayout_transfer(modifier="pesos")
    bpy.ops.object.modifier_apply(modifier="pesos")
print("transferido", round(time.time() - t0, 1), "s; grupos", [g.name for g in N.vertex_groups])
N.parent = R; N.matrix_parent_inverse = R.matrix_world.inverted()
am = N.modifiers.new("Armature", 'ARMATURE'); am.object = R
P.hide_set(True); P.hide_render = True
# teste de dobra
R.data.pose_position = 'POSE'
pb = R.pose.bones
for b in pb: b.rotation_mode = 'XYZ'; b.matrix_basis = Matrix.Identity(4)
pb["LeftArm"].rotation_euler = Euler((0, 0, math.radians(-60)))   # eixo local qualquer: só para ver a dobra
pb["LeftForeArm"].rotation_euler = Euler((0, 0, math.radians(-70)))
pb["RightUpLeg"].rotation_euler = Euler((math.radians(-50), 0, 0))
pb["RightLeg"].rotation_euler = Euler((math.radians(70), 0, 0))
pb["Head"].rotation_euler = Euler((0, 0, math.radians(30)))
bpy.context.view_layer.update()
foto_lib.foto("02_dobra_frente", (0, 0, 0.82), 2.6, 0, 0)
foto_lib.foto("02_dobra_34", (0, 0, 0.82), 2.6, 40, 10)
for b in pb: b.matrix_basis = Matrix.Identity(4)
print("total", round(time.time() - t0, 1), "s")
