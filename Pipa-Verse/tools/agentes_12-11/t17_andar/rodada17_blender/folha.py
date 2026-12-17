# t17 rodada17 — fotos ANTES × DEPOIS (mesma câmera, chão z = 0, tênis do jogo) dos quadros-chave de cada clipe → fotos/<clipe>_<q>_<A|D>.png
import bpy, math, os
from mathutils import Vector
exec(open(r"D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t17_andar/rodada17_blender/lib.py", encoding="utf-8").read())
sc.render.fps = 30
P = r"D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t17_andar/rodada17_blender/fotos/"
os.makedirs(P, exist_ok=True)
QUADROS = {'cadeira_sentar': [0, 8, 16, 22], 'cadeira_sentado': [0, 60], 'cadeira_levantar': [34, 40, 48, 54],
           'pegar_chao': [0, 32, 61, 80], 'reacao_cambalear': [0, 6, 12, 22], 'reacao_cair': [8, 17, 30, 45],
           'reacao_levantar': [0, 10, 30, 41]}
NOMES = FOLHA if 'FOLHA' in globals() else list(QUADROS)
cam = bpy.data.objects.get('Cam_foto')
if cam is None:
    cd = bpy.data.cameras.new('Cam_foto'); cam = bpy.data.objects.new('Cam_foto', cd); sc.collection.objects.link(cam)
cam.data.lens = 50; cam.data.clip_start = 0.01
sc.camera = cam; sc.render.resolution_x, sc.render.resolution_y = 760, 520; sc.render.resolution_percentage = 100
sc.render.image_settings.file_format = 'PNG'
for o in bpy.data.collections['FBX_originais'].objects: o.hide_set(True)
chao = bpy.data.objects['Chao_xadrez']; chao.hide_set(True)
area = [a for a in bpy.context.screen.areas if a.type == 'VIEW_3D'][0]
reg = [r for r in area.regions if r.type == 'WINDOW'][0]
area.spaces[0].region_3d.view_perspective = 'CAMERA'
area.spaces[0].shading.type = 'SOLID'
area.spaces[0].overlay.show_overlays = False
feitos = []
for n in NOMES:
    for f in QUADROS[n]:
        # enquadramento pela pose ANTES: pés (ou corpo deitado), de lado, câmera rente ao chão
        G.animation_data.action = bpy.data.actions[n + '_ANTES']; sc.frame_set(f); bpy.context.view_layer.update()
        W = G.matrix_world; pb = G.pose.bones
        pes = [(W @ pb[l + 'Foot'].head) for l in ('Left', 'Right')]
        h = W @ pb['Hips'].head
        deitado = h.z < 0.35
        alvo = (h * 0.5 + (pes[0] + pes[1]) * 0.25) if deitado else (pes[0] + pes[1]) * 0.5
        alvo.z = 0.0
        dist = 2.0 if deitado else 1.05
        pos = alvo + Vector((dist, 0, 0)); pos.z = 0.0          # câmera NA altura do chão: linha do horizonte = z 0 (o chão some; a folha desenha a linha vermelha)
        cam.location = pos; cam.rotation_euler = (alvo - pos).to_track_quat('-Z', 'Y').to_euler()
        for suf, tag in (('_ANTES', 'A'), ('_CHAO1611', 'D')):
            G.animation_data.action = bpy.data.actions[n + suf]; sc.frame_set(f); bpy.context.view_layer.update()
            sc.render.filepath = P + f"{n}_{f:03d}_{tag}.png"
            with bpy.context.temp_override(area=area, region=reg):
                bpy.ops.render.opengl(write_still=True, view_context=True)
            q = quadro(f)
            feitos.append((n, f, tag, round(q['Left'][0] * 1000, 1), round(q['Right'][0] * 1000, 1), round(q['corpo'][0] * 1000, 1),
                           round(min(q['mao_Left'][0], q['mao_Right'][0]) * 1000, 1)))
area.spaces[0].overlay.show_overlays = True
chao.hide_set(False)
import json
json.dump(feitos, open(P + "folha_medidas.json", "w"))
result = {'fotos': len(feitos)}
