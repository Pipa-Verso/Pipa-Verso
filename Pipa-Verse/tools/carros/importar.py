# Carros animados (05/10/2026): importa Fusca, Chevette, Kia Sportage e o ônibus Caio Apache, cada um na sua coleção,
# lado a lado, e salva em Animacoes/Blender/carros_animados.blend. Lista a estrutura de cada um (objetos, malhas, tamanho).
import bpy, os
from mathutils import Vector
P = r"D:\Pipa Verse\Pipa-Verse\Elementos Cenario\Carros"
CARROS = [("Fusca", "68_vw_beetle_bumblebee_skin_gmod.glb"), ("Chevette", "chevrolet_chevette_sl_76.glb"),
          ("Kia", "carro_kia_sportage_xnova360.glb"), ("Onibus", "caio_apache_vip_iv.glb")]
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
for c in list(bpy.data.collections): bpy.data.collections.remove(c)
bpy.ops.outliner.orphans_purge(do_recursive=True)
for i, (nome, arq) in enumerate(CARROS):
    antes = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=os.path.join(P, arq))
    novos = [o for o in bpy.data.objects if o not in antes]
    col = bpy.data.collections.new(nome); bpy.context.scene.collection.children.link(col)
    for o in novos:
        for c in list(o.users_collection): c.objects.unlink(o)
        col.objects.link(o)
    bpy.context.view_layer.update()
    ms = [o for o in novos if o.type == 'MESH']
    cs = [o.matrix_world @ Vector(c) for o in ms for c in o.bound_box]
    mn = Vector([min(c[k] for c in cs) for k in range(3)]); mx = Vector([max(c[k] for c in cs) for k in range(3)])
    print(f"== {nome}: {len(novos)} objetos, {len(ms)} malhas, tamanho {tuple(round(v, 2) for v in mx - mn)}, min {tuple(round(v, 2) for v in mn)}")
    for o in sorted(ms, key=lambda o: -len(o.data.polygons))[:40]:
        oc = [o.matrix_world @ Vector(c) for c in o.bound_box]
        a = Vector([min(c[k] for c in oc) for k in range(3)]); b = Vector([max(c[k] for c in oc) for k in range(3)])
        print(f"   {o.name[:40]:40s} faces {len(o.data.polygons):7d} centro {tuple(round(v, 2) for v in (a + b) / 2)} tam {tuple(round(v, 2) for v in b - a)} mats {[m.name for m in o.data.materials][:3]}")
bpy.ops.wm.save_as_mainfile(filepath=r"D:\Pipa Verse\Pipa-Verse\Animacoes\Blender\carros_animados.blend")
