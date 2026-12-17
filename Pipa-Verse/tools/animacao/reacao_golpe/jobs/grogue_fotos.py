FOTOS_J = (0, 8, 15, 23, 30, 38, 45, 52, 59)
REACAO = "grogue"
_f = "D:/Pipa Verse/Pipa-Verse/tools/animacao/reacao_golpe/reacao.py"; exec(compile(open(_f, encoding="utf-8").read(), _f, "exec"))
ACAO = "reacao_grogue_laco"; FOTOS = globals().get("FOTOS_J", ())
CONTATOS = {"LeftPe": [(0, 10), (16, 24), (30, 59)], "RightPe": [(0, 38), (44, 52), (58, 59)]}
PASTA_FOTOS = "D:/Pipa Verse/Pipa-Verse/tools/animacao/reacao_golpe/fotos/"
_f = "D:/Pipa Verse/Pipa-Verse/tools/animacao/gta4_luta/conferir_gta4.py"; exec(compile(open(_f, encoding="utf-8").read(), _f, "exec"))
# emenda do laço: q59 -> q0 (mesma conta do tremor, atravessando o fim)
def _pp(fr):
    sc.frame_set(fr); bpy.context.view_layer.update(); return {b: PH(b).copy() for b in ("Hips", "Head", "LeftHand", "RightHand", "LeftFoot", "RightFoot")}
A, B, C0, D1 = _pp(58), _pp(59), _pp(0), _pp(1)
print("laço: salto q59->q0 (mm):", {k: round((C0[k] - B[k]).length * 1000, 1) for k in B}, "| passo típico q58->q59:", {k: round((B[k] - A[k]).length * 1000, 1) for k in B})
