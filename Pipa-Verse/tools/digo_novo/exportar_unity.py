# Exporta o Digo novo para o Unity (11/10, ordem do Eduardo: "pode levar tudo para o unity"): malha + esqueleto
# (Digo_novo_rig, nomes Mixamo + ArmTwist + dedos) + as ações APROVADAS com os nomes que o jogo pede, num .glb
# (glTFast, Mecanim, como o digo2). Mede a velocidade natural do andar/correr pelo pé de apoio e grava digo_novo.json.
# Nada é alterado nas ações: cada uma vira uma trilha NLA temporária só para a exportação.
import bpy, json, math, os
from mathutils import Vector
SAIDA = r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo/exportado"          # depois copiado para Assets/PipaVerse/Personagens/digo_novo
os.makedirs(SAIDA, exist_ok=True)
R = bpy.data.objects["Digo_novo_rig"]; M = bpy.data.objects["Digo_novo_malha"]; sc = bpy.context.scene
CLIPES = [("andar", "digo_andar_APROVADA"), ("correr", "digo_correr_APROVADA"), ("idle_peso", "digo_parado_APROVADA"),
          ("idle", "digo_parado_APROVADA"), ("acenar", "digo_acenar_APROVADA"), ("falar", "digo_falar_APROVADA"),
          ("comemorar", "digo_comemorar_APROVADA"), ("frustrado", "digo_frustrado_APROVADA"),
          ("pipa_parado", "digo_pipa_parado_APROVADA"), ("puxar_linha", "digo_puxar_linha_APROVADA"),
          ("bmx_pedalar", "digo_pedalar_sentado_bmx_APROVADA"), ("bmx_parado", "digo_parado_bmx_APROVADA"),
          ("bmx_montar", "digo_montar_bmx_APROVADA"), ("tropecar", "digo_tropecar_APROVADA")]
sc.render.fps = 30
# ---- velocidade natural: o pé de apoio desliza para trás na velocidade do passo
for t in list(R.animation_data.nla_tracks): R.animation_data.nla_tracks.remove(t)
for h in list(bpy.app.handlers.frame_change_post):
    if getattr(h, "__name__", "").startswith(("_bmx", "_ref")): bpy.app.handlers.frame_change_post.remove(h)
meta = {}
for nome, acao in (("andar", "digo_andar_APROVADA"), ("correr", "digo_correr_APROVADA")):
    a = bpy.data.actions[acao]; R.animation_data.action = a
    f0, f1 = map(int, a.frame_range); vels = []
    for f in range(f0, f1):
        for L in ("Left", "Right"):
            sc.frame_set(f); p0 = R.matrix_world @ R.pose.bones[f"{L}ToeBase"].head
            sc.frame_set(f + 1); p1 = R.matrix_world @ R.pose.bones[f"{L}ToeBase"].head
            if max(p0.z, p1.z) < 0.06 and p1.y > p0.y: vels.append((p1.y - p0.y) * 30)
    vels.sort(); v = vels[len(vels) // 2] if vels else None
    meta[nome] = {"velocidade_natural": round(v, 3) if v else None}
    print(nome, "velocidade natural %.2f m/s (%d amostras)" % (v or 0, len(vels)))
R.animation_data.action = None
# ---- uma trilha NLA por clipe (nome da trilha = nome do clipe no jogo)
for nome, acao in CLIPES:
    a = bpy.data.actions[acao]; tr = R.animation_data.nla_tracks.new(); tr.name = nome
    st = tr.strips.new(nome, int(a.frame_range[0]), a); st.name = nome
    tr.mute = False
for pb in R.pose.bones: pb.matrix_basis.identity()
bpy.context.view_layer.update()
for o in bpy.context.view_layer.objects: o.select_set(False)
for o in (R, M): o.hide_set(False); o.select_set(True)
bpy.context.view_layer.objects.active = R
area = next(a for w in bpy.context.window_manager.windows for a in w.screen.areas if a.type == 'VIEW_3D')
win = next(w for w in bpy.context.window_manager.windows if area in w.screen.areas[:])
with bpy.context.temp_override(window=win, area=area, active_object=R, selected_objects=[R, M]):
    bpy.ops.export_scene.gltf(filepath=SAIDA + "/digo_novo.glb", export_format='GLB', use_selection=True, export_yup=True,
                              export_animations=True, export_animation_mode='NLA_TRACKS', export_force_sampling=True,
                              export_frame_step=1, export_skins=True, export_all_influences=False, export_def_bones=False,
                              export_image_format='AUTO', export_apply=False)
for t in list(R.animation_data.nla_tracks): R.animation_data.nla_tracks.remove(t)
json.dump(meta, open(SAIDA + "/digo_novo.json", "w"), indent=1)
print("exportado:", os.path.getsize(SAIDA + "/digo_novo.glb") // 1024, "KB;", [c for c, _ in CLIPES])
