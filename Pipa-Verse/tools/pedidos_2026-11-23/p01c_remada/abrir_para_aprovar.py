# P01c 24/11/2026 — chamado por ABRIR_PARA_APROVAR.bat. Com o arquivo de aprovação já aberto (Blender AO VIVO, com janela),
# deixa a tela como no print janela_blender_parada.png: ação xl_remar_v2 (+ shape), linha do tempo 0–41, quadro 32, avatar
# calçado, vista nos pés, PARADO. NÃO salva nada e não altera nenhuma ação: só escolhe o que aparece na tela.
import bpy
from mathutils import Vector


def _arrumar():
    try:
        assert bpy.data.filepath.replace("\\", "/").endswith("Animacoes/Blender/APROVAR_skate_remada_2026-11-23.blend"), bpy.data.filepath
        G = bpy.data.objects['Genies']; SK = bpy.data.objects['Skate']; sc = bpy.context.scene; P = G.pose.bones
        if bpy.context.screen and bpy.context.screen.is_animation_playing: bpy.ops.screen.animation_cancel(restore_frame=False)
        a = bpy.data.actions["xl_remar_v2"]; s = bpy.data.actions["xl_remar_v2_skate"]
        if G.animation_data.action != a: G.animation_data.action = a
        if G.animation_data.action_slot is None and a.slots: G.animation_data.action_slot = a.slots[0]
        if SK.animation_data.action != s: SK.animation_data.action = s
        if SK.animation_data.action_slot is None and s.slots: SK.animation_data.action_slot = s.slots[0]
        mk = bpy.data.objects['Default'].modifiers.get('P01c_mascara')
        if mk and not mk.show_viewport: mk.show_viewport = True
        t = bpy.data.objects['Tenis_P01c']
        if t.hide_get(): t.hide_set(False)
        sc.frame_start = 0; sc.frame_end = 41; sc.frame_set(32); bpy.context.view_layer.update()
        w = bpy.context.window_manager.windows[0]; area = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; rv = area.spaces.active.region_3d
        c = sum(((G.matrix_world @ P[b].head) for b in ("LeftToeBase", "RightToeBase", "LeftFoot", "RightFoot")), Vector((0, 0, 0))) / 4
        rv.view_location = c; rv.view_distance = 0.75; rv.view_perspective = 'PERSP'
        rv.view_rotation = Vector((0.12, -1, 0.5)).normalized().to_track_quat('Z', 'Y')
        area.spaces.active.overlay.show_overlays = True; area.tag_redraw()
        print("P01c ABRIR_PARA_APROVAR: pronto |", G.animation_data.action.name, "| quadro", sc.frame_current, "| tênis visível", not t.hide_get(), "| nada foi salvo")
    except Exception as e:
        print("P01c ABRIR_PARA_APROVAR: ERRO", repr(e))
    return None


bpy.app.timers.register(_arrumar, first_interval=2.0)
