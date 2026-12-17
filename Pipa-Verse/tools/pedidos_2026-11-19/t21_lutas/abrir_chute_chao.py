# Abre no Blender (visível) o chute no chão para o Eduardo aprovar: gera kb_chute_chao e toca guarda -> chute -> guarda.
import bpy
B = "D:/Pipa Verse/Pipa-Verse/tools/animacao/kb/"
def rodar():
    try:
        g = {"__name__": "golpe", "GOLPE": "chute_chao", "JOELHO_FORA": 0.05}
        exec(compile(open(B + "golpe_chao.py", encoding="utf-8").read(), B + "golpe_chao.py", "exec"), g)
        m = {"__name__": "mostrar", "ACAO": "kb_chute_chao"}
        exec(compile(open(B + "mostrar.py", encoding="utf-8").read(), B + "mostrar.py", "exec"), m)
    except Exception:
        import traceback; traceback.print_exc()
    return None
bpy.app.timers.register(rodar, first_interval=3.0)
