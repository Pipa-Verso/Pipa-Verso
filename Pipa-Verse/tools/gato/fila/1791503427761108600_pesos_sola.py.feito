# Sola rígida: vértices das patas abaixo de 1,2 cm = 100% no osso dos dedos; transição até 2 cm (para a canela/metacarpo girar sem arrastar a sola).
import bpy
g = bpy.data.objects["Gato"]
def ss(a, b, x): x = max(0, min(1, (x - a) / (b - a))); return x * x * (3 - 2 * x)
n = 0
for v in g.data.vertices:
    if v.co.z > 0.02 or not v.groups: continue
    dom = g.vertex_groups[max(v.groups, key=lambda e: e.weight).group].name
    alvo = None
    for pre, dedo in (("dedosf", "dedosf"), ("mao", "dedosf"), ("dedost", "dedost"), ("canela", "dedost")):
        if dom.startswith(pre): alvo = dedo + dom[dom.index("."):]; break
    if not alvo: continue
    w = 1 - ss(0.012, 0.020, v.co.z)
    for x in v.groups: x.weight *= (1 - w)
    g.vertex_groups[alvo].add([v.index], w + (next((x.weight for x in v.groups if g.vertex_groups[x.group].name == alvo), 0)), 'REPLACE'); n += 1
print("vértices de sola ajustados", n)
bpy.ops.wm.save_mainfile()
