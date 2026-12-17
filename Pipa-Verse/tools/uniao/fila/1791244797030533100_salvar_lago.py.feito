import bpy
# mostra o que abrir_sem_vila.py ocultou so na tela, salva e oculta de novo (sem redesenhar no meio: a GPU trava ao desenhar tudo)
PESADAS = ("Arvores_morro", "Bairro_Praca", "Bairro_Parque", "Bairro_Arena", "Bairro_LajeNova", "Bairro_Centro", "Ruas_ligacao")
def anda(lc, v):
    if lc.collection.name in PESADAS: lc.hide_viewport = v
    for c in lc.children: anda(c, v)
anda(bpy.context.view_layer.layer_collection, False)
bpy.context.preferences.filepaths.file_preview_type = 'NONE'; bpy.ops.wm.save_mainfile()
anda(bpy.context.view_layer.layer_collection, True)
print("salvo", bpy.data.filepath)
