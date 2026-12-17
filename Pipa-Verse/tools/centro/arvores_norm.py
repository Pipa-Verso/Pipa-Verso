import bpy
from mathutils import Vector
tmp = bpy.data.collections["Teste_arvores"]
raizes = [o for o in tmp.objects if o.parent is None]
alvo = {"tree": 7.0, "palm": 9.0, "Sketchfab": 6.0}
bpy.context.view_layer.update()
x = 400.0
for r in sorted(raizes, key=lambda o: o.location.x):
    ms = [o for o in r.children_recursive if o.type == 'MESH']
    cs = [o.matrix_world @ Vector(c) for o in ms for c in o.bound_box]
    h = max(c.z for c in cs) - min(c.z for c in cs)
    nome = " ".join(o.name for o in r.children_recursive)[:60]
    H = 9.0 if "Palm" in nome else 7.0
    r.scale = r.scale * (H / h)
    bpy.context.view_layer.update()
    cs = [o.matrix_world @ Vector(c) for o in ms for c in o.bound_box]
    r.location.z -= min(c.z for c in cs); r.location.x = x; r.location.y = 0; x += 12
    print(r.name, "h", round(h, 3), "->", H, nome)
# fundo: céu
w = bpy.context.scene.world or bpy.data.worlds.new("Mundo"); bpy.context.scene.world = w
CODE = open(r"D:\Pipa Verse\Pipa-Verse\tools\centro\foto_camera.py", encoding="utf-8").read()
exec(compile(CODE, "f", "exec"), {"bpy": bpy, "VISTA": "persp", "FOTO": "arvores_assets", "POS": (424, -40, 6), "ALVO": (424, 0, 4), "MODO": "MATERIAL"})
