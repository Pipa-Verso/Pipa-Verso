import bpy, sys, traceback
log = open(r"D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/integrar_26-11/exportar.log", "w", encoding="utf-8")
try:
    import builtins; _p = builtins.print
    def pr(*a, **k): _p(*a, **k); log.write(" ".join(str(x) for x in a) + "\n"); log.flush()
    g = {"ACOES": {"xl_remar_v2": "remar", "xl_remar_entra_v2": "remar_entra", "xl_remar_sai_v2": "remar_sai", "xl_andar_v2": "andar"}, "print": pr, "__name__": "exp"}
    exec(open(r"D:/Pipa Verse/Pipa-Verse/tools/skate_anim/exportar_xl_unity.py", encoding="utf-8").read(), g)
    pr("FIM OK")
except Exception:
    log.write(traceback.format_exc())
log.close()
bpy.app.timers.register(lambda: bpy.ops.wm.quit_blender(), first_interval=1.0)
