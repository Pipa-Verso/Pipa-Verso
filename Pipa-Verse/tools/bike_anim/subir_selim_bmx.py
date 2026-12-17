# Sobe o selim das 4 BMX (Seat + Iron Bar, que é o canote) SOBE m, no repouso gravado e na cena. Idempotente.
import bpy
from mathutils import Matrix
SOBE = 0.08
for r in [o for o in bpy.data.objects if o.name.startswith("BMX_") and o.type == 'EMPTY']:
    for o in r.children:
        if not o.name.startswith(("Seat", "Iron Bar")) or o.get("selim_subiu") == SOBE: continue
        m = Matrix([o["repouso"][i * 4:i * 4 + 4] for i in range(4)])
        ja = o.get("selim_subiu", 0.0)
        m.translation.z += SOBE - ja
        o["repouso"] = [v for linha in m for v in linha]; o["selim_subiu"] = SOBE
        if o.animation_data and o.animation_data.action is None or not o.animation_data:
            o.matrix_world = r.matrix_world @ m
        print(r.name, o.name, "subiu", SOBE - ja)
bpy.context.view_layer.update()
bpy.ops.wm.save_mainfile()
