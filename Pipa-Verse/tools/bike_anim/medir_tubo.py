import bpy
from mathutils import Vector, Matrix
R = bpy.data.objects["BMX_Azul"]; Ri = R.matrix_world.inverted()
fr = [o for o in R.children if o.name.startswith("Frameset")][0]
ib = [o for o in R.children if o.name.startswith("Iron Bar")][0]
vs = [Ri @ (fr.matrix_world @ v.co) for v in fr.data.vertices]
topo = [v for v in vs if v.z > 0.55 and -0.05 < v.y < 0.2 and abs(v.x) < 0.04]
print("vértices do topo do tubo do selim:", len(topo))
if topo:
    zmax = max(v.z for v in topo); anel = [v for v in topo if v.z > zmax - 0.012]
    c = sum(anel, Vector()) / len(anel); print("topo do tubo: centro", tuple(round(x, 4) for x in c), "raio", round(max((v - c).length for v in anel), 4), "n", len(anel))
    # eixo: anel do topo -> pontos do tubo mais abaixo (z 0.40–0.50) perto da linha
    meio = [v for v in vs if 0.40 < v.z < 0.50 and abs(v.x) < 0.04 and -0.1 < v.y < 0.2]
    print("pontos do tubo a meia altura:", len(meio))
    if meio:
        cm = sum(meio, Vector()) / len(meio); d = (c - cm).normalized(); print("eixo do tubo", tuple(round(x, 4) for x in d), "ângulo da vertical", round(d.angle(Vector((0, 0, 1))) * 57.3, 1))
orig = Matrix([ib["repouso_original"][i * 4:i * 4 + 4] for i in range(4)])
iv = [orig @ v.co for v in ib.data.vertices]
for z0 in (0.58, 0.60, 0.62, 0.64, 0.66):
    s = [v for v in iv if abs(v.z - z0) < 0.006]
    if s: cc = sum(s, Vector()) / len(s); print(f"canote original z {z0}: centro {tuple(round(x,4) for x in cc)} raio {round(max((v-cc).length for v in s),4)}")
