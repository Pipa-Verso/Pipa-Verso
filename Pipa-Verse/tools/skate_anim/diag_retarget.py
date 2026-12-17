import bpy, json
from mathutils import Matrix, Vector, Quaternion
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/skate_base.py", encoding="utf-8").read())
d = json.load(open(r"C:\re_skate\amostras\R_Com_Pushing_Light.json"))
C = Matrix(((-1, 0, 0), (0, 0, -1), (0, 1, 0)))
def pos_u(v): return C @ Vector(v[:3])
r = d['repouso']
off = PH('Hips') - pos_u(r['Hips'])
for n in ('Hips','LeftUpLeg','LeftLeg','LeftFoot','LeftArm','LeftHand','Head'):
    print(n, "blender", tuple(round(x,3) for x in PH(n)), "| unity conv", tuple(round(x,3) for x in pos_u(r[n]) + off))
print("W escala", tuple(round(x,4) for x in W.to_scale()), "rot", tuple(round(x,3) for x in W.to_euler()))
# eixo do osso no repouso: Blender (cabeça→cauda) vs rotação Unity aplicada a cada eixo local
def rot_u(v): q = Quaternion((v[6], v[3], v[4], v[5])); return C @ q.to_matrix() @ C.transposed()
for n in ('LeftUpLeg','LeftLeg'):
    ru = rot_u(r[n]); dirb = (PT(n) - PH(n)).normalized()
    print(n, "dir blender", tuple(round(x,2) for x in dirb), "| colunas Unity", [tuple(round(x,2) for x in ru.col[i]) for i in range(3)])
