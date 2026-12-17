# Passo 2 (Digo novo): pesos. Calor dos ossos numa cópia fechada (voxel 1 cm) → transferidos para a malha de 424 mil vértices.
import bpy, sys, importlib, math, time
from mathutils import Matrix, Euler
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo"); import foto_lib; importlib.reload(foto_lib)
t0 = time.time()
N = bpy.data.objects["Digo_novo_malha"]; R = bpy.data.objects["Digo_novo_rig"]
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
# ---- pesos do proxy já na malha: alisa ao longo da superfície (costuras soldadas)
import numpy as np
nv = len(N.data.vertices); co = np.empty(nv * 3); N.data.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
nomes = [g.name for g in N.vertex_groups]; W = np.zeros((nv, len(nomes)))
for v in N.data.vertices:
    for g in v.groups: W[v.index, g.group] = g.weight
W /= np.maximum(W.sum(1, keepdims=True), 1e-9)
# suavização AO LONGO DA SUPERFÍCIE: os 974 pedaços são juntados pelas costuras (mesma posição = mesmo nó) e os pesos são
# alisados pelas arestas desse grafo; não vaza entre braço e tronco nem entre as pernas, e as costuras ficam iguais.
ITER = globals().get("ITER", 25)
chv0 = np.round(co / 1e-5).astype(np.int64); _, no = np.unique(chv0, axis=0, return_inverse=True); no = no.ravel(); nn = no.max() + 1
ed = np.empty(len(N.data.edges) * 2, dtype=np.int64); N.data.edges.foreach_get("vertices", ed); ed = no[ed.reshape(-1, 2)]
ed = ed[ed[:, 0] != ed[:, 1]]; ed = np.unique(np.sort(ed, 1), axis=0)
cnt = np.bincount(no, minlength=nn).astype(float)
Wn = np.zeros((nn, W.shape[1])); np.add.at(Wn, no, W); Wn /= cnt[:, None]
grau = np.bincount(ed.ravel(), minlength=nn).astype(float); grau[grau == 0] = 1
for _ in range(ITER):
    sm = np.zeros_like(Wn); np.add.at(sm, ed[:, 0], Wn[ed[:, 1]]); np.add.at(sm, ed[:, 1], Wn[ed[:, 0]])
    Wn = 0.5 * Wn + 0.5 * sm / grau[:, None]
W = Wn[no]
W[W < 0.005] = 0; W /= np.maximum(W.sum(1, keepdims=True), 1e-9)
print("nós soldados", nn, "arestas", len(ed), "iterações", ITER)
N.vertex_groups.clear()
for k, n in enumerate(nomes):
    g = N.vertex_groups.new(name=n); w = W[:, k]; idx = np.nonzero(w)[0]
    for val in np.unique(np.round(w[idx], 3)): g.add(idx[np.round(w[idx], 3) == val].tolist(), float(val), 'REPLACE')
N.parent = R; N.matrix_parent_inverse = R.matrix_world.inverted()
am = N.modifiers.new("Armature", 'ARMATURE'); am.object = R
P.hide_set(True); P.hide_render = True
print("pesos prontos", round(time.time() - t0, 1), "s")
