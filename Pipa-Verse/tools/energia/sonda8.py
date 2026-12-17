import bpy, json, collections
from mathutils import Vector
sc = bpy.context.scene; dg = bpy.context.evaluated_depsgraph_get()
R = json.load(open(r"D:\Pipa Verse\Pipa-Verse\tools\energia\ln_ruas.json"))
achados = collections.defaultdict(list)
IGN = ("Arvore", "Arbusto", "Postes_", "PosteEnergia", "Fios_", "Ramal_", "Lona", "Bandeir", "Modelo_")
for nome, r in R.items():
    pts = r["pts"]; lg = r["larg"]
    for k in range(0, len(pts) - 1):
        a = Vector(pts[k]); b = Vector(pts[k + 1]); d = (b - a).xy.normalized(); nn = Vector((-d.y, d.x))
        for t in [x / 10 for x in range(-4, 5)]:
            q = a.xy + nn * lg * t
            o = Vector((q.x, q.y, 300)); prim = None
            for _ in range(20):
                ok, loc, n, i, ob, mw = sc.ray_cast(dg, o, Vector((0, 0, -1)))
                if not ok: break
                if ob.name.startswith(IGN): o = loc - Vector((0, 0, 0.01)); continue
                prim = (ob.name, loc.z); break
            if prim and prim[0] not in ("Asfalto", "Sinalizacao", "Bueiros") and not prim[0].startswith("Predio"):
                achados[(nome, prim[0])].append((round(q.x, 1), round(q.y, 1), round(prim[1] - a.z, 2)))
for (rua, ob), l in sorted(achados.items()):
    hs = [h for *_, h in l]
    print(rua, ob, len(l), "alt. acima do eixo: min", min(hs), "max", max(hs), "ex.", l[:3])
