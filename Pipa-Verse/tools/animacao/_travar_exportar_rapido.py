import bpy, sys, json
a = bpy.data.actions["subir_escada_mao_rapido"]; a.name = "subir_escada_mao_rapido_APROVADA"; a.use_fake_user = True
bpy.data.objects["Genies"].animation_data.action = a
bpy.ops.wm.save_mainfile()
bpy.ops.wm.save_as_mainfile(filepath=r"D:\Pipa Verse\Pipa-Verse\Animacoes\Blender\varredor_genies_escada_mao_rapida_aprovada_2026-10-08.blend", copy=True)
SRC = r"D:/Pipa Verse/Pipa-Verse/Animacoes/CMU/exportar_pose_json.py"
src = open(SRC, encoding="utf-8").read()
DEDOS = [f"{l}Hand{d}{k}" for l in ("Left", "Right") for d in ("Thumb", "Index", "Middle", "Ring", "Pinky") for k in (1, 2, 3)]
x = '"RightUpLeg", "RightLeg", "RightFoot", "RightToeBase"]'
src = src.replace(x, x + ' + ' + repr(DEDOS))
SAI = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/pose_escada_mao_subir_rapido.json"
sys.argv = ["blender", "--", SAI, a.name]
exec(compile(src, "exportar_pose_json.py", "exec"), {"__name__": "__main__"})
d = json.load(open(SAI, encoding="utf-8")); r = json.load(open(SAI.replace("_rapido", ""), encoding="utf-8"))
print("rápido:", d["acao"], d["quadros"], len(d["ossos"]), "quadril q0", d["quadril"][:3], "| aprovada normal:", r["quadros"], len(r["ossos"]), "quadril q0", r["quadril"][:3], "mesmos ossos:", d["ossos"] == r["ossos"])
