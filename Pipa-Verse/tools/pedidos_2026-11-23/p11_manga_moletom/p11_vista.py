# P11 (25/11/2026) — roda DENTRO do Blender ao vivo: enquadra a janela 3D e grava a captura da JANELA do Blender (não render).
# vista(nome_png, alvo(x,y,z), dist, de=(dx,dy,dz) direção de onde a câmera olha (da câmera para o alvo = -de), visiveis=[objetos])
import bpy, os
from mathutils import Vector
EVID = r"D:\Pipa Verse\Pipa-Verse\production\qa\evidence\pedidos_2026-11-23\p11_manga_moletom"
os.makedirs(EVID, exist_ok=True)


def area3d():
    w = bpy.context.window_manager.windows[0]
    a = max((x for x in w.screen.areas if x.type == 'VIEW_3D'), key=lambda x: x.width * x.height)
    return w, a


def so_visiveis(nomes):
    for o in bpy.data.objects:
        try: o.hide_set(o.name not in nomes)
        except RuntimeError: pass


def vista(png, alvo, dist, de, visiveis=None, orto=True, arame=False, sel=None):
    w, a = area3d(); sp = a.spaces.active; rv = sp.region_3d
    if visiveis is not None: so_visiveis(visiveis)
    rv.view_perspective = 'ORTHO' if orto else 'PERSP'
    d = Vector(de).normalized()                       # da cena para a câmera
    cima = Vector((0, 0, 1)) if abs(d.z) < 0.95 else Vector((0, 1, 0))
    rv.view_rotation = d.to_track_quat('Z', 'Y') if abs(d.z) >= 0.95 else (d.to_track_quat('Z', 'Y'))
    # to_track_quat('Z','Y') põe +Z da vista em d e Y para cima do mundo quando possível
    rv.view_location = Vector(alvo); rv.view_distance = dist
    sp.shading.type = 'SOLID'; sp.shading.light = 'STUDIO'; sp.shading.color_type = 'OBJECT'
    sp.overlay.show_overlays = True; sp.overlay.show_wireframes = arame; sp.overlay.wireframe_threshold = 1.0
    sp.overlay.show_floor = False; sp.overlay.show_axis_x = False; sp.overlay.show_axis_y = False; sp.overlay.show_cursor = False
    sp.overlay.show_object_origins = False; sp.overlay.show_extras = False; sp.overlay.show_bones = False
    for o in bpy.context.view_layer.objects: o.select_set(False)
    if sel:
        for n in sel: bpy.data.objects[n].select_set(True)
    a.tag_redraw()
    bpy.ops.wm.redraw_timer(type='DRAW_WIN_SWAP', iterations=2)
    if png:
        reg = [r for r in a.regions if r.type == 'WINDOW'][0]
        with bpy.context.temp_override(window=w, area=a, region=reg):
            bpy.ops.screen.screenshot_area(filepath=os.path.join(EVID, png))
    return os.path.join(EVID, png) if png else None
