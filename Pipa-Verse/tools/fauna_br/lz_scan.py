import itertools, bpy, collections
SO_POSE = False
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\deitar_lado_onca.py", encoding="utf-8").read())
arm.animation_data.action = None
E = [(e.vertices[0], e.vertices[1], (g.data.vertices[e.vertices[0]].co - g.data.vertices[e.vertices[1]].co).length) for e in g.data.edges]
def aval():
    me = g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); c = collections.Counter(); mx = 0
    for a, b, l0 in E:
        if l0 < 1e-6: continue
        r = (me.vertices[a].co - me.vertices[b].co).length / l0; mx = max(mx, r)
        if r > 1.5 or r < 0.6: c[dom(g.data.vertices[a])[:6]] += 1
    g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh_clear(); return sum(c.values()), round(mx, 2), dict(c.most_common(4))
BASE = dict(ROLL=92, CAB_YAW=0, COT=-45, PUN=30, JOE=25, JAR=-15, CAB_EL=-15, RBZ=-38.3, DROP=-0.224)
res = []
for cv, ls, pe, ym in itertools.product((0, 7, 14), (0.4, 1.0), (10, 30), (0, -25)):
    PR.update(BASE); PR.update(CURVA=cv, FE=(50 * ls, 0, 0), FD=(35 * ls, 0, 0), TE=(-30 * ls, 0, 0), TD=(-15 * ls, 0, 0), PESC_EL=pe, YAW_M=ym)
    pose_lado(1.0); n, mx, c = aval(); res.append((n, mx, cv, ls, pe, ym, c))
res.sort()
for r in res[:8]: print("ruins %d máx %.2f | curva %d pernas %.1f pescoço %d yaw %d | %s" % r)
print("pior:", res[-1][:6])
