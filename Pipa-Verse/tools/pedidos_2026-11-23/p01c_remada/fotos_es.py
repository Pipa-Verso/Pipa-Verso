exec(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/fotos_lib.py", encoding="utf-8").read())
n = 0
for suf, pre in (("_APROVADA", "antes"), ("_v2", "depois")):
    n += len(fotos("xl_remar_entra" + suf, "xl_remar_entra" + suf + "_skate", [0, 2, 4, 6, 9, 11, 13], pre + "_entra", zoom=[3, 4, 5, 7, 9, 13], zc=("LeftLeg", "RightFoot", "LeftFoot"), zdist=1.3))
    n += len(fotos("xl_remar_sai" + suf, "xl_remar_sai" + suf + "_skate", [0, 2, 5, 10, 15, 20], pre + "_sai", zoom=[0, 1, 2], zc=("LeftLeg", "RightLeg", "LeftFoot"), zdist=1.3))
    # juntas: quadril e joelhos nos quadros que mais mudaram na remada
    n += len(fotos("xl_remar" + suf, "xl_remar" + suf + "_skate", [], pre + "_remar_juntas", zoom=[6, 26, 33, 35, 38], zc=("Hips", "RightLeg", "LeftLeg"), zdist=1.9, zooms=("zfrente", "zlado", "ztras")))
bpy.context.scene.frame_set(0); print(n, "fotos")
