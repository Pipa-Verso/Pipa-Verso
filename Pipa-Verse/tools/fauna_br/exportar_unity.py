# Exporta capivara, quati, tatu e gambá (só ações *_APROVADA) para o Unity, como o gato: <Bicho>.fbx com clipes em faixas NLA
# temporárias (ciclos com quadro de fechamento) + texturas dos materiais em Texturas/. Não salva o .blend.
import bpy, os
BASE = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Animais"
BICHOS = {
    "Capivara": {"Andar": ("cap_andar_APROVADA", True), "Parado": ("cap_parado_APROVADA", True), "Comer": ("cap_comer_APROVADA", False),
                 "Deitar": ("cap_deitar_APROVADA", False), "Deitado": ("cap_deitado_APROVADA", True), "Levantar": ("cap_levantar", False)},
    "Quati": {"Andar": ("qt_andar_APROVADA", True), "Parado": ("qt_parado_APROVADA", True), "Fucar": ("qt_fucar_APROVADA", False)},
    "Tatu": {"Andar": ("tt_andar_APROVADA", True), "Parado": ("tt_parado_APROVADA", True), "Cavar": ("tt_cavar_APROVADA", False)},
    "Gamba": {"Andar": ("gb_andar_APROVADA", True), "Parado": ("gb_parado_APROVADA", True), "Cheirar": ("gb_cheirar_APROVADA", False)},
}
sc = bpy.context.scene; sc.render.fps = 24
if bpy.context.screen and bpy.context.screen.is_animation_playing: bpy.ops.screen.animation_cancel(restore_frame=False)
# Levantar da capivara = deitar ao contrário
src = bpy.data.actions["cap_deitar_APROVADA"]; arm = bpy.data.objects["Capivara_rig"]
if "cap_levantar" not in bpy.data.actions:
    a0, a1 = int(src.frame_range[0]), int(src.frame_range[1]); arm.animation_data.action = src; Q = []
    for f in range(a0, a1 + 1):
        sc.frame_set(f); Q.append({pb.name: (pb.rotation_quaternion.copy(), pb.location.copy()) for pb in arm.pose.bones})
    rev = bpy.data.actions.new("cap_levantar"); arm.animation_data.action = rev
    for i, L in enumerate(reversed(Q)):
        for pb in arm.pose.bones:
            q, l = L[pb.name]; pb.rotation_mode = 'QUATERNION'; pb.rotation_quaternion = q; pb.location = l
            pb.keyframe_insert("rotation_quaternion", frame=i); pb.keyframe_insert("location", frame=i)
    rev.use_fake_user = True; rev.use_frame_range = True; rev.frame_start = 0; rev.frame_end = a1 - a0
relato = {}
for bicho, clipes in BICHOS.items():
    DEST = os.path.join(BASE, bicho); os.makedirs(os.path.join(DEST, "Texturas"), exist_ok=True)
    arm = bpy.data.objects[bicho + "_rig"]; g = bpy.data.objects[bicho]
    for c in bpy.data.collections:
        if c.name == bicho + "_jogo": c.hide_viewport = False
    ad = arm.animation_data; antes = ad.action
    for tr in list(ad.nla_tracks): ad.nla_tracks.remove(tr)
    trilhas = []; info = []
    for nome, (an, ciclo) in clipes.items():
        ac = bpy.data.actions[an]; ac.use_cyclic = ciclo; tr = ad.nla_tracks.new(); tr.name = nome
        st = tr.strips.new(nome, int(ac.frame_range[0]), ac); st.name = nome
        if ciclo: st.action_frame_end = ac.frame_range[1] + 1; st.frame_end = st.frame_start + (st.action_frame_end - st.action_frame_start)
        trilhas.append(tr); info.append(f"{nome} ({int(ac.frame_range[1] - ac.frame_range[0]) + (1 if ciclo else 0)} q{', ciclo' if ciclo else ''})")
    ad.action = None
    bpy.ops.object.select_all(action='DESELECT')
    for o in (g, arm): o.hide_set(False); o.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.fbx(filepath=os.path.join(DEST, bicho + ".fbx"), use_selection=True, object_types={'ARMATURE', 'MESH'},
        apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', add_leaf_bones=False, primary_bone_axis='Y', secondary_bone_axis='X',
        armature_nodetype='NULL', use_armature_deform_only=True, bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=True,
        bake_anim_use_all_actions=False, bake_anim_force_startend_keying=True, bake_anim_step=1.0, bake_anim_simplify_factor=0.0, path_mode='STRIP', mesh_smooth_type='FACE')
    for tr in trilhas: ad.nla_tracks.remove(tr)
    ad.action = antes
    tex = []
    for m in g.data.materials:
        if not m or not m.use_nodes: continue
        for n in m.node_tree.nodes:
            if n.type == 'TEX_IMAGE' and n.image:
                lk = n.outputs[0].links; nd = lk[0].to_node if lk else None; so = lk[0].to_socket.name if lk else ""
                if nd and nd.type == 'NORMAL_MAP': papel = "Normal"
                elif nd and nd.type in ('SEPARATE_COLOR', 'SEPRGB'): papel = "MetalRugosidade"
                elif "Emission" in so: papel = "Emissao"
                else: papel = "Cor"
                nome = f"{bicho}_{m.name}_{papel}".replace(".", "_").replace(" ", "_")
                c = n.image.copy(); c.filepath_raw = os.path.join(DEST, "Texturas", nome + ".png"); c.file_format = 'PNG'; c.save(); bpy.data.images.remove(c)
                tex.append(f"{nome}.png (material {m.name}, {papel})")
    relato[bicho] = (info, tex)
    print(bicho, "| clipes:", info, "| texturas:", tex)
for c in bpy.data.collections: c.hide_viewport = (c.name != "Jaguar")
