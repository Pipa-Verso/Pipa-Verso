# Traz a BMX azul (com o repouso gravado de cada peça, selim pelo tubo) do bike_genies.blend para a cena do Digo novo,
# na origem, frente −Y (mesmo referencial das poses do jogador). Só para animar/conferir; o Unity usa as próprias BMX.
import bpy
from mathutils import Matrix
SRC = r"D:/Pipa Verse/Pipa-Verse/Animacoes/Blender/bike_genies.blend"
if "BMX_Azul" not in bpy.data.objects:
    with bpy.data.libraries.load(SRC, link=False) as (de, para):
        para.objects = [n for n in de.objects if n == "BMX_Azul"]
    raiz = para.objects[0]; bpy.context.scene.collection.objects.link(raiz)
    with bpy.data.libraries.load(SRC, link=False) as (de, para):
        para.objects = [n for n in de.objects]
    nomes = [o.name for o in para.objects if o and o.parent and o.parent.name == "BMX_Azul"]
    for o in para.objects:
        if o and o.name in nomes: bpy.context.scene.collection.objects.link(o)
    for o in list(bpy.data.objects):
        if o.users == 0 or (o.users_collection == () and o.name not in nomes and o.name != "BMX_Azul"):
            try: bpy.data.objects.remove(o)
            except Exception: pass
raiz = bpy.data.objects["BMX_Azul"]
if raiz.animation_data: raiz.animation_data_clear()
raiz.matrix_world = Matrix.Identity(4)
for o in raiz.children:
    if o.animation_data: o.animation_data_clear()
    o.matrix_world = Matrix([o["repouso"][i * 4:i * 4 + 4] for i in range(4)])
bpy.context.view_layer.update()
print("peças:", len(raiz.children), sorted(o.name for o in raiz.children)[:30])
