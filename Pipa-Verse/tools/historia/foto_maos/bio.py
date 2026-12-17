import bpy, sys
sys.path.insert(0, "D:/Pipa Verse/Pipa-Verse/tools/animacao")
import importlib, biomecanica; importlib.reload(biomecanica)
arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
ad = arm.animation_data; acao = ad.action; ad.action = None
for pb in arm.pose.bones: pb.matrix_basis.identity()
bpy.context.view_layer.update()
bio = biomecanica.Biomecanica(arm)
ad.action = acao
pior, fora = bio.conferir_acao("segurar_foto", passo=3)
print(biomecanica.Biomecanica.resumo(pior, fora))
print({k: v for k, v in pior.items() if k.startswith("Right")})
