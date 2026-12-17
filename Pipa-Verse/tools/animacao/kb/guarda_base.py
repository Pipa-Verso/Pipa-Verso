# Gera a guarda (60 q em laço) pela base_luta.py — mesma da aprovada, com JOELHO_FORA (global) — na ação NOME (global).
import bpy
B = "D:/Pipa Verse/Pipa-Verse/tools/animacao/kb/"
g = {"__name__": "kb_base", "JOELHO_FORA": globals().get("JOELHO_FORA", 0.40), "CALC_TRAS": globals().get("CALC_TRAS", 14.0)}
exec(compile(open(B + "base_luta.py", encoding="utf-8").read(), B + "base_luta.py", "exec"), g)
G = g["G"]; NOME = globals()["NOME"]; sc = bpy.context.scene
G.animation_data.use_nla = False; G.animation_data.action = None
for _w in bpy.context.window_manager.windows:
    if _w.screen.is_animation_playing:
        _a = [a for a in _w.screen.areas if a.type == 'VIEW_3D'][0]
        with bpy.context.temp_override(window=_w, area=_a): bpy.ops.screen.animation_cancel(restore_frame=False)
quadros = []
for fr in range(60):
    g["pose"](fr, {}); quadros.append({pb.name: pb.matrix_basis.copy() for pb in G.pose.bones})
old = bpy.data.actions.get(NOME)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new(NOME); acao.use_fake_user = True; G.animation_data.action = acao
for fr, q in enumerate(quadros):
    for pb in G.pose.bones:
        if pb.name.endswith("Bind") and "ForeArmTwist" not in pb.name: continue   # (torção do antebraço é animada)
        pb.matrix_basis = q[pb.name]
        pb.keyframe_insert("location", frame=fr)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=fr)
def pos(a, fr):
    G.animation_data.action = bpy.data.actions[a]; sc.frame_set(fr)
    return {pb.name: (G.matrix_world @ pb.head).copy() for pb in G.pose.bones if not pb.name.endswith("Bind")}
m = 0.0
for fr in (0, 13, 27, 40, 59):
    A, Bq = pos(NOME, fr), pos("kb_guarda_APROVADA", fr); m = max([m] + [(A[k] - Bq[k]).length for k in A])
print(NOME, "gerada | diferença máx. para kb_guarda_APROVADA: %.1f mm" % (m * 1000))
