import bpy, sys
sys.path.insert(0, "D:/Pipa Verse/Pipa-Verse/tools/animacao")
import importlib, biomecanica; importlib.reload(biomecanica)
G = bpy.data.objects["Genies"]; ad = G.animation_data; ac = ad.action; ad.action = None
for pb in G.pose.bones: pb.matrix_basis.identity()
bpy.context.view_layer.update()
bio = biomecanica.Biomecanica(G); ad.action = ac
for n in ("segurar_bau", "segurar_bau_esc55"):
    pior, fora = bio.conferir_acao(n, passo=1)
    print(n, biomecanica.Biomecanica.resumo(pior, fora))
    print({k: v[0] for k, v in sorted(pior.items()) if k.startswith("Left") or "_" in k and not k.startswith("Right")})
ad.action = ac; bpy.context.scene.frame_set(0)
