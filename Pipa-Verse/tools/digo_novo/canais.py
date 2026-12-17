import bpy, collections
for nome in ("andar", "idle_peso", "pedalar_sentado_bmx_APROVADA", "digo_pedalar_sentado_bmx"):
    a = bpy.data.actions[nome]
    fcs = [fc for l in a.layers for s in l.strips for cb in s.channelbags for fc in cb.fcurves] if hasattr(a, "layers") and len(a.layers) else list(a.fcurves)
    tipo = collections.Counter()
    loc_ossos = set(); esc_ossos = set()
    for fc in fcs:
        if not fc.data_path.startswith("pose.bones"): continue
        osso = fc.data_path.split('"')[1]; prop = fc.data_path.rsplit(".", 1)[1]; tipo[prop] += 1
        vals = [k.co[1] for k in fc.keyframe_points]
        var = max(vals) - min(vals) if vals else 0
        if prop == "location" and var > 1e-4: loc_ossos.add(osso)
        if prop == "scale" and (var > 1e-4 or abs(vals[0] - 1) > 1e-3): esc_ossos.add(osso)
    print(nome, dict(tipo)); print("  ossos com posição animada:", len(loc_ossos), sorted(loc_ossos)[:12]); print("  ossos com escala:", len(esc_ossos), sorted(esc_ossos)[:12])
