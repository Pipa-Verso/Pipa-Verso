# Exporta para o Unity, sem salvar o .blend: Galinha + Galinha_rig em FBX com as 3 ações APROVADAS (faixas NLA temporárias)
# e as texturas: cor (Image_0), normal (Image_2) e os 3 mapas glTF metálico/rugosidade convertidos para URP (R=metálico, A=suavidade).
import bpy, os, numpy as np
DEST = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Animais\Galinha"
os.makedirs(os.path.join(DEST, "Texturas"), exist_ok=True)
arm = bpy.data.objects["Galinha_rig"]; g = bpy.data.objects["Galinha"]
ad = arm.animation_data; acao_antes = ad.action
CLIPES = {"Andar": "andar_APROVADA", "Bicar": "bicar_APROVADA", "Parada": "parada_APROVADA"}
trilhas = []
for nome, an in CLIPES.items():
    tr = ad.nla_tracks.new(); tr.name = nome; ac = bpy.data.actions[an]
    st = tr.strips.new(nome, int(ac.frame_range[0]), ac); st.name = nome; trilhas.append(tr)
    if ac.use_cyclic:   # ciclo: inclui o quadro de fechamento (= primeiro) para o Unity não pular o último trecho
        st.action_frame_end = ac.frame_range[1] + 1; st.frame_end = st.frame_start + (st.action_frame_end - st.action_frame_start)
    print(nome, an, "quadros", tuple(ac.frame_range))
ad.action = None
bpy.ops.object.select_all(action='DESELECT'); g.hide_set(False); arm.hide_set(False); g.select_set(True); arm.select_set(True); bpy.context.view_layer.objects.active = arm
bpy.context.scene.render.fps = 24
bpy.ops.export_scene.fbx(filepath=os.path.join(DEST, "Galinha.fbx"), use_selection=True, object_types={'ARMATURE', 'MESH'},
    apply_scale_options='FBX_SCALE_ALL', bake_space_transform=False, axis_forward='-Z', axis_up='Y', add_leaf_bones=False,
    primary_bone_axis='Y', secondary_bone_axis='X', armature_nodetype='NULL', use_armature_deform_only=True,
    bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=True, bake_anim_use_all_actions=False,
    bake_anim_force_startend_keying=True, bake_anim_step=1.0, bake_anim_simplify_factor=0.0, path_mode='STRIP', mesh_smooth_type='FACE')
for tr in trilhas: ad.nla_tracks.remove(tr)
ad.action = acao_antes
def salvar(img, nome, conv=None):
    w, h = img.size; px = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)
    if conv: px = conv(px)
    out = bpy.data.images.new("tmp_" + nome, w, h, alpha=True); out.pixels = px.ravel().tolist()
    out.filepath_raw = os.path.join(DEST, "Texturas", nome + ".png"); out.file_format = 'PNG'; out.save(); bpy.data.images.remove(out)
def mr_para_urp(px):
    o = np.zeros_like(px); o[..., 0] = px[..., 2]; o[..., 1] = px[..., 2]; o[..., 2] = px[..., 2]; o[..., 3] = 1.0 - px[..., 1]; return o
I = bpy.data.images
TEXTURAS = False
if TEXTURAS: salvar(I["Image_0"], "Galinha_Cor"); salvar(I["Image_2"], "Galinha_Normal")
for src, nome in (("Image_1", "Galinha_MetalSuave_Corpo"), ("Image_3", "Galinha_MetalSuave_Penas"), ("Image_4", "Galinha_MetalSuave_Pes")):
    px = np.array(I[src].pixels[:], dtype=np.float32).reshape(I[src].size[1], I[src].size[0], 4)
    print(src, "metálico médio %.3f rugosidade média %.3f" % (px[..., 2].mean(), px[..., 1].mean()))
    pass  # metálico/rugosidade do Sketchfab não usados (metal 0 no URP)
print("materiais por slot:", [m.name for m in g.data.materials])
print(sorted(os.listdir(DEST)), sorted(os.listdir(os.path.join(DEST, "Texturas"))))
