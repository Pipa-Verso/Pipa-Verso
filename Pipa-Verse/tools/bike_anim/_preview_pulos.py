# Prévia "rodada_pulos": as 4 ações em sequência (10 q parados entre elas), bike e cenário idem; deixa tocando.
import bpy
from mathutils import Vector
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; BR = bpy.data.objects["BMX_Azul"]
SEQ = [("bmx_pulo_rampa", "Rampa"), ("bmx_aterrissagem", None), ("bmx_subir_meio_fio", "MeioFio"), ("bmx_descer_meio_fio", "MeioFio_descer")]
for nome in ("rodada_pulos", "rodada_pulos_bike"):
    a = bpy.data.actions.get(nome)
    if a: bpy.data.actions.remove(a)
prev = bpy.data.actions.new("rodada_pulos"); prev.use_fake_user = True
prevb = bpy.data.actions.new("rodada_pulos_bike"); prevb.use_fake_user = True
CEN = {n: bpy.data.objects[n] for n in ("Rampa", "MeioFio", "MeioFio_descer")}
for o in CEN.values():
    if o.animation_data: o.animation_data_clear()
    o.hide_set(False)
quadro = 0; marcas = []
for nome, cen in SEQ:
    act = bpy.data.actions[nome]; actb = bpy.data.actions[nome + "_bike"]
    n = int(act.frame_range[1]) + 1
    G.animation_data.action = act; BR.animation_data.action = actb
    dados = []
    for f in range(n):
        sc.frame_set(f); bpy.context.view_layer.update()
        dados.append(({pb.name: (pb.location.copy(), pb.rotation_quaternion.copy(), pb.rotation_euler.copy(), pb.rotation_mode) for pb in G.pose.bones}, BR.location.copy(), BR.rotation_euler.copy()))
    marcas.append((nome, quadro, quadro + n - 1))
    G.animation_data.action = prev; BR.animation_data.action = prevb
    for f, (bones, loc, rot) in enumerate(dados + [dados[-1]] * 10):
        for pb in G.pose.bones:
            if pb.name.endswith("Bind"): continue
            l, q, e, m = bones[pb.name]; pb.location = l; pb.rotation_quaternion = q; pb.rotation_euler = e
            pb.keyframe_insert("location", frame=quadro + f)
            pb.keyframe_insert("rotation_quaternion" if m == 'QUATERNION' else "rotation_euler", frame=quadro + f)
        BR.location = loc; BR.rotation_euler = rot; BR.keyframe_insert("location", frame=quadro + f); BR.keyframe_insert("rotation_euler", frame=quadro + f)
    for n2, o in CEN.items():
        o.hide_viewport = (n2 != cen); o.keyframe_insert("hide_viewport", frame=quadro)
    quadro += n + 10
sc.frame_start = 0; sc.frame_end = quadro - 1; sc.render.fps = 30; sc.frame_set(0)
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            sp = a.spaces.active; sp.overlay.show_overlays = True; sp.shading.type = 'SOLID'; rv = sp.region_3d
            rv.view_location = (G.matrix_world @ G.pose.bones['Hips'].head) + Vector((0, -0.2, 0.1)); rv.view_distance = 4.2
            rv.view_rotation = Vector((0.55, -0.8, 0.25)).normalized().to_track_quat('Z', 'Y')
            with bpy.context.temp_override(window=w, area=a):
                if not bpy.context.screen.is_animation_playing: bpy.ops.screen.animation_play()
            break
bpy.ops.wm.save_mainfile()
print("rodada_pulos:", marcas, "total", quadro, "q; salvo")
