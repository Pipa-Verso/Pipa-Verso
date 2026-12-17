# BMX azul em modo "parado" (inclinada 4° p/ esquerda, pedivela 90°, rodas paradas) ou "pedalar" (religa as ações
# gravadas pelo pedalar_bmx_APROVADA). Usa o repouso gravado nas peças ("repouso"); não apaga ações.
import bpy, math
from mathutils import Matrix, Vector
MODO = globals().get("MODO", "parado")
R = bpy.data.objects["BMX_Azul"]; R.rotation_mode = 'XYZ'
if R.animation_data and R.animation_data.action: R.animation_data.action = None   # tira a inclinação animada do montar_bmx
PECAS = {o.name: o for o in R.children}
for o in PECAS.values():
    ad = o.animation_data
    if MODO == "parado":
        if ad and ad.action: o["acao_pedalar"] = ad.action.name; ad.action.use_fake_user = True; ad.action = None
    else:
        n = o.get("acao_pedalar")
        if n and n in bpy.data.actions:
            o.animation_data_create(); o.animation_data.action = bpy.data.actions[n]
            if o.animation_data.action_slot is None and len(o.animation_data.action.slots): o.animation_data.action_slot = o.animation_data.action.slots[0]
R.rotation_euler = (0, math.radians(2.0) if MODO == "parado" else 0.0, 0)
bpy.context.view_layer.update()
if MODO == "parado":
    def rep(o): return Matrix([o["repouso"][i * 4:i * 4 + 4] for i in range(4)])
    C = Vector((0, 0.001, 0.2955)); th = math.radians(0.0)
    rot = Matrix.Translation(C) @ Matrix.Rotation(th, 4, 'X') @ Matrix.Translation(-C)
    PED = {"Pedal": Vector((0.116, -0.007, 0.140)), "Pedal.001": Vector((-0.113, 0.009, 0.451))}
    for n, o in PECAS.items():
        m = rep(o)
        if n.startswith(("Crankset", "Dental")): m = rot @ m
        elif n in PED:
            p0 = PED[n]; m = m.copy(); m.translation = m.translation + ((C + Matrix.Rotation(th, 3, 'X') @ (p0 - C)) - p0)
        o.matrix_world = R.matrix_world @ m
bpy.context.view_layer.update()
print("BMX azul em modo", MODO)
