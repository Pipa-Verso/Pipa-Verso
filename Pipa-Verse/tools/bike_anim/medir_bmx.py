import bpy
from mathutils import Vector
R = bpy.data.objects["BMX_Azul"]; O = R.matrix_world.translation.copy()
def vs(n): o = bpy.data.objects[n]; return [o.matrix_world @ v.co - O for v in o.data.vertices]
def cen(n): p = vs(n); return sum(p, Vector()) / len(p)
def r(v): return tuple(round(c, 3) for c in v)
filhos = {o.name.split(".")[0] + ("" if "." not in o.name else ""): o.name for o in R.children}
nomes = [o.name for o in R.children]
print("peças:", nomes)
g = [n for n in nomes if n.startswith("Grip")]
for n in g: print("manopla", n, "centro", r(cen(n)))
coroa = [n for n in nomes if n.startswith("Dental")][0]; c = cen(coroa); print("eixo pedivela (coroa)", r(c))
for n in [n for n in nomes if n.startswith("Pedal")]:
    p = cen(n); o = bpy.data.objects[n]; print("pedal", n, "centro", r(p), "origem", r(o.matrix_world.translation - O), "raio", round(Vector((0, p.y - c.y, p.z - c.z)).length, 3))
for n in [n for n in nomes if n.startswith("Crankset")]:
    o = bpy.data.objects[n]; print("braço", n, "origem", r(o.matrix_world.translation - O))
for n in [n for n in nomes if "Wheel" in n or n.startswith("Hear")]:
    o = bpy.data.objects[n]; print("roda/cubo", n, "centro", r(cen(n)), "origem", r(o.matrix_world.translation - O))
s = vs([n for n in nomes if n.startswith("Seat")][0]); top = max(p.z for p in s); t = [p for p in s if p.z > top - 0.015]
print("selim topo", r(sum(t, Vector()) / len(t)), "y de", round(min(p.y for p in s), 3), "a", round(max(p.y for p in s), 3))
fr = []
for n in nomes:
    if n.startswith(("Frameset", "Seat", "Forks", "Stem", "Bars", "Iron", "Silver")): fr += [(n, p) for p in vs(n) if abs(p.x) < 0.07]
for y0 in [x / 100 for x in range(-60, 45, 5)]:
    cc = [(n, p.z) for n, p in fr if y0 - 0.025 <= p.y < y0 + 0.025]
    if cc: n, z = max(cc, key=lambda t: t[1]); print(f"quadro y {y0:+.2f}: topo {z:.3f} ({n})")
