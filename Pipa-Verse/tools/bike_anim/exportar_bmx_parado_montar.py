# Exporta para o Unity (ordem do Eduardo: "Sim", 06/10): parado_bmx_APROVADA e montar_bmx_APROVADA, com dedos. Não muda ações.
import bpy, sys
UN = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/"
src = open(r"D:/Pipa Verse/Pipa-Verse/Animacoes/CMU/exportar_pose_json.py", encoding="utf-8").read()
DEDOS = [f"{l}Hand{d}{k}" for l in ("Left", "Right") for d in ("Thumb", "Index", "Middle", "Ring", "Pinky") for k in (1, 2, 3)]
a = '"RightUpLeg", "RightLeg", "RightFoot", "RightToeBase"]'
assert src.count(a) == 1
src = src.replace(a, a + ' + ' + repr(DEDOS))
G = bpy.data.objects["Genies"]; antes = G.animation_data.action
for arq, acao in (("pose_parado_bmx", "parado_bmx_APROVADA"), ("pose_montar_bmx", "montar_bmx_APROVADA")):
    sys.argv = ["blender", "--", UN + arq + ".json", acao]
    exec(compile(src, "exportar_pose_json.py", "exec"), {"__name__": "__main__"})
    print(arq, tuple(bpy.data.actions[acao].frame_range))
G.animation_data.action = antes
