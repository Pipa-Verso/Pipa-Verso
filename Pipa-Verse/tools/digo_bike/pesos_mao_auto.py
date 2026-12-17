# Pesos da MÃO do Digo pelo cálculo automático do Blender (calor dos ossos), só nos ossos da mão e dos dedos.
# Uma cópia da malha recebe pesos automáticos de um esqueleto onde só Hand + falanges deformam; os vértices da mão
# (os que hoje pertencem à mão/dedos) recebem esses pesos, escalados pelo peso de mão que já tinham (o pulso continua
# misturando com o antebraço como antes). O resto do corpo não muda.
import bpy
N = bpy.data.objects["Digo_genies"]; C = bpy.data.objects["Digo_corpo"]
DED = ("Thumb", "Index", "Middle", "Ring", "Pinky")
LADOS = ("Left", "Right")
MAO = {L: [f"{L}Hand"] + [f"{L}Hand{d}{k}" for d in DED for k in (1, 2, 3)] for L in LADOS}
TODOS = set(sum(MAO.values(), []))
N.data.pose_position = 'REST'; bpy.context.view_layer.update()

# esqueleto temporário: só a mão deforma
tmp = N.copy(); tmp.data = N.data.copy(); tmp.name = "_tmp_mao"; bpy.context.scene.collection.objects.link(tmp)
for b in tmp.data.bones: b.use_deform = b.name in TODOS
cop = C.copy(); cop.data = C.data.copy(); cop.name = "_tmp_corpo"; bpy.context.scene.collection.objects.link(cop)
cop.parent = None; cop.matrix_world = C.matrix_world.copy()
for m in list(cop.modifiers): cop.modifiers.remove(m)
import bmesh
_gi = {g.index: g.name for g in C.vertex_groups}
manter = {v.index for v in C.data.vertices if any(_gi[g.group] in TODOS and g.weight > 0.05 for g in v.groups)}
bm = bmesh.new(); bm.from_mesh(cop.data)
bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.index not in manter], context='VERTS')
bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-5)   # costuras de UV do glTF: funde para a malha ficar inteira
bm.to_mesh(cop.data); bm.free()
cop.vertex_groups.clear()
print("vértices na mão recortada:", len(cop.data.vertices))
# malha pequena faz o cálculo de calor falhar: cópias ampliadas 10x (só as temporárias)
from mathutils import Matrix
ESC = Matrix.Scale(10.0, 4)
tmp.matrix_world = ESC @ tmp.matrix_world; cop.matrix_world = ESC @ cop.matrix_world
bpy.context.view_layer.update()
area = next(a for w in bpy.context.window_manager.windows for a in w.screen.areas if a.type == 'VIEW_3D')
win = next(w for w in bpy.context.window_manager.windows if area in w.screen.areas[:])
for o in bpy.context.selected_objects: o.select_set(False)
cop.select_set(True); tmp.select_set(True); bpy.context.view_layer.objects.active = tmp
with bpy.context.temp_override(window=win, area=area, active_object=tmp, selected_objects=[cop, tmp], selected_editable_objects=[cop, tmp]):
    bpy.ops.object.parent_set(type='ARMATURE_AUTO')
auto = {g.index: g.name for g in cop.vertex_groups}
print("grupos automáticos:", len(auto))

from mathutils.kdtree import KDTree
kd = KDTree(len(cop.data.vertices))
for v in cop.data.vertices: kd.insert(v.co, v.index)
kd.balance()
gi = {g.index: g.name for g in C.vertex_groups}
trocados = {L: 0 for L in LADOS}
for v in C.data.vertices:
    for L in LADOS:
        atual = {gi[g.group]: g.weight for g in v.groups if gi[g.group] in MAO[L]}
        total = sum(atual.values())
        if total <= 0: continue
        co, j, dist = kd.find(v.co)
        if dist > 1e-5: continue
        va = cop.data.vertices[j]
        novos = {auto[g.group]: g.weight for g in va.groups if auto[g.group] in MAO[L]}
        s = sum(novos.values())
        if s <= 1e-6: continue
        for n in MAO[L]:
            g = C.vertex_groups.get(n) or C.vertex_groups.new(name=n)
            w = total * novos.get(n, 0.0) / s
            if w > 1e-4: g.add([v.index], w, 'REPLACE')
            else: g.remove([v.index])
        trocados[L] += 1
bpy.data.objects.remove(cop, do_unlink=True); bpy.data.objects.remove(tmp, do_unlink=True)
N.data.pose_position = 'POSE'; bpy.context.view_layer.update()
print("vértices da mão com pesos novos:", trocados)
