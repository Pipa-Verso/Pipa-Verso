import bpy
from mathutils import Vector, Matrix
g = bpy.data.objects["Gato"]; vs = [v.co for v in g.data.vertices]
zmin = min(v.z for v in vs); ymin = min(v.y for v in vs); xm = (min(v.x for v in vs) + max(v.x for v in vs)) / 2
s = 0.46 / 600.0
# origem: entre as patas (centro do corpo em y ~ 350 unidades do focinho), chão z=0
g.data.transform(Matrix.Scale(s, 4) @ Matrix.Translation(Vector((-xm, -(ymin + 350), -zmin))))
g.location = (0, 0, 0); g.rotation_euler = (0, 0, 0); g.scale = (1, 1, 1)
vs = [v.co for v in g.data.vertices]
print("limites", [round(min(v[i] for v in vs), 3) for i in range(3)], [round(max(v[i] for v in vs), 3) for i in range(3)])
bpy.ops.wm.save_mainfile()
OVERLAYS = True
for v, nm in (("lado", "gato_lado"), ("tres4", "gato_tres4"), ("frente", "gato_frente")):
    COL="Gato"; VISTA=v; NOME=nm; OBJS=["Gato"]
    exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\foto.py", encoding="utf-8").read())
