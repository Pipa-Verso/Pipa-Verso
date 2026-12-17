import bpy
GEN="D:/Pipa Verse/Pipa-Verse/tools/animacao/moradores/encolher_medo.py"
g={"__name__":"__fila__","bpy":bpy,"PROVA":True}
try: exec(compile(open(GEN,encoding="utf-8").read(),GEN,"exec"),g)
except SystemExit: pass
P=g["P"]; prev=None
for fr in range(6,16):
    g["pose"](fr); a,po,wb=g["DBG"][(fr,"Right")]; e=P("RightForeArm"); h=P("RightHand"); sh=P("RightArm")
    print(f"q{fr} wb {wb:.3f} alvo-sh ({(a-sh).x:+.3f},{(a-sh).y:+.3f},{(a-sh).z:+.3f}) |alvo-sh| {(a-sh).length:.3f} polo-sh ({(po-sh).x:+.3f},{(po-sh).y:+.3f},{(po-sh).z:+.3f}) cot-sh ({(e-sh).x:+.3f},{(e-sh).y:+.3f},{(e-sh).z:+.3f}) erro {(h-a).length*1000:.1f}mm")
print("R", g["BRACO0"]["Right"]["la"]+g["BRACO0"]["Right"]["lb"])
