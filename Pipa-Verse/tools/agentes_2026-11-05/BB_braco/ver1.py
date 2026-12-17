VER_ARQ = "dedos4.json"
exec(open("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/BB_braco/hold_lib.py", encoding="utf-8").read())
exec(open(BB + "/cima_lib.py", encoding="utf-8").read())
import sys
XD = json.load(open(BB + "/" + VER_ARQ)); REL_C = None
corpo3(0); REL_C = rel_cima(XD)
v = dict(dist=0.24, desce=0.12, lat=0.03, yaw=0, pitch=0, cot_fora=0.25, cot_baixo=0.3)
Mf, e = montar_c(0, v); foto.animation_data.action = None; foto.rotation_mode = 'XYZ'; foto.matrix_world = Mf
print(nota_c(v, True)[1])
h = P(M_ + "Hand"); print("hand", h, "olhos", olhos())
for a in bpy.context.screen.areas:
    if a.type == 'VIEW_3D':
        r3 = a.spaces[0].region_3d; r3.view_location = Mf.translation * 0.5 + h * 0.5; r3.view_distance = 0.45
        r3.view_rotation = (Matrix((-L, U, -F)).transposed()).to_quaternion() if False else r3.view_rotation
