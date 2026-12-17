# t02 rodada5-pose — exporta as poses corrigidas (pé×pedal) com o MESMO exportador das aprovadas (Animacoes/CMU/exportar_pose_json.py,
# recuperado do git 77bf09ba4 → exportar_pose_json_original.py) + dedos, igual a exportar_bmx_unity.py / exportar_bunny_unity.py /
# _travar_sprint.py. Primeiro reexporta as _APROVADA para uma pasta de teste e compara com as de Resources (prova de que o exportador
# e o esqueleto são os mesmos); depois grava as _PEDAL1311 em rodada5_pose/unity/ com o nome do arquivo do Unity.
import bpy, sys, json
D = r"D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t02_manobras_bike1/rodada5_pose/"
RES = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/"
src = open(D + "exportar_pose_json_original.py", encoding="utf-8").read()
DEDOS = [f"{l}Hand{d}{k}" for l in ("Left", "Right") for d in ("Thumb", "Index", "Middle", "Ring", "Pinky") for k in (1, 2, 3)]
a = '"RightUpLeg", "RightLeg", "RightFoot", "RightToeBase"]'
assert src.count(a) == 1
src = src.replace(a, a + ' + ' + repr(DEDOS))
G = bpy.data.objects["Genies"]; antes = G.animation_data.action
PARES = [("pose_pedalar_bmx", "pedalar_bmx_APROVADA", "pedalar_bmx_PEDAL1311"),
         ("pose_pedalar_bmx_sprint", "pedalar_bmx_sprint_APROVADA", "pedalar_bmx_sprint_PEDAL1311"),
         ("pose_bmx_bunnyhop", "bmx_bunnyhop_APROVADA", "bmx_bunnyhop_PEDAL1311")]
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
