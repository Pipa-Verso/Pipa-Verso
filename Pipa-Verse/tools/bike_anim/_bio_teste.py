import bpy
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\animacao\biomecanica.py", encoding="utf-8").read())
G = bpy.data.objects["Genies"]; antes = G.animation_data.action; G.animation_data.action = None
for pb in G.pose.bones: pb.matrix_basis.identity()
bpy.context.view_layer.update()
bio = Biomecanica(G)
for n in ("bmx_bunnyhop_APROVADA", "pedalar_bmx_sprint_APROVADA", "montar_bmx_APROVADA"):
    pior, fora = bio.conferir_acao(n, passo=2)
    print(n, "|", Biomecanica.resumo(pior, fora))
    print("   pior:", {k: v for k, v in pior.items() if abs(v[0]) > 25})
G.animation_data.action = antes
