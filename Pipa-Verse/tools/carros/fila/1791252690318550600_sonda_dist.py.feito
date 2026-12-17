import bpy, math
sc = bpy.context.scene
for v in ("Fusca", "Chevette"):
    r = bpy.data.objects["Veiculo_" + v]; w = bpy.data.objects[v + "_Roda_TE"]
    ant = None; antw = None; d = 0; dw = 0
    for f in range(sc.frame_start, sc.frame_end + 1, 1):
        sc.frame_set(f); p = r.matrix_world.translation.copy(); q = w.matrix_world.translation.copy()
        if ant is not None: d += (p - ant).length; dw += (q - antw).length
        ant = p; antw = q
    print(v, "raiz andou %.1f m, roda TE andou %.1f m, giro final TE %.1f voltas" % (d, dw, -w.rotation_euler.x / (2 * math.pi)), "raiz ini/fim", tuple(round(c, 1) for c in r.matrix_world.translation))
sc.frame_set(1)
