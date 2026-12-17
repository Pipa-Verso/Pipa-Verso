import bpy, time
t=time.time(); p="D:/Pipa Verse/Pipa-Verse/tools/animacao/moradores/encolher_medo.py"
exec(compile(open(p,encoding="utf-8").read(),p,"exec"),{"__name__":"__fila__","bpy":bpy})
print("tempo", round(time.time()-t),"s")
