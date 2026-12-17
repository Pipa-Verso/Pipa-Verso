# t02 rodada5-selim (13/11/2026) — sobe selim (Seat) + canote (Iron Bar) das 4 BMX PELO EIXO DO TUBO DO SELIM, como na vida real,
# como tools/bike_anim/selim_pelo_tubo_bmx.py (aprovado 06/10), só que com SOBE parametrizado (total na vertical desde o
# repouso ORIGINAL do Bike.blend; o aprovado era 0,08). O canote estica ao longo do tubo a partir da base (que fica dentro do
# quadro, mesma grossura) e o selim desliza pelo mesmo eixo. Não salva (quem chama salva). Uso: SOBE = 0.11; exec(...)
import bpy
from mathutils import Matrix, Vector
SOBE = globals().get('SOBE', 0.08)
BB = Vector((0, 0.001, 0.2955)); TOPO = Vector((0, 0.10, 0.585))
d = (TOPO - BB).normalized(); t = SOBE / d.z
def M(lst): return Matrix([lst[i * 4:i * 4 + 4] for i in range(4)])
def guarda(o, chave, m): o[chave] = [v for linha in m for v in linha]
LOG_SELIM = []
for r in [o for o in bpy.data.objects if o.name.startswith("BMX_") and o.type == 'EMPTY']:
    for o in r.children:
        if not o.name.startswith(("Seat", "Iron Bar")): continue
        assert "repouso_original" in o, o.name
        orig = M(o["repouso_original"])
        if o.name.startswith("Seat"):
            novo = Matrix.Translation(d * t) @ orig
        else:
            # 13/11: estica ao longo do PRÓPRIO eixo do canote (z local, 0,52° do eixo do tubo) a partir da base: assim a matriz é
            # escala pura (TRS exato no Unity, sem cisalhamento — esticar pelo eixo do tubo deixava até 4,7 mm de erro no prefab)
            zs = [v.co.z for v in o.data.vertices]; zb = min(zs); L = (max(zs) - zb) * orig.to_scale().z
            eixo = (orig.to_3x3() @ Vector((0, 0, 1))).normalized(); cosa = eixo.dot(d)
            s = (L + t / cosa) / L
            novo = orig @ Matrix.Translation((0, 0, zb)) @ Matrix.Diagonal((1, 1, s, 1)) @ Matrix.Translation((0, 0, -zb))
            LOG_SELIM.append((r.name, o.name, round(s, 3), round(L, 4)))
        guarda(o, "repouso", novo); o["selim_subiu"] = SOBE
        o.matrix_world = r.matrix_world @ novo
bpy.context.view_layer.update()
