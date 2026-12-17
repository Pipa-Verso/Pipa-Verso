import bpy
from mathutils import Matrix, Vector
SK = bpy.data.objects['Skate']; M0 = Matrix(SK['SK_M0']); D = bpy.data.objects['Skating_Board']
antes = SK.matrix_world.copy(); acao = SK.animation_data.action if SK.animation_data else None
if SK.animation_data: SK.animation_data.action = None
SK.matrix_world = M0; bpy.context.view_layer.update()
dg = bpy.context.evaluated_depsgraph_get(); ev = D.evaluated_get(dg); me = ev.to_mesh(); vs = [D.matrix_world @ v.co for v in me.vertices]; ev.to_mesh_clear()
ys = [v.y for v in vs]; xs = [v.x for v in vs]
tail = max(ys); nose = min(ys); xc = (max(xs) + min(xs)) / 2
pt = [v for v in vs if v.y > tail - 0.01]; pn = [v for v in vs if v.y < nose + 0.01]
meio = [v for v in vs if abs(v.y - (tail + nose) / 2) < 0.03]
print("x centro", round(xc, 4), "largura", round(max(xs) - min(xs), 4), "| tail y", round(tail, 4), "z", round(min(v.z for v in pt), 4), "a", round(max(v.z for v in pt), 4), "| nose y", round(nose, 4), "| meio topo", round(max(v.z for v in meio), 4), "fundo", round(min(v.z for v in meio), 4))
for nome in ('Wheels2', 'Wheels4', 'Wheels5', 'Wheels6'):
    o = bpy.data.objects[nome]; ev = o.evaluated_get(dg); m = ev.to_mesh(); w = [o.matrix_world @ v.co for v in m.vertices]; ev.to_mesh_clear()
    c = sum(w, Vector()) / len(w); print(nome, "centro", tuple(round(a, 4) for a in c), "fundo z", round(min(v.z for v in w), 4))
SK.matrix_world = antes
if SK.animation_data: SK.animation_data.action = acao
