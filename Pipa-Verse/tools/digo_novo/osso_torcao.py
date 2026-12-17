# Osso de TORÇÃO no braço (11/10): LeftArmTwist/RightArmTwist (filho do Arm, mesma posição e eixo). O Arm só aponta (sem girar)
# e o Twist leva o giro do braço; os pesos do braço passam aos poucos do Arm (ombro) para o Twist (cotovelo), então a manga
# não torce no ombro. Nas ações que não mexem no Twist a malha fica IDÊNTICA (conferido abaixo).
import bpy, numpy as np
R = bpy.data.objects["Digo_novo_rig"]; M = bpy.data.objects["Digo_novo_malha"]; me = M.data; nv = len(me.vertices); sc = bpy.context.scene
area = next(a for w in bpy.context.window_manager.windows for a in w.screen.areas if a.type == 'VIEW_3D')
win = next(w for w in bpy.context.window_manager.windows if area in w.screen.areas[:])
bpy.ops.wm.save_as_mainfile(filepath=r"D:/Pipa Verse/Pipa-Verse/Animacoes/Blender/digo_novo_antes_osso_torcao_2026-10-11.blend", copy=True)
def coords():
    ev = M.evaluated_get(bpy.context.evaluated_depsgraph_get()); m = ev.to_mesh(); a = np.empty(nv * 3); m.vertices.foreach_get("co", a); ev.to_mesh_clear(); return a.reshape(-1, 3)
ACOES = ["digo_andar_APROVADA", "digo_correr_APROVADA", "digo_acenar_APROVADA", "digo_falar_APROVADA", "digo_comemorar_APROVADA"]
act0 = R.animation_data.action
ref = {}
for nome in ACOES:
    R.animation_data.action = bpy.data.actions[nome]
    for f in (1, 9, 17, 25):
        sc.frame_set(f); ref[(nome, f)] = coords()
if "LeftArmTwist" not in R.data.bones:
    for o in bpy.context.view_layer.objects: o.select_set(False)
    R.hide_set(False); R.select_set(True); bpy.context.view_layer.objects.active = R
    with bpy.context.temp_override(window=win, area=area, active_object=R, object=R):
        bpy.ops.object.mode_set(mode='EDIT')
        eb = R.data.edit_bones
        for L in ("Left", "Right"):
            a = eb[f"{L}Arm"]; t = eb.new(f"{L}ArmTwist")
            t.head = a.head.copy(); t.tail = a.tail.copy(); t.roll = a.roll; t.parent = a; t.use_connect = False; t.use_deform = True
        bpy.ops.object.mode_set(mode='OBJECT')
for pb in R.pose.bones: pb.rotation_mode = 'QUATERNION'
# pesos: Arm → Twist ao longo do braço (0 no ombro, 1 perto do cotovelo)
co = np.empty(nv * 3); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3); W_ = np.array(M.matrix_world); co = co @ W_[:3, :3].T + W_[:3, 3]
mw = R.matrix_world
for L in ("Left", "Right"):
    ga = M.vertex_groups[f"{L}Arm"]; gt = M.vertex_groups.get(f"{L}ArmTwist") or M.vertex_groups.new(name=f"{L}ArmTwist")
    h = np.array(mw @ R.data.bones[f"{L}Arm"].head_local); tl = np.array(mw @ R.data.bones[f"{L}Arm"].tail_local); ax = tl - h; Lb = np.linalg.norm(ax); ax /= Lb
    idx = []; wa = []
    for v in me.vertices:
        for g in v.groups:
            if g.group == ga.index and g.weight > 0: idx.append(v.index); wa.append(g.weight)
    idx = np.array(idx); wa = np.array(wa)
    t = ((co[idx] - h) @ ax) / Lb; s = np.clip((t - 0.15) / 0.70, 0, 1); s = s * s * (3 - 2 * s)
    wt = wa * s; wn = wa - wt
    ga.remove(idx.tolist()); gt.remove(idx.tolist())
    for arr, g in ((wn, ga), (wt, gt)):
        ok = arr > 0.002; ids = idx[ok]; ws = np.round(arr[ok], 3)
        for val in np.unique(ws): g.add(ids[ws == val].tolist(), float(val), 'REPLACE')
    print(L, "vértices do braço divididos:", len(idx), "no twist (>0.5):", int((s > 0.5).sum()))
pior = 0.0
for (nome, f), c0 in ref.items():
    R.animation_data.action = bpy.data.actions[nome]; sc.frame_set(f); pior = max(pior, float(np.abs(coords() - c0).max()))
print("diferença máxima da malha nas ações aprovadas (mm):", round(pior * 1000, 4))
R.animation_data.action = act0
