import bpy
G = bpy.data.objects["Genies"]; ad = G.animation_data; sc = bpy.context.scene; W = G.matrix_world
print("matrix_world", [round(x,3) for x in W.to_scale()], [round(x,3) for x in W.to_euler()], W.translation)
salvo = ad.action
for n in ("andar", "andar_natural", "cmu_andar", "passo_lado_ia_APROVADA"):
    a = bpy.data.actions.get(n)
    if not a: continue
    ad.action = a; f0, f1 = map(int, a.frame_range)
    ps = []
    for f in (f0, (f0 + f1) // 2, f1):
        sc.frame_set(f); ps.append(tuple(round(c, 3) for c in (W @ G.pose.bones["Hips"].head)))
    nb = len({fc.data_path for l in a.layers for s in l.strips for cb in s.channelbags for fc in cb.fcurves}) if hasattr(a, "layers") else -1
    print(n, (f0, f1), ps, "curvas", nb)
ad.action = salvo
print("objetos:", [o.name for o in bpy.data.objects if o.type != 'ARMATURE'][:40])
