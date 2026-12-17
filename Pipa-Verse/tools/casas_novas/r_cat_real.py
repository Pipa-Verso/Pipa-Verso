# Grava o tamanho real (escala aplicada) de cada modelo, relativo ao Empty (eixos locais sem rotação).
import bpy, json
from mathutils import Vector
out = {}
for raiz in [o for o in bpy.data.objects if o.name.startswith("CASA_")]:
    ps = [o.matrix_world @ Vector(c) for o in raiz.children_recursive if o.type == 'MESH' for c in o.bound_box]
    lo = Vector((min(p.x for p in ps), min(p.y for p in ps), min(p.z for p in ps))) - raiz.location
    hi = Vector((max(p.x for p in ps), max(p.y for p in ps), max(p.z for p in ps))) - raiz.location
    out[raiz.name[5:]] = {"tam": [round(v, 3) for v in hi - lo], "lo": [round(v, 3) for v in lo], "hi": [round(v, 3) for v in hi], "escala": raiz.scale.x}
json.dump(out, open(r"D:\Pipa Verse\Pipa-Verse\tools\casas_novas\catalogo_real.json", "w"), indent=1)
for k, v in out.items(): print(k, v["tam"], "centro xy", round((v["lo"][0] + v["hi"][0]) / 2, 2), round((v["lo"][1] + v["hi"][1]) / 2, 2))
