import bpy, sys, shutil
src = open(r"D:/Pipa Verse/Pipa-Verse/Animacoes/CMU/exportar_pose_json.py", encoding="utf-8").read()
DEDOS = [f"{l}Hand{d}{k}" for l in ("Left", "Right") for d in ("Thumb", "Index", "Middle", "Ring", "Pinky") for k in (1, 2, 3)]
a = '"RightUpLeg", "RightLeg", "RightFoot", "RightToeBase"]'
assert src.count(a) == 1
src = src.replace(a, a + ' + ' + repr(DEDOS))
R = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/"
sys.argv = ["blender", "--", R + "pose_parado_bike.json", "parado_bike_APROVADA"]
exec(compile(src, "exportar_pose_json.py", "exec"), {"__name__": "__main__"})
bpy.data.objects["Genies"].animation_data.action = bpy.data.actions["pedalar_APROVADA"]
bpy.context.scene.frame_start = 0; bpy.context.scene.frame_end = 35; bpy.context.scene.frame_set(0)
bpy.ops.wm.save_mainfile()
shutil.copy(bpy.data.filepath, bpy.data.filepath.replace(".blend", "_parado_aprovada_2026-10-05.blend"))
print("salvo com a bike no modo pedalar")
