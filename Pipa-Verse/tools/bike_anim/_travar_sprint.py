import bpy, sys, json, math
a = bpy.data.actions["pedalar_bmx_sprint"]; a.name = "pedalar_bmx_sprint_APROVADA"; a.use_fake_user = True
b = bpy.data.actions["bmx_balanco_sprint"]; b.name = "bmx_balanco_sprint_APROVADA"; b.use_fake_user = True
bpy.ops.wm.save_mainfile()
bpy.ops.wm.save_as_mainfile(filepath=r"D:\Pipa Verse\Pipa-Verse\Animacoes\Blender\bike_genies_sprint_aprovado_2026-10-08.blend", copy=True)
UN = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/"
src = open(r"D:/Pipa Verse/Pipa-Verse/Animacoes/CMU/exportar_pose_json.py", encoding="utf-8").read()
DEDOS = [f"{l}Hand{d}{k}" for l in ("Left", "Right") for d in ("Thumb", "Index", "Middle", "Ring", "Pinky") for k in (1, 2, 3)]
x = '"RightUpLeg", "RightLeg", "RightFoot", "RightToeBase"]'
src = src.replace(x, x + ' + ' + repr(DEDOS))
SAI = UN + "Resources/pose_pedalar_bmx_sprint.json"
sys.argv = ["blender", "--", SAI, a.name]
exec(compile(src, "exportar_pose_json.py", "exec"), {"__name__": "__main__"})
d = json.load(open(SAI, encoding="utf-8")); r = json.load(open(UN + "Resources/pose_pedalar_bmx.json", encoding="utf-8"))
print("sprint:", d["quadros"], len(d["ossos"]), "| em pé aprovada:", r["quadros"], len(r["ossos"]), "mesmos ossos:", d["ossos"] == r["ossos"])
