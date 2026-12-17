import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import cabeca_meshy, pescoco, unir, tubo, foto
for m in (cabeca_meshy, pescoco, unir, tubo, foto): importlib.reload(m)
print(tubo.fazer())
import nariz; importlib.reload(nariz); print("nariz", nariz.fazer())
exec(open(r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies/p18.py", encoding='utf-8').read())
