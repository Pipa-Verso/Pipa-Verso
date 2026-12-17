import bpy
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\animacao\biomecanica.py", encoding="utf-8").read())
G = bpy.data.objects["Genies"]; G.animation_data.action = None
for pb in G.pose.bones: pb.matrix_basis.identity()
bpy.context.view_layer.update()
bio = Biomecanica(G)
for a in ("bmx_pulo_rampa", "bmx_aterrissagem", "bmx_subir_meio_fio", "bmx_descer_meio_fio"):
    if bpy.data.actions.get(a) is None: print(a, "AINDA NÃO EXISTE"); continue
    pior, fora = bio.conferir_acao(a, passo=1); print(a, "→", Biomecanica.resumo(pior, fora))
G.animation_data.action = None
