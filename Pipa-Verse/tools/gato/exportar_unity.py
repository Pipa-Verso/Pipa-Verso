# Exporta para o Unity (sem salvar o .blend): Gato + olhos + Gato_rig em FBX com 9 clipes (faixas NLA temporárias; ciclos com quadro de fechamento)
# e as texturas: 4 pelagens, normal do pelo, íris original e azul.
import bpy, os, shutil, numpy as np
DEST = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Animais\Gato"
os.makedirs(os.path.join(DEST, "Texturas"), exist_ok=True)
arm = bpy.data.objects["Gato_rig"]; objs = [bpy.data.objects[n] for n in ("Gato", "Olho_E", "Olho_D")]
ad = arm.animation_data; antes = ad.action
CLIPES = {"Andar": "andar_APROVADA", "Parado": "parado_APROVADA", "Sentar": "sentar_APROVADA", "Sentado": "sentado_APROVADA",
          "Levantar": "levantar", "Deitar": "deitar_APROVADA", "Deitado": "deitado_APROVADA", "LevantarDeitado": "levantar_deitado", "Correr": "correr_APROVADA"}
for tr in list(ad.nla_tracks): ad.nla_tracks.remove(tr)
trilhas = []
for nome, an in CLIPES.items():
    ac = bpy.data.actions[an]; tr = ad.nla_tracks.new(); tr.name = nome
    st = tr.strips.new(nome, int(ac.frame_range[0]), ac); st.name = nome
    if ac.use_cyclic: st.action_frame_end = ac.frame_range[1] + 1; st.frame_end = st.frame_start + (st.action_frame_end - st.action_frame_start)
    trilhas.append(tr); print(nome, an, tuple(ac.frame_range), "ciclo" if ac.use_cyclic else "")
ad.action = None
bpy.ops.object.select_all(action='DESELECT')
for o in objs + [arm]: o.hide_set(False); o.select_set(True)
bpy.context.view_layer.objects.active = arm; bpy.context.scene.render.fps = 24
bpy.ops.export_scene.fbx(filepath=os.path.join(DEST, "Gato.fbx"), use_selection=True, object_types={'ARMATURE', 'MESH'},
    apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', add_leaf_bones=False, primary_bone_axis='Y', secondary_bone_axis='X',
    armature_nodetype='NULL', use_armature_deform_only=True, bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=True,
    bake_anim_use_all_actions=False, bake_anim_force_startend_keying=True, bake_anim_step=1.0, bake_anim_simplify_factor=0.0, path_mode='STRIP', mesh_smooth_type='FACE')
for tr in trilhas: ad.nla_tracks.remove(tr)
ad.action = antes
T = r"D:\Pipa Verse\Pipa-Verse\tools\gato\texturas"
for f in ("Gato_Laranjado.png", "Gato_Branco.png", "Gato_Preto.png", "Gato_Siames.png", "Olho_Azul.png"): shutil.copy(os.path.join(T, f), os.path.join(DEST, "Texturas", f))
for src, nome in (("Image_3", "Gato_Normal"), ("Image_0", "Olho_Original")):
    im = bpy.data.images[src]; c = im.copy(); c.filepath_raw = os.path.join(DEST, "Texturas", nome + ".png"); c.file_format = 'PNG'; c.save(); bpy.data.images.remove(c)
print("materiais:", {o.name: [m.name for m in o.data.materials] for o in objs})
print(sorted(os.listdir(DEST)), sorted(os.listdir(os.path.join(DEST, "Texturas"))))
