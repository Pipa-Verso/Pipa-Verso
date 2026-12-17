import bpy
from mathutils import Vector
src = open('D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/pipa/modelos_ref/ver.py', encoding='utf-8').read()
src = src.replace('FOTOS = "D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/pipa/modelos_ref/fotos"', 'FOTOS = "D:/Pipa Verse/Pipa-Verse/tools/pipas_3varetas/1B/fotos/quadradas"')
src = src.split("for n in FOTOS_PEDIDAS")[0]
g = {"__name__": "__fila__", "bpy": bpy}
exec(compile(src, 'ver.py', 'exec'), g)
N = ['Raia_estrela_laranja','Raia_raios_rosa','Raia_faixas_azul','Raia_chevron','Raia_cruz_azul','Raia_estrela_roxa','Plastico_rosa_preto','Plastico_azul','Plastico_amarelo_preto','Plastico_verde_preto','Plastico_rosa','Plastico_amarelo','Plastico_laranja','Plastico_preto_laranja','Plastico_azul_escuro','Plastico_azul_laranja']
todas = [o for o in bpy.data.objects if o.name.startswith("Pipa_") and o.parent is None]
def so(o):
    for x in todas:
        v = (x == o)
        for c in [x] + list(x.children_recursive): c.hide_set(not v)
for n in N:
    o = bpy.data.objects["Pipa_" + n]
    so(o)
    lo, hi = Vector((1e9,)*3), Vector((-1e9,)*3)
    for c in [o] + list(o.children_recursive):
        if c.type != 'MESH' or 'rabiola' in c.name or 'cabresto' in c.name: continue
        for v in c.bound_box:
            p = c.matrix_world @ Vector(v); lo = Vector(map(min, lo, p)); hi = Vector(map(max, hi, p))
    cen = (lo + hi) / 2; tam = max(hi.x - lo.x, (hi.z - lo.z) * 1.6)
    g["foto"](n, None, cen + Vector((0, -tam * 1.25 * 50 / 24, 0)), cen, 50)
    g["foto"](n + "_costas", None, cen + Vector((0.15 * tam, tam * 1.25 * 50 / 24, 0.1 * tam)), cen, 50)

for x in todas:
    for c in [x] + list(x.children_recursive): c.hide_set(False)
