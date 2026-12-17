exec(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/fotos_lib.py", encoding="utf-8").read())
FASES = [0, 3, 6, 9, 12, 14, 20, 26, 29, 32, 35, 38]; ZOOM = [1, 3, 26, 30, 32, 35, 39]
n = 0
if globals().get("ANTES", True): n += len(fotos("xl_remar_APROVADA", "xl_remar_APROVADA_skate", FASES, "antes_remar", zoom=ZOOM))
n += len(fotos("xl_remar_v2", "xl_remar_v2_skate", FASES, "depois_remar", zoom=ZOOM))
bpy.context.scene.frame_set(0); print(n, "fotos")
