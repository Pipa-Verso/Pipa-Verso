import bpy
for o in bpy.data.objects:
    if o.name.startswith("Vila_") and o.instance_type == 'COLLECTION': o.hide_viewport = True
# a GPU trava (nvlddmkm 153 / LiveKernelEvent 141, 05/10 19h58-20h49) ao desenhar a cidade inteira: abre com floresta e bairros
# OCULTOS SO NA TELA (olho da colecao); salvar_lago.py mostra, salva e oculta de novo no mesmo passo.
PESADAS = ("Arvores_morro", "Bairro_Praca", "Bairro_Parque", "Bairro_Arena", "Bairro_LajeNova", "Bairro_Centro", "Ruas_ligacao")
def _ocultar(lc):
    if lc.collection.name in PESADAS: lc.hide_viewport = True
    for c in lc.children: _ocultar(c)
_ocultar(bpy.context.view_layer.layer_collection)
def _solido():                     # abre sempre em SOLIDO: EEVEE no viewport + troca de malha = crash (05/10)
    for w in bpy.context.window_manager.windows:
        for a in w.screen.areas:
            if a.type == 'VIEW_3D':
                for s_ in a.spaces:
                    if s_.type == 'VIEW_3D': s_.shading.type = 'SOLID'
bpy.app.timers.register(_solido, first_interval=0.1)
exec(compile(open("D:/Pipa Verse/Pipa-Verse/tools/uniao/fila_uniao.py", encoding="utf-8").read(), "fila_uniao.py", "exec"))
