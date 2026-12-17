import bpy, json, math
from mathutils import Vector
CODE = open(r"D:\Pipa Verse\Pipa-Verse\tools\centro\foto_camera.py", encoding="utf-8").read()
def f(**k):
    g = {"bpy": bpy, "MODO": "MATERIAL"}; g.update(k); exec(compile(CODE, "f", "exec"), g)
for n in ("Terraco_01", "Terraco_02"):
    e = bpy.data.objects[n]; p = e.matrix_world.translation; fr = e.matrix_world.to_3x3() @ Vector((0.3, -1, 0)); fr.normalize()
    f(VISTA="persp", FOTO="t_" + n, POS=tuple(p + fr * 16 + Vector((0, 0, 9))), ALVO=tuple(p + Vector((0, 0, 2))))
for t in ("LojaRoupas", "LojaPipas"):
    e = [o for o in bpy.data.objects if o.get("interior") == t][0]
    bat = [c for c in e.children_recursive if c.name.startswith("Batentes")][0]
    cs = [bat.matrix_world @ Vector(c) for c in bat.bound_box]
    fc = Vector((sum(c.x for c in cs) / 8, sum(c.y for c in cs) / 8, 0)); ce = Vector((e.location.x, e.location.y, 0)); d = (ce - fc).normalized()
    # de dentro, olhando para a vitrine (onde ficam os bustos) e para o lado
    f(VISTA="persp", FOTO="int2_" + t, POS=tuple(ce + d * 2 + Vector((0, 0, 1.8))), ALVO=tuple(fc + Vector((0, 0, 1.0))))
# vento e pontos: vista de cima em sólido, volumes visíveis em arame
f(VISTA="topo", FOTO="vento_topo", MODO="SOLID")
