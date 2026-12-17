# 18/10/2026: fotos de conferência das pipas impermeáveis (render.opengl view_context; o F12 sai em branco).
# Cada foto roda num timer separado, com espera, para o viewport acabar de acumular as amostras.
import bpy, os, math
from mathutils import Vector
FOTOS = "D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/pipa/impermeavel/fotos"
os.makedirs(FOTOS, exist_ok=True)
sc = bpy.context.scene; cam = bpy.data.objects["Cam_foto"]; cd = cam.data
LISTA = globals().get("LISTA") or []
def area3d():
    for w in bpy.context.window_manager.windows:
        for a in w.screen.areas:
            if a.type == 'VIEW_3D': return w, a
def posicionar(pos, alvo, lente):
    cam.location = Vector(pos); cam.rotation_euler = (Vector(alvo) - cam.location).to_track_quat('-Z', 'Y').to_euler()
    cd.lens = lente; cd.clip_start = 0.005
    w, a = area3d(); sp = a.spaces[0]
    sp.region_3d.view_perspective = 'CAMERA'; sp.shading.type = 'MATERIAL'
    sp.shading.use_scene_lights = True; sp.shading.use_scene_world = True; sp.overlay.show_overlays = False
    a.tag_redraw()
def clicar(nome):
    w, a = area3d()
    sc.render.filepath = f"{FOTOS}/{nome}.png"
    with bpy.context.temp_override(window=w, area=a, region=[r for r in a.regions if r.type == 'WINDOW'][0]):
        bpy.ops.render.opengl(write_still=True, view_context=True)
    print("foto", nome)
fila = list(LISTA)
def passo():
    if not fila: return None
    nome, pos, alvo, lente, estado = fila[0]
    if estado == 0:
        posicionar(pos, alvo, lente); fila[0] = (nome, pos, alvo, lente, 1); return 3.0
    clicar(nome); fila.pop(0)
    if not fila:
        open(FOTOS + "/_pronto.txt", "w").write("ok")
        return None
    return 0.5
if os.path.exists(FOTOS + "/_pronto.txt"): os.remove(FOTOS + "/_pronto.txt")
bpy.app.timers.register(passo, first_interval=0.5)
