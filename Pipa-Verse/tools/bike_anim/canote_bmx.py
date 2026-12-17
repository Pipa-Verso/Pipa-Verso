# Canote do selim (Iron Bar): volta para o quadro e estica para cima até o selim levantado (só na vertical, a partir da
# base dele), nas 4 BMX. O selim (Seat) continua 8 cm acima. Usa o repouso gravado; idempotente.
import bpy
from mathutils import Matrix, Vector
for r in [o for o in bpy.data.objects if o.name.startswith("BMX_") and o.type == 'EMPTY']:
    for o in r.children:
        if not o.name.startswith("Iron Bar"): continue
        sobe = o.get("selim_subiu", 0.0)
        m = Matrix([o["repouso"][i * 4:i * 4 + 4] for i in range(4)])
        if "repouso_original" not in o:
            orig = m.copy(); orig.translation.z -= sobe; o["repouso_original"] = [v for linha in orig for v in linha]
        orig = Matrix([o["repouso_original"][i * 4:i * 4 + 4] for i in range(4)])
        zs = [(orig @ v.co).z for v in o.data.vertices]; zb, zt = min(zs), max(zs)
        s = (zt + sobe - zb) / (zt - zb)
        estica = Matrix.Translation((0, 0, zb)) @ Matrix.Diagonal((1, 1, s, 1)) @ Matrix.Translation((0, 0, -zb))
        novo = estica @ orig
        o["repouso"] = [v for linha in novo for v in linha]
        o.matrix_world = r.matrix_world @ novo
        print(r.name, o.name, f"canote de {zb:.3f} até {zt + sobe:.3f} (estica {s:.2f}x)")
bpy.context.view_layer.update()
bpy.ops.wm.save_mainfile()
