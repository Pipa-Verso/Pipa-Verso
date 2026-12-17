import bpy
def vista(tipo='FRONT', objetos=None, sombreamento='MATERIAL'):
    win = bpy.context.window_manager.windows[0]
    area = next(a for a in win.screen.areas if a.type == 'VIEW_3D')
    reg = next(r for r in area.regions if r.type == 'WINDOW')
    area.spaces[0].shading.type = sombreamento
    if sombreamento == 'SOLID':
        area.spaces[0].shading.color_type = 'VERTEX'
    with bpy.context.temp_override(window=win, area=area, region=reg, screen=win.screen):
        bpy.ops.view3d.view_axis(type=tipo)
        bpy.ops.object.select_all(action='DESELECT')
        for o in (objetos or [o for o in bpy.data.objects if o.type == 'MESH']):
            o.select_set(True)
        bpy.ops.view3d.view_selected()
        bpy.ops.object.select_all(action='DESELECT')


def redesenhar():
    win = bpy.context.window_manager.windows[0]
    area = next(a for a in win.screen.areas if a.type == 'VIEW_3D')
    with bpy.context.temp_override(window=win, area=area, screen=win.screen):
        bpy.ops.wm.redraw_timer(type='DRAW_WIN_SWAP', iterations=1)


FOTO = r'C:\Users\Usuário\AppData\Local\Temp\claude\C--Users-Usu-rio-Documents-Pipa-Verse\58f9a34d-ad95-471b-b07b-e68c8df21bdc\scratchpad\foto.png'


def foto(caminho=FOTO, largura=1400, altura=1100):
    """Render da vista 3D fora da tela (funciona com a janela atrás de outras)."""
    cena = bpy.context.scene
    cena.render.resolution_x, cena.render.resolution_y, cena.render.resolution_percentage = largura, altura, 100
    win = bpy.context.window_manager.windows[0]
    area = next(a for a in win.screen.areas if a.type == 'VIEW_3D')
    reg = next(r for r in area.regions if r.type == 'WINDOW')
    with bpy.context.temp_override(window=win, area=area, region=reg, screen=win.screen):
        bpy.ops.render.opengl(view_context=True)
    bpy.data.images['Render Result'].save_render(caminho)
