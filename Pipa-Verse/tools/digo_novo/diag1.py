import bpy, sys, importlib
from mathutils import Matrix
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo"); import foto_lib; importlib.reload(foto_lib)
N = bpy.data.objects["Digo_novo_genies"]; C = bpy.data.objects["Digo_novo_corpo"]
act = N.animation_data.action; N.animation_data.action = None
for pb in N.pose.bones: pb.matrix_basis = Matrix.Identity(4)
bpy.context.view_layer.update()
foto_lib.render("05_repouso_frente", (0, 0, 0.8), 2.2, 0, 0)
foto_lib.render("05_repouso_pes", (0, -0.05, 0.1), 0.9, 25, 20)
foto_lib.render("05_repouso_ombro", (0.2, 0, 1.15), 0.7, 30, 0)
# pesos dominantes por região: quem manda na manga?
import numpy as np
me = C.data; nm = {g.index: g.name for g in C.vertex_groups}
def dom(sel):
    cont = {}
    for i in sel:
        v = me.vertices[i]
        if v.groups:
            g = max(v.groups, key=lambda x: x.weight); cont[nm[g.group]] = cont.get(nm[g.group], 0) + 1
    return sorted(cont.items(), key=lambda x: -x[1])[:5]
co = np.empty(len(me.vertices) * 3); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
print("bbox poseA", co.min(0).round(3), co.max(0).round(3))
N.animation_data.action = act
