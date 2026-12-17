# devolve a carroceria original do Kia (do backup) e reduz com mais cuidado: só malhas grandes, até 50%,
# e sem colapsar arestas de contorno/costura de UV (Decimate com delimitação por UV e borda)
import bpy
BK = r"D:\Pipa Verse\Pipa-Verse\Animacoes\Blender\carros_animados_antes_decimar.blend"
corpo = [o for o in bpy.data.collections["Kia"].all_objects if o.type == 'MESH' and "_Roda_" not in o.name]
nomes_malha = {o.name: o.data.name for o in corpo}
with bpy.data.libraries.load(BK, link=False) as (src, dst):
    dst.meshes = [m for m in src.meshes if m in set(nomes_malha.values())]
orig = {m.name.rsplit(".", 1)[0] if m.name.rsplit(".", 1)[-1].isdigit() and m.name not in nomes_malha.values() else m.name: m for m in dst.meshes if m}
def tri(me): return sum(len(p.vertices) - 2 for p in me.polygons)
troc = 0
for o in corpo:
    novo = next((m for m in dst.meshes if m and (m.name == o.data.name + ".001" or m.name.rsplit(".", 1)[0] == o.data.name)), None)
    if novo is None: continue
    velho = o.data; mats = list(velho.materials); o.data = novo
    novo.materials.clear()
    for m in mats: novo.materials.append(m)
    if velho.users == 0: bpy.data.meshes.remove(velho)
    troc += 1
print("restauradas", troc, "malhas; total corpo:", sum(tri(o.data) for o in corpo))
bpy.ops.wm.save_mainfile()
