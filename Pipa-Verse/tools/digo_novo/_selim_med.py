import bpy
from mathutils import Matrix, Vector
BR = bpy.data.objects["BMX_Azul"]
for n in ("Seat", "Iron Bar", "Frameset"):
    o = bpy.data.objects[n]; m = Matrix([o["repouso"][i * 4:i * 4 + 4] for i in range(4)])
    vs = [m @ v.co for v in o.data.vertices]
    if n == "Frameset":
        sel = [v for v in vs if abs(v.x) < 0.03 and v.y > 0.02]
        print(n, "perto do tubo do selim: z máx", round(max(v.z for v in sel), 3))
    else:
        print(n, "z", round(min(v.z for v in vs), 3), "a", round(max(v.z for v in vs), 3), "y", round(min(v.y for v in vs), 3), round(max(v.y for v in vs), 3))
o = bpy.data.objects["Seat"]; m = Matrix([o["repouso_original"][i * 4:i * 4 + 4] for i in range(4)]) if "repouso_original" in o else None
if m: vs = [m @ v.co for v in o.data.vertices]; print("Seat ORIGINAL z", round(min(v.z for v in vs), 3), "a", round(max(v.z for v in vs), 3))
