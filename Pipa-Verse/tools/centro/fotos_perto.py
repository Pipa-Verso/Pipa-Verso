import bpy, json, math
from mathutils import Vector
A = json.load(open(r"D:\Pipa Verse\Pipa-Verse\tools\centro\alvos.json"))
CODE = open(r"D:\Pipa Verse\Pipa-Verse\tools\centro\foto_camera.py", encoding="utf-8").read()
def foto(nome, alvo, rz, dist, alt, lado=0.0):
    n = Vector((math.sin(rz), -math.cos(rz), 0))     # frente do objeto (-Y girado)
    t = Vector((math.cos(rz), math.sin(rz), 0))
    a = Vector(alvo); pos = a + n * dist + t * lado + Vector((0, 0, alt))
    exec(compile(CODE, "foto_camera.py", "exec"), {"bpy": bpy, "VISTA": "persp", "FOTO": nome, "POS": tuple(pos), "ALVO": tuple(a + Vector((0, 0, alt * 0.5)))})
foto("perto_escada", A["esc"], A["esc_rz"], 9, 4.0, 4.0)
foto("perto_porta", A["porta"], A["porta_rz"], 9, 2.5, 3.0)
exec(compile(CODE, "foto_camera.py", "exec"), {"bpy": bpy, "VISTA": "persp", "FOTO": "rua_olho", "POS": (4.0, -150.0, 1.7), "ALVO": (4.0, 0.0, 6.0)})
