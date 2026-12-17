import bpy
ORDEM = [l for l in open("D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/pipa/modelos_ref/ordem.txt", encoding="utf-8").read().split("\n") if l.strip()]
FOTOS_PEDIDAS = ORDEM; FOTOS_PERTO = []
exec(open("D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/pipa/modelos_ref/ver.py", encoding="utf-8").read())
for g in [c for c in bpy.data.collections["Pipas_Referencia"].children]:
    foto("grupo_" + g.name, [c.name for c in g.children], lente=35, folga=0.75)
