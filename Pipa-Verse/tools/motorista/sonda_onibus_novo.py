import bpy
from mathutils import Vector
G = bpy.data.objects["Genies"]; O = G.matrix_world.translation.copy(); O.z = 0
col = bpy.data.collections["Mot_Onibus"]
def caixa(o, filtro=None):
    M = o.matrix_world; ps = [M @ v.co - O for v in o.data.vertices]
    if filtro: ps = [p for p in ps if filtro(p)]
    if not ps: return None
    a = Vector([min(p[k] for p in ps) for k in range(3)]); b = Vector([max(p[k] for p in ps) for k in range(3)])
    return tuple(round(x, 3) for x in a), tuple(round(x, 3) for x in b), len(ps)
for n in ("Volante_Mercedes_0", "pedais-acelerador_0", "pedais-freio_0", "pedais-embreagem_0", "cambio_0", "base-suporte_0", "base-suporte-clicavel_0", "piso-1_0", "base-painel_0", "painel-base_0"):
    print(n, caixa(bpy.data.objects[n]))
# banco do motorista: parte da poltrona na frente-esquerda (motorista: x>0.3, y<-3)
print("poltrona (motorista)", caixa(bpy.data.objects["poltrona_0"], lambda p: p.x > 0.3 and p.y < -2.8))
print("poltrona tudo", caixa(bpy.data.objects["poltrona_0"]))
# piso sob o motorista
for n in ("piso_0", "interior_0", "base-painel_0"):
    print(n, "sob motorista", caixa(bpy.data.objects[n], lambda p: 0.4 < p.x < 1.2 and -4.6 < p.y < -3.0))
