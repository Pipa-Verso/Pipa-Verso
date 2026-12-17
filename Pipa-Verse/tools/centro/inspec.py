import bpy, json
from mathutils import Vector
bpy.context.view_layer.update()
esc = [o for o in bpy.data.objects if o.name.startswith("EscadaMao") and o.type == 'MESH' and o.parent]
for o in esc:
    w = o.matrix_world; cs = [w @ Vector(c) for c in o.bound_box]
    print(o.name, o.parent.name, json.loads(o["escada_mao"]), "z", round(min(c.z for c in cs),2), round(max(c.z for c in cs),2), "pos", tuple(round(x,1) for x in w.translation), "rz", round(o.rotation_euler.z,2))
portas = [o for o in bpy.data.objects if o.name.startswith("Porta")]
print("portas", len(portas), "vasos", len([o for o in bpy.data.objects if o.name.startswith("Vaso")]), "caixas GLB", len([o for o in bpy.data.objects if o.name.startswith("CaixaDagua") and o.data and o.data.name == "CaixaGLB"]))
p = portas[0]; print("porta exemplo", p.parent.name, tuple(round(x,1) for x in p.matrix_world.translation))
e = esc[0]; t = e.matrix_world.translation
open(r"D:\Pipa Verse\Pipa-Verse\tools\centro\alvos.json","w").write(json.dumps(dict(esc=list(t), porta=list(p.matrix_world.translation), esc_rz=e.rotation_euler.z + e.parent.rotation_euler.z, porta_rz=p.rotation_euler.z)))
