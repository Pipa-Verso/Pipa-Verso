# Cinco capturas limpas do MESMO modelo (geral de cima + quatro cantos), como pede o HTML da Arena.
# Salva em cenarios/Mapa Relo City/Arena Relo/capturas/. Deixa o viewport na vista geral no fim.
import bpy, os, sys, importlib
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\arena")
import arena_lib as L; importlib.reload(L)
PASTA = r"D:\Pipa Verse\Pipa-Verse\cenarios\Mapa Relo City\Arena Relo\capturas"
os.makedirs(PASTA, exist_ok=True)
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            a.spaces[0].overlay.show_overlays = False
            a.spaces[0].show_gizmo = False
VISTAS = [
    ("1_geral_implantacao", (0, -40, 0), 215, 57, 0),
    ("2_canto_fundo_esquerdo_arquibancada", (-15, -5, 4), 120, 66, -135),
    ("3_canto_fundo_direito_arquibancada", (15, -5, 4), 120, 66, 135),
    ("4_canto_frente_esquerda_equipes", (-95, -80, 0), 95, 55, -45),
    ("5_canto_frente_direita_apoio", (95, -80, 0), 95, 55, 45),
]
for nome, loc, dist, rx, rz in VISTAS:
    L.enquadrar(loc, dist, rx, rz)
    L.foto(os.path.join(PASTA, nome + ".png"))
    print("captura", nome)
L.enquadrar((0, -40, 0), 215, 57, 0)
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            a.spaces[0].overlay.show_overlays = True
            a.spaces[0].show_gizmo = True
