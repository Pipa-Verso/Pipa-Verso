# Monta Lago_Reelo.blend: traz (append) do Reelo_City.blend so o terreno e o lago, nas mesmas coordenadas. Nao mexe na uniao.
import bpy, os
U = r"D:\Pipa Verse\Pipa-Verse\cenarios\Mapa Relo City\Reelo_City.blend"
SAIDA = r"D:\Pipa Verse\Pipa-Verse\cenarios\Mapa Relo City\Lago\Lago_Reelo.blend"
NOMES = ["Chao_grama_cidade", "Chao_lago", "Chao_lago_margem", "Lago_agua", "Riacho_agua", "Pedras_lago"]
for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
with bpy.data.libraries.load(U, link=False) as (src, dst):
    dst.objects = [n for n in src.objects if n in NOMES]
cols = {"Terreno": ["Chao_grama_cidade", "Chao_lago", "Chao_lago_margem"], "Lago": ["Lago_agua", "Riacho_agua", "Pedras_lago"]}
for cn, obs in cols.items():
    c = bpy.data.collections.new(cn); bpy.context.scene.collection.children.link(c)
    for o in dst.objects:
        if o and o.name in obs: c.objects.link(o)
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            for s_ in a.spaces:
                if s_.type == 'VIEW_3D': s_.shading.type = 'SOLID'; s_.clip_end = 5000
os.makedirs(os.path.dirname(SAIDA), exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=SAIDA)
print("objetos:", [(o.name, len(o.data.polygons)) for o in bpy.data.objects], "salvo", SAIDA)
