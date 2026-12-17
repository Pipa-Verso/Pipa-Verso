import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
foto.hdri()
foto.ver('q4_vitrine', ['Vitrine_Jotaz'], 'frente', perto=((2.75, 0, 0.85), 6.6))
foto.ver('q4_vitrine_costas', ['Vitrine_Jotaz'], 'costas', perto=((2.75, 0, 0.85), 6.6))
for c in bpy.data.collections:
    lc = bpy.context.view_layer.layer_collection.children.get(c.name)
    if lc: lc.hide_viewport = c.name not in ('Vitrine_Jotaz', 'Foto')
