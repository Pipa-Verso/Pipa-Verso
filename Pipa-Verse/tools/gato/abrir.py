# Arquivo novo só com o gato (Elementos Cenario/Gatos/Gato 1.glb), salvo em Animacoes/Blender/gato.blend
import bpy, os
RAIZ = r"D:\Pipa Verse\Pipa-Verse"
for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
antes = set(bpy.data.objects)
bpy.ops.import_scene.gltf(filepath=os.path.join(RAIZ, "Elementos Cenario", "Gatos", "Gato 1.glb"))
novos = [o for o in bpy.data.objects if o not in antes]
col = bpy.data.collections.new("Gato_modelo"); bpy.context.scene.collection.children.link(col)
for o in novos:
    for c in list(o.users_collection): c.objects.unlink(o)
    col.objects.link(o)
print(", ".join(f"{o.name}[{o.type}]" for o in novos))
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(RAIZ, "Animacoes", "Blender", "gato.blend"))
