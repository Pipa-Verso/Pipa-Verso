import bpy
o = bpy.data.objects["Fusca_Pedal_Acel"]; o["sinal"] = -1.0
from mathutils import Vector, Matrix
for n in ("Fusca_Pedal_Acel", "Fusca_Pedal_Freio", "Fusca_Pedal_Embr"):
    ob = bpy.data.objects[n]; vs = [v.co for v in ob.data.vertices]; cb = sum(vs, Vector()) / len(vs)
    print(n, "sinal", ob["sinal"], "centro rel. pivô", tuple(round(x, 3) for x in cb), "avança com o sinal:", round((Matrix.Rotation(0.17 * ob["sinal"], 3, "X") @ cb).y - cb.y, 4))
