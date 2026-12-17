import bpy, time
t0 = time.time()
ETAPAS = ["arvores_morro"]
exec(compile(open("D:/Pipa Verse/Pipa-Verse/tools/uniao/terreno_ruas.py", encoding="utf-8").read(), "terreno_ruas.py", "exec"))
print("árvores em %.0fs" % (time.time() - t0))
for n in ("ArvGLB_copa_morro", "ArvGLB_folhas_morro"):
    me = bpy.data.meshes.get(n); print(n, len(me.polygons) if me else None, "usuários", me.users if me else None)
