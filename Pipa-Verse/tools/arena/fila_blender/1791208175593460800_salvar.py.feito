# Esconde a biblioteca de assets reaproveitados (fica no arquivo, fora da vista) e salva o .blend (sem fotos neste passo).
import bpy
lc = bpy.context.view_layer.layer_collection.children.get("_Biblioteca")
if lc: lc.hide_viewport = True
bpy.ops.wm.save_mainfile()
print("salvo", bpy.data.filepath)
