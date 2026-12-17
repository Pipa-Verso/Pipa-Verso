MODO = "pedalar"
# Mostra a bike no modo "parado" (inclinada 6°, pedivela a 90°) ou "pedalar" (religa as ações aprovadas). Não apaga nada.
import bpy, math
from mathutils import Matrix, Vector
MODO = globals().get("MODO", "parado")
raiz = bpy.data.objects["Bike_raiz"]; raiz.rotation_mode = 'XYZ'
pecas = {"Crankset": "pedivela_Crankset_APROVADA", "Pendal_Left": "pedivela_Pendal_Left_APROVADA", "Pendal_R": "pedivela_Pendal_R_APROVADA",
         "Rear_Wheel": "roda_Rear_Wheel_APROVADA", "Front_Wheel": "roda_Front_Wheel_APROVADA"}
if MODO == "pedalar":
    raiz.rotation_euler = (0, 0, 0)
    for n, a in pecas.items():
        o = bpy.data.objects[n]; o.animation_data_create(); o.animation_data.action = bpy.data.actions[a]
        if o.animation_data.action_slot is None and len(o.animation_data.action.slots): o.animation_data.action_slot = o.animation_data.action.slots[0]
else:
    for n in pecas:
        o = bpy.data.objects[n]
        if o.animation_data: o.animation_data.action = None
    CR = bpy.data.objects["Crankset"]; PL = bpy.data.objects["Pendal_Left"]; PR = bpy.data.objects["Pendal_R"]
    th = math.radians(90.0)
    CR.location = (0.0, 0.025, 0.252); CR.rotation_euler = (math.pi / 2 + th, 0.0, 0.0)
    PL.location = (0.085, -0.129, 0.001); PL.rotation_euler = (-th, 0.0, 0.0)
    PR.location = (-0.085, 0.129, -0.001); PR.rotation_euler = (-th, 0.0, 0.0)
    for n in ("Rear_Wheel", "Front_Wheel"): bpy.data.objects[n].rotation_euler = (math.pi / 2, 0, 0)
    raiz.rotation_euler = (0, math.radians(6.0), 0)
bpy.context.view_layer.update()
print("bike em modo", MODO)
