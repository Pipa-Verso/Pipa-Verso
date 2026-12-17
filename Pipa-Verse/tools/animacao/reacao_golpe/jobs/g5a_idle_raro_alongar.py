import bpy, time
t = time.time(); MODO = "idle_raro_alongar"
p = "D:/Pipa Verse/Pipa-Verse/tools/animacao/moradores/lote5_a.py"
g_ = {"__name__": "__fila__", "bpy": bpy, "MODO": MODO, "PROVA": globals().get("PROVA", False)}; g_.update({k: v for k, v in globals().items() if k.isupper() and k not in ("MODO",)})
try:
    exec(compile(open(p, encoding="utf-8").read(), p, "exec"), g_)
except SystemExit: pass
print("tempo", round(time.time() - t), "s")
