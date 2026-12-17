ACAO="queda_ko_frente"; ALVO="levantar_de_brucos_APROVADA"; QA=0; NQ=6
# Faz os últimos NQ quadros de ACAO chegarem EXATAMENTE na pose de ALVO[QA] (base local de cada osso, slerp/lerp suave).
import bpy, math
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; ad = G.animation_data; ad.use_nla = False
def ss(x): x = max(0.0, min(1.0, x)); return x * x * (3 - 2 * x)
ad.action = bpy.data.actions[ALVO]; sc.frame_set(QA); bpy.context.view_layer.update()
alvo = {pb.name: (pb.location.copy(), pb.rotation_quaternion.copy(), tuple(pb.rotation_euler), pb.rotation_mode) for pb in G.pose.bones}
ad.action = bpy.data.actions[ACAO]; q1 = int(ad.action.frame_range[1]); q0 = q1 - NQ
for f in range(q0 + 1, q1 + 1):
    sc.frame_set(f); bpy.context.view_layer.update(); w = ss((f - q0) / NQ)
    for pb in G.pose.bones:
        if pb.name not in alvo: continue
        loc, q, e, modo = alvo[pb.name]
        pb.location = pb.location.lerp(loc, w)
        if pb.rotation_mode == 'QUATERNION':
            qa = pb.rotation_quaternion.copy()
            if qa.dot(q) < 0: q = -q
            pb.rotation_quaternion = qa.slerp(q, w)
        else:
            pb.rotation_euler = tuple(a + (b - a) * w for a, b in zip(pb.rotation_euler, e))
    for pb in G.pose.bones:
        if pb.name.endswith("Bind") and "ForeArmTwist" not in pb.name: continue
        pb.keyframe_insert("location", frame=f)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=f)
print("emenda no fim:", ACAO, "q", q0, "->", q1, "=", ALVO, "q", QA)
