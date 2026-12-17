FOTOS_J = (0, 3, 5, 7, 9, 10, 13, 18, 22, 26)
REACAO = "flinch"
_f = "D:/Pipa Verse/Pipa-Verse/tools/animacao/reacao_golpe/flinch.py"; exec(compile(open(_f, encoding="utf-8").read(), _f, "exec"))
ACAO = "reacao_flinch"; FOTOS = globals().get("FOTOS_J", ())
CONTATOS = {"LeftPe": [(0, 26)], "RightPe": [(0, 26)]}
PASTA_FOTOS = "D:/Pipa Verse/Pipa-Verse/tools/animacao/reacao_golpe/fotos/"
_f = "D:/Pipa Verse/Pipa-Verse/tools/animacao/gta4_luta/conferir_gta4.py"; exec(compile(open(_f, encoding="utf-8").read(), _f, "exec"))
G.animation_data.action = bpy.data.actions[ACAO]
for f in (0, 5, 9, 11, 18):
    sc.frame_set(f); bpy.context.view_layer.update(); m = bio.medir()
    print("q", f, {k: round(m[k], 1) for k in ("pescoco_flex", "pescoco_lat", "pescoco_rot", "coluna_rot", "Left_joelho_flex")})
# emenda com o começo do cambalear aprovado (mesma pose de pé)
G.animation_data.action = bpy.data.actions["reacao_cambalear_APROVADA"]; sc.frame_set(0); bpy.context.view_layer.update(); A0 = {b.name: PH(b.name).copy() for b in G.pose.bones if not b.name.endswith("Bind") and b.name != "Root"}
G.animation_data.action = bpy.data.actions[ACAO]
for fr in (0, 26):
    sc.frame_set(fr); bpy.context.view_layer.update()
    print("emenda q%d com reacao_cambalear_APROVADA q0: %.1f mm" % (fr, max((PH(k) - v).length for k, v in A0.items()) * 1000))
