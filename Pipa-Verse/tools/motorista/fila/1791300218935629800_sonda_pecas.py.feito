import bpy, math
from mathutils import Vector, Matrix
C = "Chevette"
for n in ("Pedal_Acel", "Pedal_Freio", "Pedal_Embr", "Alavanca"):
    o = bpy.data.objects[f"{C}_{n}"]; me = o.data
    vs = [v.co for v in me.vertices]; mn = Vector([min(v[k] for v in vs) for k in range(3)]); mx = Vector([max(v[k] for v in vs) for k in range(3)])
    # ponto mais baixo/atrás (sapata) no espaço local da peça e como ele anda com +10° em X
    low = min(vs, key=lambda v: v.z)
    print(n, "local caixa", tuple(round(x, 3) for x in mn), tuple(round(x, 3) for x in mx), "ponto baixo", tuple(round(x, 3) for x in low),
          "com +10° X ->", tuple(round(x, 3) for x in Matrix.Rotation(math.radians(10), 3, 'X') @ low), "rot raiz Z", round(math.degrees(o.parent.matrix_world.to_euler().z)))
