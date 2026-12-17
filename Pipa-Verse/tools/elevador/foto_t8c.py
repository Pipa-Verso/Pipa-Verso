import sys, bpy, math; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/elevador")
import importlib, foto_lib; importlib.reload(foto_lib)
from mathutils import Vector
foto_lib.foto("t8c_planta", (443.0, 369.96, 74), 16, 0, 89, lente=35)
dg = bpy.context.evaluated_depsgraph_get()
# borda do telhado no lado oeste: raio a partir do centro até onde não há mais laje/parapeito
c = Vector((449.26, 369.965))
for ang in (150, 165, 180, 195, 210):
    a = math.radians(ang); d = Vector((math.cos(a), math.sin(a)))
    ult = None
    for k in range(0, 1200):
        r = k * 0.01; p = c + d * r
        ok, loc, n, i, ob, _ = bpy.context.scene.ray_cast(dg, Vector((p.x, p.y, 120)), Vector((0, 0, -1)))
        if ok and loc.z > 73.0: ult = (round(r, 2), round(loc.z, 2), ob.name)
    print("ângulo", ang, "último ponto do telhado/parapeito:", ult)
for n in ("T8_Elevador_Topo_Cabin", "T8_CM_Parede_Esq", "T8_CM_Parede_Dir", "T8_CM_Parede_Fundo", "T8_CM_Frente_Esq"):
    o = bpy.data.objects.get(n)
    if o:
        bb = [o.matrix_world @ Vector(v) for v in o.bound_box]
        print(n, [round(min(v[i] for v in bb), 2) for i in range(3)], [round(max(v[i] for v in bb), 2) for i in range(3)], "raio máx", round(max((Vector((v.x, v.y)) - c).length for v in bb), 2))
