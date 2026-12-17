import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
s = bpy.data.objects['Sol']; s.data.use_shadow = False
foto.ver('f6_bolso_semsombra', ['Corpo_M', 'Policial'], 'frente', perto=((1.2 + 0.07, -0.08, 1.00), 0.22))
s.data.use_shadow = True
s.data.shadow_soft_size = 0.0
try: s.data.shadow_jitter = True
except Exception: pass
bpy.context.scene.eevee.shadow_resolution_scale = 1.0 if hasattr(bpy.context.scene.eevee, 'shadow_resolution_scale') else None
foto.ver('f6_bolso_sombra', ['Corpo_M', 'Policial'], 'frente', perto=((1.2 + 0.07, -0.08, 1.00), 0.22))
