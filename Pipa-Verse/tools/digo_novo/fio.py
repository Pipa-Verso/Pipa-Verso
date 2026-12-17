import bpy, sys, importlib, numpy as np
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo"); import foto_lib; importlib.reload(foto_lib)
N = bpy.data.objects["Digo_novo_genies"]; C = bpy.data.objects["Digo_novo_corpo"]
N.animation_data.action = None
for pb in N.pose.bones: pb.matrix_basis.identity()
bpy.context.view_layer.update()
h = N.pose.bones["Head"].head
foto_lib.render("20_repouso_nuca", (h.x, h.y, 1.45), 0.6, 145, 8, res=(700, 700))
foto_lib.render("20_repouso_topo", (h.x, h.y, 1.45), 0.6, 145, 60, res=(700, 700))
# vértices mais afastados do centro da cabeça (fio solto?)
co = np.array([C.matrix_world @ v.co for v in C.data.vertices]); c = np.array(h); c[2] = 1.45
d = np.linalg.norm(co - c, axis=1); m = co[:, 2] > 1.3
o = np.argsort(-d * m)[:5]; print("mais afastados:", [(tuple(co[i].round(3)), round(d[i], 3)) for i in o])
