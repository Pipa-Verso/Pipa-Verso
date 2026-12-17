import bpy
from mathutils import Vector
dg = bpy.context.evaluated_depsgraph_get()
alvos = [o for o in bpy.data.objects if o.name in ("Asfalto", "Calcadas") or o.name.startswith(("Escada", "Rampa_"))]
probs = []
for e in [o for o in bpy.data.objects if o.name.startswith("Predio_")]:
    X0, Y0, X1, Y1 = e["planta_m"]; z = e["cota_base"]
    n = 0
    for i in range(13):
        for j in range(13):
            x = X0 + (X1 - X0) * i / 12; y = Y0 + (Y1 - Y0) * j / 12
            # raio de baixo para cima a partir de 2 m abaixo do pé: o primeiro objeto que não é do prédio
            o = Vector((x, y, z - 3)); 
            for _ in range(6):
                ok, loc, nrm, idx, ob, mw = bpy.context.scene.ray_cast(dg, o, Vector((0, 0, 1)), distance=z + 40 - o.z)
                if not ok: break
                if ob in alvos and loc.z > z - 2.5: n += 1; break
                o = loc + Vector((0, 0, 0.01))
    if n: probs.append((e.name, n))
print("prédios verificados:", len([o for o in bpy.data.objects if o.name.startswith('Predio_')]), "com invasão:", probs)
