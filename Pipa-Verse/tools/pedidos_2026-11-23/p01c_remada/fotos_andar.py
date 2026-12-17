# P01c: fotos do andar no skate (antes × depois, avatar calçado): corpo inteiro, pés no shape e mãos × tronco.
exec(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/fotos_lib.py", encoding="utf-8").read())
n = 0; import json
QM = json.load(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/q_mao.json"))
for suf, pre in (("_APROVADA", "antes"), ("_v2", "depois")):
    n += len(fotos("xl_andar" + suf, "xl_andar" + suf + "_skate", [0, 75, 150, 225, 299], pre + "_andar", zoom=[0, 100, 200], zdist=1.15))
    n += len(fotos("xl_andar" + suf, "xl_andar" + suf + "_skate", [], pre + "_andar_maos", zoom=QM, zc=("Hips", "LeftHand", "RightHand"), zdist=1.5, zooms=("zfrente", "zlado", "zladoE", "ztras")))
bpy.context.scene.frame_set(0); print(n, "fotos")
