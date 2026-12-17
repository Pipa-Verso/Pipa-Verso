import sys
src = open(r"D:/Pipa Verse/Pipa-Verse/Animacoes/CMU/exportar_pose_json.py", encoding="utf-8").read()
DEDOS = [f"{l}Hand{d}{k}" for l in ("Left", "Right") for d in ("Thumb", "Index", "Middle", "Ring", "Pinky") for k in (1, 2, 3)]
a = '"RightUpLeg", "RightLeg", "RightFoot", "RightToeBase"]'
assert src.count(a) == 1
src = src.replace(a, '"RightUpLeg", "RightLeg", "RightFoot", "RightToeBase"] + ' + repr(DEDOS))
R = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/"
sys.argv = ["blender", "--", R + "pose_empinar_lados.json", "empinar_lados_APROVADA"]
exec(compile(src, "exportar_pose_json.py", "exec"), {"__name__": "__main__"})
