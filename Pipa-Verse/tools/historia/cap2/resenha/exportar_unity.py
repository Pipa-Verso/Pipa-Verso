# 18/10/2026: exporta o lanche da resenha e o cartaz APROVADOS (Resenha_Laje_APROVADO_2026-10-18.blend) para o Unity,
# modificadores aplicados. Origens: lanche = centro da base do engradado; cartaz = meio da borda de baixo, no plano do muro.
import bpy, os
DEST = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Cenario\Cap2"
os.makedirs(DEST, exist_ok=True)
fora = lambda o: o.name.startswith("_") or o.type != "MESH"
for o in bpy.data.objects: o.hide_set(fora(o))
def exportar(nome, col, desloc):
    bpy.ops.object.select_all(action="DESELECT")
    sel = [o for o in bpy.data.collections[col].all_objects if not fora(o)]
    raizes = [o for o in sel if o.parent is None or fora(o.parent)]
    for o in raizes: o.location -= desloc
    for o in sel: o.select_set(True)
    bpy.context.view_layer.objects.active = sel[0]
    c = os.path.join(DEST, nome + ".glb")
    bpy.ops.export_scene.gltf(filepath=c, use_selection=True, use_visible=True, export_apply=True, export_format="GLB",
                              export_yup=True, export_image_format="AUTO", export_lights=False, export_cameras=False)
    for o in raizes: o.location += desloc
    print(nome, len(sel), "objetos ->", c, round(os.path.getsize(c) / 1e6, 2), "MB")
from mathutils import Vector
exportar("Resenha_Lanche", "Resenha_Laje", Vector((0, 0, 0)))
exportar("Cartaz_Campeonato", "Cartaz_Campeonato", Vector((2.0, 0.0, 1.0)))
bpy.ops.object.select_all(action="DESELECT")
for o in bpy.data.objects: o.hide_set(False)
for n in ("_furos", "_alcas"):
    for o in bpy.data.objects:
        if o.name.startswith(n): o.hide_set(True)
