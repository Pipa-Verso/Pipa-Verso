# t02 rodada6-parado — exporta parado/montar BMX corrigidas (tênis no chão) com o MESMO exportador das aprovadas (Animacoes/CMU/exportar_pose_json.py,
# recuperado do git 77bf09ba4 → exportar_pose_json_original.py) + dedos, igual a exportar_bmx_unity.py / exportar_bunny_unity.py /
# _travar_sprint.py. Primeiro reexporta as _APROVADA para uma pasta de teste e compara com as de Resources (prova de que o exportador
# e o esqueleto são os mesmos); depois grava as _TENIS1311 em rodada6_parado/unity/ com o nome do arquivo do Unity.
import bpy, sys, json
D = r"D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t02_manobras_bike1/rodada6_parado/"
SRC = r"D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t02_manobras_bike1/rodada5_pose/"
RES = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/"
src = open(SRC + "exportar_pose_json_original.py", encoding="utf-8").read()
DEDOS = [f"{l}Hand{d}{k}" for l in ("Left", "Right") for d in ("Thumb", "Index", "Middle", "Ring", "Pinky") for k in (1, 2, 3)]
a = '"RightUpLeg", "RightLeg", "RightFoot", "RightToeBase"]'
assert src.count(a) == 1
src = src.replace(a, a + ' + ' + repr(DEDOS))
G = bpy.data.objects["Genies"]; antes = G.animation_data.action
PARES = [("pose_parado_bmx", "parado_bmx_APROVADA", "parado_bmx_TENIS1311"),
         ("pose_montar_bmx", "montar_bmx_APROVADA", "montar_bmx_TENIS1311")]
import os; os.makedirs(D + "unity/teste_aprovada", exist_ok=True)
out = {}
for arq, aprov, nova in PARES:
    sys.argv = ["blender", "--", D + "unity/teste_aprovada/" + arq + ".json", aprov]
    exec(compile(src, "exportar_pose_json.py", "exec"), {"__name__": "__main__"})
    t = json.load(open(D + "unity/teste_aprovada/" + arq + ".json")); r = json.load(open(RES + arq + ".json", encoding="utf-8"))
    dif = max(abs(x - y) for x, y in zip(t["rot"] + t["quadril"], r["rot"] + r["quadril"])) if len(t["rot"]) == len(r["rot"]) else -1
    sys.argv = ["blender", "--", D + "unity/" + arq + ".json", nova]
    exec(compile(src, "exportar_pose_json.py", "exec"), {"__name__": "__main__"})
    n = json.load(open(D + "unity/" + arq + ".json"))
    out[arq] = {"reexport_aprovada_x_Resources_maxdif": round(dif, 6), "mesmos_ossos": t["ossos"] == r["ossos"] == n["ossos"],
                "quadros": (r["quadros"], n["quadros"]), "quadril_y_antes_depois": (r["quadril"][1], n["quadril"][1])}
G.animation_data.action = antes
