import bpy, re
from mathutils import Vector as V
from mathutils.kdtree import KDTree
d = bpy.path.abspath("//"); bpy.ops.wm.save_as_mainfile(filepath=d + "fauna_brasileira_antes_boca_sim_2026-10-11.blend", copy=True)
col = bpy.data.collections["Jaguar"]; arm = [o for o in col.all_objects if o.type == 'ARMATURE'][0]
arm.animation_data.action = bpy.data.actions["jg_parado_a_APROVADA"]; bpy.context.scene.frame_set(0)
o = bpy.data.objects["Object_308"]; me = o.data
MWo = o.matrix_world; p0 = [MWo @ v.co for v in me.vertices]     # posições de repouso (malha base)
cj = arm.matrix_world @ arm.pose.bones["Jaw_M_042"].bone.head_local; x0 = cj.x
kd = KDTree(len(p0))
for i, p in enumerate(p0): kd.insert(p, i)
kd.balance()
G = {g.name: g.index for g in o.vertex_groups}; base = {re.sub(r"_\d+$", "", n): n for n in G}
def esp(n):
    b = re.sub(r"_\d+$", "", n); m = b.replace("_L", "_TMP").replace("_R", "_L").replace("_TMP", "_R")
    return base.get(m, n)
feitos = 0
for i, p in enumerate(p0):
    if p.x > x0 + 0.003 and (p - cj).length < 0.16:
        q, j, dd = kd.find(V((2 * x0 - p.x, p.y, p.z)))
        if dd > 0.003: continue
        wi = {o.vertex_groups[g.group].name: g.weight for g in me.vertices[i].groups if g.weight > 0}
        wj = {o.vertex_groups[g.group].name: g.weight for g in me.vertices[j].groups if g.weight > 0}
        wjm = {esp(n): w for n, w in wj.items()}      # pesos do par espelhados para o lado de i
        nomes = set(wi) | set(wjm); m = {n: (wi.get(n, 0) + wjm.get(n, 0)) / 2 for n in nomes}; s = sum(m.values())
        m = {n: w / s for n, w in m.items()}
        for n in G:
            o.vertex_groups[n].remove([i]); o.vertex_groups[n].remove([j])
        for n, w in m.items():
            if w > 1e-4:
                o.vertex_groups[n].add([i], w, 'REPLACE'); o.vertex_groups[esp(n)].add([j], w, 'REPLACE')
        feitos += 1
print("pares simetrizados", feitos, "x0", round(x0, 4))
