import bpy, sys
from mathutils import Matrix, Vector
src = open(r"D:/Pipa Verse/Pipa-Verse/Animacoes/CMU/exportar_pose_json.py", encoding="utf-8").read()
DEDOS = [f"{l}Hand{d}{k}" for l in ("Left", "Right") for d in ("Thumb", "Index", "Middle", "Ring", "Pinky") for k in (1, 2, 3)]
a = '"RightUpLeg", "RightLeg", "RightFoot", "RightToeBase"]'
assert src.count(a) == 1
src = src.replace(a, a + ' + ' + repr(DEDOS))
R = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/"
sys.argv = ["blender", "--", R + "pose_pedalar.json", "pedalar_APROVADA"]
exec(compile(src, "exportar_pose_json.py", "exec"), {"__name__": "__main__"})
M = Matrix(((-1, 0, 0), (0, 0, 1), (0, -1, 0)))
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; Ginv = G.matrix_world.inverted()
for fr in (0, 9):
    sc.frame_set(fr)
    for n in ("Pendal_Left", "Pendal_R"):
        o = bpy.data.objects[n]; p = M @ (Ginv @ o.matrix_world.translation)
        print(f"q{fr} {n} eixo (Unity, relativo à bike): ({p.x:.3f}, {p.y:.3f}, {p.z:.3f})")
