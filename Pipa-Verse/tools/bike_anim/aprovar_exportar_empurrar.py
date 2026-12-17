import bpy, json
from mathutils import Matrix, Vector
for n in ('pegar_guidao_bmx', 'empurrar_bmx'):
    a = bpy.data.actions[n]; nv = n + '_APROVADA'
    if bpy.data.actions.get(nv): bpy.data.actions.remove(bpy.data.actions[nv])
    c = a.copy(); c.name = nv; c.use_fake_user = True
bpy.ops.wm.save_mainfile(filepath=bpy.data.filepath)
bpy.ops.wm.save_as_mainfile(filepath=bpy.data.filepath.replace('.blend', '_empurrar_aprovado_2026-10-16.blend'), copy=True)
exec(open(r"D:/Pipa Verse/Pipa-Verse/tools/skate_anim/exportar_pose_json_skate.py", encoding="utf-8").read())
G = bpy.data.objects["Genies"]
for n, saida in (('pegar_guidao_bmx_APROVADA', 'pose_bmx_pegar_guidao'), ('empurrar_bmx_APROVADA', 'pose_bmx_empurrar')):
    d = exportar(n, G, f"C:/re_skate/unity_stage/{saida}.json"); print("exportado", saida, d["quadros"], "q", len(d["ossos"]), "ossos")
# lugar da bike em relação à origem do corpo (eixo do Unity): (x,y,z)->(−x,z,−y); quatérnion (w,x,y,z)->(x,−z,y,w)
B = bpy.data.objects['BMX_Azul']; rel = G.matrix_world.inverted() @ B.matrix_world
p = rel.translation; q = rel.to_quaternion()
w_, x_, y_, z_ = q.w, q.x, -q.z, q.y
if w_ < 0: w_, x_, y_, z_ = -w_, -x_, -y_, -z_
json.dump({"pos": [round(-p.x, 5), round(p.z, 5), round(-p.y, 5)], "rot": [round(x_, 6), round(y_, 6), round(z_, 6), round(w_, 6)]}, open("C:/re_skate/unity_stage/bmx_empurrar_bike.json", "w"))
print("bike relativa ao corpo (Unity):", [round(-p.x, 3), round(p.z, 3), round(-p.y, 3)])
