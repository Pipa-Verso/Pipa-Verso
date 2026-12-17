import bpy, math
col = bpy.data.collections["Jaguar"]; sc = bpy.context.scene; arm = [o for o in col.all_objects if o.type == 'ARMATURE'][0]
g = [o for o in col.all_objects if o.type == 'MESH' and len(o.data.vertices) == 12656][0]
OS = [pb.name for pb in arm.pose.bones if not any(k in pb.name for k in ("Blink", "Tongue", "_end"))]
PES = {}
for v in g.data.vertices:
    if not v.groups: continue
    n = g.vertex_groups[max(v.groups, key=lambda e: e.weight).group].name
    for k in ("Wrist_L", "Wrist_R", "Ankle_L", "Ankle_R", "Fingers", "Toes", "Finger", "Toe"):
        if k in n: PES.setdefault(("F" if ("Wrist" in n or "Finger" in n) else "T") + ("L" if "_L" in n else "R"), []).append(v.index); break
for nome in globals().get("ACOES", ("jg_parado_a", "jg_espreguicar", "jg_parado_b")):
    ac = bpy.data.actions[nome]; arm.animation_data.action = ac; T = int(ac.frame_range[1]); prev = None; pv = None; pior = (0, "", 0); zmin = 1; desl = {k: 0 for k in PES}
    for f in range(T + 1):
        sc.frame_set(f); bpy.context.view_layer.update()
        q = {n: (arm.matrix_world @ arm.pose.bones[n].matrix).to_quaternion() for n in OS}
        me = g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); M = g.matrix_world
        pos = {k: [M @ me.vertices[i].co for i in ids] for k, ids in PES.items()}
        zmin = min(zmin, min((M @ v.co).z for v in me.vertices)); g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh_clear()
        if prev:
            for n in OS:
                d = math.degrees(prev[n].rotation_difference(q[n]).angle); d = min(d, 360 - d)
                if d > pior[0]: pior = (d, n, f)
            for k in PES:
                apo = [i for i, p in enumerate(pos[k]) if p.z < 0.012 and pv[k][i].z < 0.012]
                if apo: desl[k] = max(desl[k], max((pos[k][i] - pv[k][i]).length for i in apo))
        prev, pv = q, pos
    print(f"{nome}: {T} q | maior giro/quadro {pior[0]:.1f}° {pior[1]} q{pior[2]} | mais baixo {zmin*1000:.1f} mm | deslize das patas no apoio (mm/q) {({k: round(v*1000,1) for k, v in desl.items()})}")
