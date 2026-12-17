exec(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/fotos_lib.py", encoding="utf-8").read())
n = 0
for suf, pre in (("_APROVADA", "antes"), ("_v2", "depois")):
    n += len(fotos("xl_remar_sai" + suf, "xl_remar_sai" + suf + "_skate", [], pre + "_sai_pes", zoom=[5, 12, 13, 16, 18, 20], zdist=1.15))
bpy.context.scene.frame_set(0); print(n, "fotos")
