# Exporta a onça (jaguar, só ações jg_*_APROVADA) para o Unity, como os outros bichos: Onca.fbx (armadura + 4 malhas) com clipes em
# faixas NLA temporárias (ciclos com quadro de fechamento) + texturas em Texturas/. Cria jg_levantar (deitar ao contrário).
import bpy, os, re
DEST = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Animais\Onca"
CLIPES = {"Parado": ("jg_parado_a_APROVADA", True), "Espreguicar": ("jg_espreguicar_APROVADA", False), "Lamber": ("jg_parado_b_APROVADA", False),
          "Andar": ("jg_andar_APROVADA", True), "Deitar": ("jg_deitar_APROVADA", False), "Deitado": ("jg_deitado_APROVADA", True),
          "Levantar": ("jg_levantar", False), "Rolar": ("jg_rolar_APROVADA", False), "DeLado": ("jg_de_lado_APROVADA", True),
          "Desrolar": ("jg_desrolar_APROVADA", False), "Encarar": ("jg_encarar_APROVADA", False)}
sc = bpy.context.scene; sc.render.fps = 24
if bpy.context.screen and bpy.context.screen.is_animation_playing: bpy.ops.screen.animation_cancel(restore_frame=False)
col = bpy.data.collections["Jaguar"]; arm = [o for o in col.all_objects if o.type == 'ARMATURE'][0]
malhas = [o for o in col.all_objects if o.type == 'MESH' and o.parent == arm]
ad = arm.animation_data; antes = ad.action
for c in bpy.data.collections: c.hide_viewport = (c.name != "Jaguar")
# Levantar = deitar ao contrário (com escala, por causa do group1_04)
if "jg_levantar" not in bpy.data.actions:
    src = bpy.data.actions["jg_deitar_APROVADA"]; a0, a1 = int(src.frame_range[0]), int(src.frame_range[1]); ad.action = src; Q = []
    for f in range(a0, a1 + 1):
        sc.frame_set(f); Q.append({pb.name: (pb.rotation_quaternion.copy(), pb.location.copy(), pb.scale.copy()) for pb in arm.pose.bones})
    rev = bpy.data.actions.new("jg_levantar"); ad.action = rev
    for i, L in enumerate(reversed(Q)):
        for pb in arm.pose.bones:
            q, l, s = L[pb.name]; pb.rotation_mode = 'QUATERNION'; pb.rotation_quaternion = q; pb.location = l; pb.scale = s
            pb.keyframe_insert("rotation_quaternion", frame=i); pb.keyframe_insert("location", frame=i); pb.keyframe_insert("scale", frame=i)
    rev.use_fake_user = True; rev.use_frame_range = True; rev.frame_start = 0; rev.frame_end = a1 - a0
os.makedirs(os.path.join(DEST, "Texturas"), exist_ok=True)
for tr in list(ad.nla_tracks): ad.nla_tracks.remove(tr)
trilhas = []; info = []
for nome, (an, ciclo) in CLIPES.items():
    ac = bpy.data.actions[an]; ac.use_cyclic = ciclo; tr = ad.nla_tracks.new(); tr.name = nome
    st = tr.strips.new(nome, int(ac.frame_range[0]), ac); st.name = nome
    if ciclo: st.action_frame_end = ac.frame_range[1] + 1; st.frame_end = st.frame_start + (st.action_frame_end - st.action_frame_start)
    trilhas.append(tr); info.append(f"{nome} ({int(ac.frame_range[1] - ac.frame_range[0]) + (1 if ciclo else 0)} q{', ciclo' if ciclo else ''})")
ad.action = None
oculto = arm.hide_get()
bpy.ops.object.select_all(action='DESELECT')
for o in [arm] + malhas: o.hide_set(False); o.select_set(True)
bpy.context.view_layer.objects.active = arm
bpy.ops.export_scene.fbx(filepath=os.path.join(DEST, "Onca.fbx"), use_selection=True, object_types={'ARMATURE', 'MESH'},
    apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', add_leaf_bones=False, primary_bone_axis='Y', secondary_bone_axis='X',
    armature_nodetype='NULL', use_armature_deform_only=True, bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=True,
    bake_anim_use_all_actions=False, bake_anim_force_startend_keying=True, bake_anim_step=1.0, bake_anim_simplify_factor=0.0, path_mode='STRIP', mesh_smooth_type='FACE')
for tr in trilhas: ad.nla_tracks.remove(tr)
ad.action = antes; arm.hide_set(oculto)
tex = []; vistos = set()
for g in malhas:
    for m in g.data.materials:
        if not m or not m.use_nodes: continue
        base = re.sub(r"\.\d+$", "", m.name)
        for n in m.node_tree.nodes:
            if n.type == 'TEX_IMAGE' and n.image:
                lk = n.outputs[0].links; nd = lk[0].to_node if lk else None; so = lk[0].to_socket.name if lk else ""
                if nd and nd.type == 'NORMAL_MAP': papel = "Normal"
                elif nd and nd.type in ('SEPARATE_COLOR', 'SEPRGB'): papel = "MetalRugosidade"
                elif "Emission" in so: papel = "Emissao"
                elif "Alpha" in so: papel = "Alfa"
                elif "Roughness" in so: papel = "Rugosidade"
                else: papel = "Cor"
                nome = f"Onca_{base}_{papel}".replace(" ", "_")
                if nome in vistos: continue
                vistos.add(nome)
                c = n.image.copy(); c.filepath_raw = os.path.join(DEST, "Texturas", nome + ".png"); c.file_format = 'PNG'; c.save(); bpy.data.images.remove(c)
                tex.append(f"{nome}.png ({m.name} → {so})")
print("Onca | malhas:", [o.name for o in malhas], "| clipes:", info)
print("texturas:", tex)
