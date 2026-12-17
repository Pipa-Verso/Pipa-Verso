import bpy, json
from mathutils import Vector
CODE = open(r"D:\Pipa Verse\Pipa-Verse\tools\centro\foto_camera.py", encoding="utf-8").read()
def f(**k):
    g = {"bpy": bpy, "MODO": "MATERIAL"}; g.update(k); exec(compile(CODE, "f", "exec"), g)
bpy.context.view_layer.update()
f(VISTA="persp", FOTO="m_sul", POS=(0, -330, 140), ALVO=(0, -10, 10))
f(VISTA="persp", FOTO="m_rua", POS=(4.0, -150.0, 1.7), ALVO=(4.0, 0.0, 6.0))
f(VISTA="persp", FOTO="m_bulevar", POS=(-120, 27, 1.7), ALVO=(0, 27, 4))
# escada numa torre
t = [o for o in bpy.data.objects if o.name.startswith("EscadaMao") and o.parent and o.parent.name.startswith("Torre_") and "redonda" not in o.parent.name][0]
w = t.matrix_world; fr = w.to_3x3() @ Vector((0, -1, 0)); p = w.translation
f(VISTA="persp", FOTO="m_escada_torre", POS=tuple(p + fr * 9 + Vector((3, 0, 3))), ALVO=tuple(p + Vector((0, 0, 6))))
f(VISTA="persp", FOTO="m_escada_torre_topo", POS=tuple(p + fr * 6 + Vector((2, 0, json.loads(t["escada_mao"])["topo"] + 4))), ALVO=tuple(p + Vector((0, 0, json.loads(t["escada_mao"])["topo"] - 1))))
print("torre da escada:", t.parent.name)
# interiores: olho a 1,85 m logo depois da porta, olhando o fundo
for e in [o for o in bpy.data.objects if o.get("interior")]:
    bat = [c for c in e.children_recursive if c.name.startswith("Batentes")][0]
    cs = [bat.matrix_world @ Vector(c) for c in bat.bound_box]
    fc = Vector((sum(c.x for c in cs) / 8, sum(c.y for c in cs) / 8, 0))
    ce = Vector((e.location.x, e.location.y, 0)); dentro = (ce - fc); dentro.z = 0; dentro.normalize()
    pos = fc + dentro * 0.9 + Vector((0, 0, 1.85)); alvo = ce + dentro * 6 + Vector((0, 0, 1.2))
    f(VISTA="persp", FOTO="int_" + e["interior"], POS=tuple(pos), ALVO=tuple(alvo))
