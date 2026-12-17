import bpy, math
from mathutils import Vector, Matrix
g = bpy.data.objects["Gato"]
oE = Vector((0.1169, -0.2484, 0.3021)); oD = Vector((0.1452, -0.234, 0.3005))
d = oD - oE; ang = math.atan2(d.y, d.x)          # linha dos olhos deve ficar no eixo X
meio = (oE + oD) / 2
R = Matrix.Rotation(-ang, 4, 'Z')
g.data.transform(R @ Matrix.Translation(Vector((-meio.x, -meio.y, 0))))
m2 = R @ Vector((0, 0, 0)); 
vs = [v.co for v in g.data.vertices]
yc = (min(v.y for v in vs) + max(v.y for v in vs)) / 2
# depois de girar: meio dos olhos em x=0; centro do corpo (sem rabo) perto de y=0
corpo = [v for v in vs if v.z > 0.12 and v.y < min(v.y for v in vs) + 0.46]
ym = sum(v.y for v in corpo) / len(corpo)
g.data.transform(Matrix.Translation(Vector((0, -ym, 0))))
vs = [v.co for v in g.data.vertices]
print("girou", round(math.degrees(-ang), 1), "graus; limites", [round(min(v[i] for v in vs), 3) for i in range(3)], [round(max(v[i] for v in vs), 3) for i in range(3)])
olhos = [ (R @ (p - Vector((meio.x, meio.y, 0)))) + Vector((0, -ym, 0)) for p in (oE, oD)]
print("olhos agora", [tuple(round(x, 4) for x in o) for o in olhos])
g["olho_E"] = list(olhos[0]); g["olho_D"] = list(olhos[1])
bpy.ops.wm.save_mainfile()
for v, nm in (("cima", "alinhado_cima"), ("frente", "alinhado_frente"), ("lado", "alinhado_lado")):
    COL="Gato"; VISTA=v; NOME=nm; OBJS=["Gato"]
    exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\foto.py", encoding="utf-8").read())
