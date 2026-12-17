# Abre a vitrine (cópia Conjuntos_Ali_VITRINE.blend) só para o Eduardo olhar: só a coleção VITRINE visível, vista enquadrada.
import bpy
from mathutils import Vector, Euler
def arrumar():
    for lc in bpy.context.view_layer.layer_collection.children:
        lc.exclude = lc.name != 'VITRINE'
    v = bpy.data.collections['VITRINE']; v.hide_viewport = False
    for o in v.objects: o.hide_set(False); o.hide_viewport = False
    for w in bpy.context.window_manager.windows:
        for a in w.screen.areas:
            if a.type != 'VIEW_3D': continue
            s = a.spaces[0]; s.shading.type = 'MATERIAL'; s.overlay.show_extras = False; r = s.region_3d
            r.view_perspective = 'PERSP'; r.view_location = Vector((11.9, 3.0, 0.9)); r.view_distance = 24
            r.view_rotation = Euler((1.25, 0, 0)).to_quaternion()
    return None
bpy.app.timers.register(arrumar, first_interval=2.0)
