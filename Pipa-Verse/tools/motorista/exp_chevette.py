import bpy, sys, os, shutil
src = open(r"D:/Pipa Verse/Pipa-Verse/Animacoes/CMU/exportar_pose_json.py", encoding="utf-8").read()
DEDOS = [f"{l}Hand{d}{k}" for l in ("Left", "Right") for d in ("Thumb", "Index", "Middle", "Ring", "Pinky") for k in (1, 2, 3)]
a = '"RightUpLeg", "RightLeg", "RightFoot", "RightToeBase"]'
src = src.replace(a, a + ' + ' + repr(DEDOS))
R = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/Motorista/"
os.makedirs(R, exist_ok=True)
G = bpy.data.objects["Genies"]; trilhas = [t for t in G.animation_data.nla_tracks]
for t in trilhas: t.mute = True
for c in ("dirigir", "frear", "pe_acel_freio", "marcha_1_2", "marcha_2_3", "marcha_3_4"):
    nome = f"{c}_chevette"
    sys.argv = ["blender", "--", R + f"pose_{nome}.json", nome + "_APROVADA"]
    exec(compile(src, "exportar_pose_json.py", "exec"), {"__name__": "__main__"})
    shutil.copy(rf"D:\Pipa Verse\Pipa-Verse\tools\motorista\pecas_{nome}.json", R + f"pecas_{nome}.json")
G.animation_data.action = None
for t in trilhas: t.mute = False
