# Fila de scripts dentro do Blender com janela (sessão 0f182f76, 27/11): roda cada fila/*.py na própria sessão e grava fila/<nome>.out
import bpy, os, glob, traceback, json
F=r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-26b\t06_rolinhos\blender\fila"
def passo():
    for p in sorted(glob.glob(os.path.join(F,"*.py"))):
        try:
            g={"bpy":bpy,"result":None}; exec(open(p,encoding="utf-8").read(),g); r=g.get("result")
            open(p[:-3]+".out","w",encoding="utf-8").write(json.dumps(r,ensure_ascii=False,default=str))
        except Exception: open(p[:-3]+".out","w",encoding="utf-8").write("ERRO\n"+traceback.format_exc())
        os.remove(p)
    return 1.0
bpy.app.timers.register(passo, first_interval=2.0, persistent=True)
