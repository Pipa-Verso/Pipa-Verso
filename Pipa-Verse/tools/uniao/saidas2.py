import bpy, os, re
from mathutils import Vector
R = r"D:\Pipa Verse\Pipa-Verse\cenarios\Mapa Relo City"
for rel, pad in ((r"Parque Solto\Parque_Solto.blend", r"(?i)saida|Rua_anel|Calcada_externa|Piso_quart"), (r"Laje nova\Laje_Nova.blend", r"(?i)rua|asfalto|chao|rampa|calcada|escada_publica|nivel"),
                 (r"Arena Relo\Arena_Reelo.blend", r"(?i)entrada|portao|praca_ent|calcada_ext|rua_"), (r"Praça do vento\Praca_do_Vento.blend", r"(?i)asfalto|calcada|rota|cal[cç]ada_ext|contorno")):
    with bpy.data.libraries.load(os.path.join(R, rel), link=True) as (src, dst):
        dst.objects = [o for o in src.objects if re.search(pad, o)][:60]
    print("==", rel)
    for o in dst.objects:
        if not o: continue
        if o.type == 'MESH' and o.data:
            cs = [o.matrix_world @ Vector(b) for b in o.bound_box]
            print("   ", o.name[:34].ljust(34), "x", round(min(v.x for v in cs), 1), round(max(v.x for v in cs), 1), "y", round(min(v.y for v in cs), 1), round(max(v.y for v in cs), 1), "z", round(min(v.z for v in cs), 2), round(max(v.z for v in cs), 2))
        else: print("   ", o.name, o.type, tuple(round(v, 1) for v in o.matrix_world.translation))
    for l in list(bpy.data.libraries): bpy.data.batch_remove(ids=[l])
