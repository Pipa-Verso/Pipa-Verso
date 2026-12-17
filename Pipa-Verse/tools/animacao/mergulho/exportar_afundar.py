# Exporta afundar_APROVADA -> Resources/pose_afundar.json (mesmo formato das outras poses de cena) + "baixo": ponto mais baixo
# da malha (pele + rosto) abaixo do quadril em cada quadro (m), para o Unity não deixar o corpo atravessar o fundo raso.
import bpy, sys, json
SRC = r"D:/Pipa Verse/Pipa-Verse/Animacoes/CMU/exportar_pose_json.py"
src = open(SRC, encoding="utf-8").read()
DEDOS = [f"{l}Hand{d}{k}" for l in ("Left", "Right") for d in ("Thumb", "Index", "Middle", "Ring", "Pinky") for k in (1, 2, 3)]
x = '"RightUpLeg", "RightLeg", "RightFoot", "RightToeBase"]'
src = src.replace(x, x + ' + ' + repr(DEDOS))
SAI = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/pose_afundar.json"
sys.argv = ["blender", "--", SAI, "afundar_APROVADA"]
exec(compile(src, "exportar_pose_json.py", "exec"), {"__name__": "__main__"})
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; act = bpy.data.actions["afundar_APROVADA"]
f0, f1 = map(int, act.frame_range); baixo = []
for f in range(f0, f1 + 1):
    sc.frame_set(f); dg = bpy.context.evaluated_depsgraph_get()
    hz = (G.matrix_world @ G.pose.bones["Hips"].head).z; m = 9.0
    for n in ("Default", "unified-face"):
        o = bpy.data.objects[n]; me = o.evaluated_get(dg).to_mesh()
        m = min(m, min((o.matrix_world @ v.co).z for v in me.vertices)); o.evaluated_get(dg).to_mesh_clear()
    baixo.append(round(hz - m, 4))
d = json.load(open(SAI, encoding="utf-8")); d["baixo"] = baixo; d["agua"] = 0.845
json.dump(d, open(SAI, "w", encoding="utf-8"))
print("quadros", d["quadros"], "ossos", len(d["ossos"]), "quadril q0", d["quadril"][:3], "fim", d["quadril"][-3:], "baixo max", max(baixo))
