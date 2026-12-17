# Contornos (caixa no chão, em XY local do bairro) das casas da Praça (Casa_*) e prédios do Parque (Predio_*), lidos dos .blend
import bpy, json, re
from mathutils import Vector
out = {}
for bairro, arq, pad in [("Praça do Vento", r"D:\Pipa Verse\Pipa-Verse\cenarios\Mapa Relo City\Praça do vento\Praca_do_Vento.blend", r"^Casa_\d+"),
                         ("Parque Solto", r"D:\Pipa Verse\Pipa-Verse\cenarios\Mapa Relo City\Parque Solto\Parque_Solto.blend", r"^Predio_\d+")]:
    with bpy.data.libraries.load(arq, link=True) as (src, dst): dst.objects = [n for n in src.objects if re.match(pad, n)]
    caixas = {}
    for o in dst.objects:
        if o is None or o.type != 'MESH': continue
        base = re.match(pad, o.name).group(0)
        def mw(ob): return (mw(ob.parent) @ ob.matrix_parent_inverse @ ob.matrix_basis) if ob.parent else ob.matrix_basis
        cs = [mw(o) @ Vector(c) for c in o.bound_box]
        x0, x1, y0, y1 = min(c.x for c in cs), max(c.x for c in cs), min(c.y for c in cs), max(c.y for c in cs)
        if base in caixas: a = caixas[base]; caixas[base] = [min(a[0], x0), max(a[1], x1), min(a[2], y0), max(a[3], y1)]
        else: caixas[base] = [x0, x1, y0, y1]
    out[bairro] = caixas
    lib = dst.objects[0].library if dst.objects else None
    for o in list(dst.objects):
        if o: bpy.data.objects.remove(o)
    if lib: bpy.data.libraries.remove(lib)
    print(bairro, len(caixas), list(caixas.items())[:2])
for lib in list(bpy.data.libraries): bpy.data.libraries.remove(lib)
json.dump(out, open(r"D:\Pipa Verse\Pipa-Verse\tools\malha\predios_blend.json", "w", encoding="utf-8"), ensure_ascii=False)
