import bpy, json, os
from mathutils import Vector, Matrix
D = r"D:\Pipa Verse\Pipa-Verse\tools\carros_novos"
rj = json.load(open(os.path.join(D, "rodas_novos.json")))
out = []
for raiz in [o for o in bpy.data.objects if o.name.startswith("Veiculo_")]:
    nome = raiz.name[8:]
    rodas = [o for o in bpy.data.objects if o.name.startswith(nome + "_Roda_") and o.type == "MESH"]
    info = {}
    for o in rodas:
        vs = [o.matrix_world @ v.co for v in o.data.vertices]
        tam = Vector((max(v.x for v in vs) - min(v.x for v in vs), max(v.y for v in vs) - min(v.y for v in vs), max(v.z for v in vs) - min(v.z for v in vs)))
        cen = Vector(((max(v.x for v in vs) + min(v.x for v in vs)) / 2, (max(v.y for v in vs) + min(v.y for v in vs)) / 2, (max(v.z for v in vs) + min(v.z for v in vs)) / 2))
        if cen.z > max(tam.y, tam.z) * 0.9 + 0.15:      # alto demais para ser roda no chão = volante
            mw = o.matrix_world.copy(); o.parent = raiz; o.matrix_world = mw
            o.name = nome + "_Volante"; out.append(f"{nome}: volante separado (z={cen.z:.2f})"); continue
        k = ("D" if cen.y > 0 else "T") + ("E" if cen.x < 0 else "D")
        if o.name != f"{nome}_Roda_{k}": o.name = f"{nome}_Roda_{k}"
        info["Roda_" + k] = {"raio": round(max(tam.y, tam.z) / 2, 4), "centro": [round(v, 4) for v in cen]}
    # pivôs: a roda dianteira precisa estar no pivô dela
    for k in ("DE", "DD"):
        pv = bpy.data.objects.get(f"{nome}_Pivo_{k}"); r = bpy.data.objects.get(f"{nome}_Roda_{k}")
        if pv and r and r.parent != pv:
            mw = r.matrix_world.copy(); r.parent = pv; r.matrix_world = mw
        if pv and r: pv.location = raiz.matrix_world.inverted() @ r.matrix_world.translation if pv.parent == raiz else pv.location
    rj[nome] = info
    out.append(f"{nome}: {sorted(info)} raios {[info[k]['raio'] for k in sorted(info)]}")
json.dump(rj, open(os.path.join(D, "rodas_novos.json"), "w"), indent=1)
print("\n".join(out))
bpy.ops.wm.save_mainfile()
