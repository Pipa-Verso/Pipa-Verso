# Selim da BMX levantado PELO EIXO DO TUBO (como na vida real): o tubo do selim vai do eixo do pedivela (0, 0.001, 0.2955)
# ao topo do quadro (0, 0.10, 0.585), 19° para trás. O canote (Iron Bar) estica ao longo desse eixo a partir da base
# (mesma grossura) e o selim (Seat) desliza pelo mesmo eixo até subir SOBE na vertical. Parte sempre do repouso original.
import bpy
from mathutils import Matrix, Vector
SOBE = 0.08
BB = Vector((0, 0.001, 0.2955)); TOPO = Vector((0, 0.10, 0.585))
d = (TOPO - BB).normalized(); t = SOBE / d.z
def M(lst): return Matrix([lst[i * 4:i * 4 + 4] for i in range(4)])
def guarda(o, chave, m): o[chave] = [v for linha in m for v in linha]
for r in [o for o in bpy.data.objects if o.name.startswith("BMX_") and o.type == 'EMPTY']:
    for o in r.children:
        if not o.name.startswith(("Seat", "Iron Bar")): continue
        if "repouso_original" not in o:
            m = M(o["repouso"]); m.translation.z -= o.get("selim_subiu", 0.0); guarda(o, "repouso_original", m)
        orig = M(o["repouso_original"])
        if o.name.startswith("Seat"):
            novo = Matrix.Translation(d * t) @ orig
        else:
            pts = [orig @ v.co for v in o.data.vertices]
            proj = [(p - TOPO).dot(d) for p in pts]; base = TOPO + d * min(proj); L = max(proj) - min(proj)
            s = (L + t) / L
            S = Matrix.Identity(3) + (s - 1) * Matrix(((d.x * d.x, d.x * d.y, d.x * d.z), (d.y * d.x, d.y * d.y, d.y * d.z), (d.z * d.x, d.z * d.y, d.z * d.z)))
            novo = Matrix.Translation(base) @ S.to_4x4() @ Matrix.Translation(-base) @ orig
            print(r.name, o.name, f"canote estica {s:.2f}x ao longo do tubo (base {tuple(round(x,3) for x in base)})")
        guarda(o, "repouso", novo); o["selim_subiu"] = SOBE
        o.matrix_world = r.matrix_world @ novo
bpy.context.view_layer.update()
bpy.ops.wm.save_mainfile()
print("selim: sobe", SOBE, "na vertical e vai", round(d.y * t, 3), "para trás pelo tubo")
