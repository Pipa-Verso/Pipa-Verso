# Primeiro comando: arquivo novo vazio só com as duas galinhas (modelo e rig de referência), salvo em Animacoes/Blender/galinha.blend
import bpy, os
RAIZ = r"D:\Pipa Verse\Pipa-Verse"
G = os.path.join(RAIZ, "Elementos Cenario", "Galinha")
for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
def importar(arq, colecao):
    antes = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=os.path.join(G, arq))
    novos = [o for o in bpy.data.objects if o not in antes]
    col = bpy.data.collections.new(colecao); bpy.context.scene.collection.children.link(col)
    for o in novos:
        for c in list(o.users_collection): c.objects.unlink(o)
        col.objects.link(o)
    return novos
m = importar("galinha.glb", "Galinha_modelo")
r = importar("Rig referencia.glb", "Galinha_rig_ref")
for nome, lst in (("modelo", m), ("rig", r)):
    print(nome, len(lst), "objetos:", ", ".join(f"{o.name}[{o.type}]" for o in lst))
print("acoes:", [a.name for a in bpy.data.actions])
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(RAIZ, "Animacoes", "Blender", "galinha.blend"))
