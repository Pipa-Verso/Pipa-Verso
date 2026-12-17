# P01c: mede o andar no skate aprovado e o v2 em todos os quadros (avatar calçado).
exec(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/medir_lib.py", encoding="utf-8").read())
import json
PA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/medidas/"
for tag, suf in (("antes", "_APROVADA"), ("depois", "_v2")):
    if ("xl_andar" + suf) not in bpy.data.actions: print("sem", suf); continue
    sk = "xl_andar" + suf + "_skate"
    med = medir_acao("xl_andar" + suf, sk); json.dump(med, open(PA + f"{tag}_xl_andar.json", "w"), default=str)
    print("=====", "xl_andar" + suf, len(med), "q"); tabela(med[::10]); print("TREMOR", tremor(med)[:6])
    a, b = med[0]['pos'], med[-1]['pos']; print("laço: maior diferença primeiro×último (mm)", round(max((Vector(a[o]) - Vector(b[o])).length for o in a) * 1000, 2))
