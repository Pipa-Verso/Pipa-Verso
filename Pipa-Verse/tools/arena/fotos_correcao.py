# Fotos das duas correções: galpões do pátio (pilares no telhado) e plataformas (guaritas dentro, escadas frente a frente)
import bpy, sys, os
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\arena")
import arena_lib as L
D = r"D:\Pipa Verse\Pipa-Verse\tools\arena\fila_blender"
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D': a.spaces[0].overlay.show_overlays = False
VISTAS = [("c_galpao_D", (-104, -88, 2.5), 26, 80, -80), ("c_galpao_A", (-138, -104, 2.5), 24, 78, 170),
          ("c_galpao_BC", (-128, -35, 2.5), 32, 76, 20), ("c_plataformas", (0, 0, 3), 85, 50, 90),
          ("c_plat_frente", (0, -42, 4), 34, 55, 160), ("c_plat_fundo", (0, 45, 5), 30, 55, 20)]
for n, loc, dist, rx, rz in VISTAS:
    L.enquadrar(loc, dist, rx, rz); L.foto(os.path.join(D, n + ".png")); print(n)
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D': a.spaces[0].overlay.show_overlays = True
L.enquadrar((0, 0, 3), 85, 50, 90)
