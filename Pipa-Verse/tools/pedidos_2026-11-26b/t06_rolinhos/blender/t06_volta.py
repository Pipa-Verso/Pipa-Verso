# quanto do contorno do rolinho a mão esquerda cobre: ângulo (em volta do eixo, 0 = topo, + = frente) dos vértices de cada parte
# da mão a ≤ 6 mm da superfície do rolinho, no quadro 0
import bpy, math
from mathutils import Vector
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; M = bpy.data.objects["Default"]
ob = bpy.data.objects["APROVAR_rolinho"]
G.animation_data.action = bpy.data.actions["segurar_rolinho"]; ob.animation_data.action = bpy.data.actions["segurar_rolinho_peca"]
sc.frame_set(0)
W = ob.matrix_world; C = W.translation.copy(); X = (W.to_3x3() @ Vector((1, 0, 0))).normalized(); Up = Vector((0, 0, 1)); Up = (Up - X * Up.dot(X)).normalized()
Fw = Up.cross(X).normalized()
if (C - (G.matrix_world @ G.pose.bones["Hips"].head)).dot(Fw) < 0: Fw = -Fw
GR = {g.index: g.name for g in M.vertex_groups}
dono = {v.index: GR[max(v.groups, key=lambda x: x.weight).group] for v in M.data.vertices if v.groups}
dg = bpy.context.evaluated_depsgraph_get(); me = M.evaluated_get(dg).to_mesh(); WM = M.matrix_world
partes = {}
for i, n in dono.items():
    if not n.startswith("LeftHand"): continue
    p = WM @ me.vertices[i].co; v = p - C; a = v.dot(X); rad = (v - X * a).length
    if abs(a) > 0.047 or rad - 0.030 > (0.009 if "Thumb" in n else 0.006): continue
    ang = math.degrees(math.atan2((v - X * a).dot(Fw), (v - X * a).dot(Up)))
    k = "Thumb" if "Thumb" in n else ("dedos" if any(d in n for d in ("Index", "Middle", "Ring", "Pinky")) else "palma")
    partes.setdefault(k, []).append(ang)
M.evaluated_get(dg).to_mesh_clear()
result = {k: (round(min(v)), round(max(v)), len(v)) for k, v in partes.items()}
