import bpy
B = r"D:\Pipa Verse\Pipa-Verse\Animacoes\Blender\carros_animados_aprovado_onibus_caio_2026-10-06.blend"
with bpy.data.libraries.load(B) as (src, dst): nomes = list(src.objects)
import subprocess
atual = {o.name: (o.parent.name if o.parent else None, tuple(round(x, 4) for x in o.matrix_world.translation)) for c in ("Fusca", "Chevette", "Kia") for o in bpy.data.collections[c].all_objects}
print("objetos atuais", len(atual), "no backup", len([n for n in nomes if n.split("_")[0] in ("Fusca", "Chevette", "Kia")]))
bpy.app.driver_namespace["atual_carros"] = atual
for n, (p, t) in atual.items():
    if "LOD" in n: print(n, p, t)
