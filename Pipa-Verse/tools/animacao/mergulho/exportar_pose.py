# Exporta uma ação aprovada da natação -> Resources/<SAIDA>.json (formato das poses de cena) + "baixo" (malha abaixo do quadril,
# por quadro) + "agua" (linha d'água acima da origem dos pés, no referencial da animação). Uso: ACAO, SAIDA, AGUA_REL globais.
import bpy, sys, json
SRC = r"D:/Pipa Verse/Pipa-Verse/Animacoes/CMU/exportar_pose_json.py"
src = open(SRC, encoding="utf-8").read()
DEDOS = [f"{l}Hand{d}{k}" for l in ("Left", "Right") for d in ("Thumb", "Index", "Middle", "Ring", "Pinky") for k in (1, 2, 3)]
x = '"RightUpLeg", "RightLeg", "RightFoot", "RightToeBase"]'
src = src.replace(x, x + ' + ' + repr(DEDOS))
SAI = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/" + SAIDA + ".json"
sys.argv = ["blender", "--", SAI, ACAO]
exec(compile(src, "exportar_pose_json.py", "exec"), {"__name__": "__main__"})
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; act = bpy.data.actions[ACAO]
f0, f1 = map(int, act.frame_range); baixo = []
for f in range(f0, f1 + 1):
    sc.frame_set(f); dg = bpy.context.evaluated_depsgraph_get()
    hz = (G.matrix_world @ G.pose.bones["Hips"].head).z; m = 9.0
    for n in ("Default", "unified-face"):
        o = bpy.data.objects[n]; me = o.evaluated_get(dg).to_mesh()
        m = min(m, min((o.matrix_world @ v.co).z for v in me.vertices)); o.evaluated_get(dg).to_mesh_clear()
    baixo.append(round(hz - m, 4))
d = json.load(open(SAI, encoding="utf-8")); d["baixo"] = baixo; d["agua"] = AGUA_REL
d.update(globals().get("EXTRA", {}))
json.dump(d, open(SAI, "w", encoding="utf-8"))
print(SAIDA, "quadros", d["quadros"], "quadril q0", d["quadril"][:3], "fim", d["quadril"][-3:], "baixo max", max(baixo))
