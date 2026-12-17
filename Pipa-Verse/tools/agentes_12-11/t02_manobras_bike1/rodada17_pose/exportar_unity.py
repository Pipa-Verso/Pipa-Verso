# t02 rodada17-pose — exporta montar/parado BMX (_TENIS1611) com o MESMO exportador das aprovadas (rodada5_pose/
# exportar_pose_json_original.py + dedos, igual a rodada6_parado/exportar_unity.py). Antes, reexporta as _TENIS1311 e compara com
# rodada6_parado/unity/ (prova de que exportador e esqueleto são os mesmos). Saída: rodada17_pose/unity/pose_*.json
import bpy, sys, json, os
D = r"D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t02_manobras_bike1/rodada17_pose/"
SRC = r"D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t02_manobras_bike1/rodada5_pose/"
R6 = r"D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t02_manobras_bike1/rodada6_parado/unity/"
src = open(SRC + "exportar_pose_json_original.py", encoding="utf-8").read()
DEDOS = [f"{l}Hand{d}{k}" for l in ("Left", "Right") for d in ("Thumb", "Index", "Middle", "Ring", "Pinky") for k in (1, 2, 3)]
a = '"RightUpLeg", "RightLeg", "RightFoot", "RightToeBase"]'
assert src.count(a) == 1
src = src.replace(a, a + ' + ' + repr(DEDOS))
G = bpy.data.objects["Genies"]; antes = G.animation_data.action
PARES = [("pose_parado_bmx", "parado_bmx_TENIS1311", "parado_bmx_TENIS1611"),
         ("pose_montar_bmx", "montar_bmx_TENIS1311", "montar_bmx_TENIS1611")]
os.makedirs(D + "unity/teste_1311", exist_ok=True)
saida_export = {}
for arq, velha, nova in PARES:
    sys.argv = ["blender", "--", D + "unity/teste_1311/" + arq + ".json", velha]
    exec(compile(src, "exportar_pose_json.py", "exec"), {"__name__": "__main__"})
    t = json.load(open(D + "unity/teste_1311/" + arq + ".json")); r = json.load(open(R6 + arq + ".json", encoding="utf-8"))
    dif = max(abs(x - y) for x, y in zip(t["rot"] + t["quadril"], r["rot"] + r["quadril"])) if len(t["rot"]) == len(r["rot"]) else -1
    sys.argv = ["blender", "--", D + "unity/" + arq + ".json", nova]
    exec(compile(src, "exportar_pose_json.py", "exec"), {"__name__": "__main__"})
    n = json.load(open(D + "unity/" + arq + ".json"))
    dn = max(abs(x - y) for x, y in zip(n["rot"] + n["quadril"], r["rot"] + r["quadril"]))
    saida_export[arq] = {"reexport_1311_x_rodada6_maxdif": round(dif, 6), "nova_x_rodada6_maxdif": round(dn, 4),
                         "mesmos_ossos": t["ossos"] == r["ossos"] == n["ossos"], "quadros": (r["quadros"], n["quadros"])}
G.animation_data.action = antes
