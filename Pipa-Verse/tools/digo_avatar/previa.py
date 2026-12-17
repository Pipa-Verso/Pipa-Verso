# Prévia para o Eduardo (21/10/2026): só o Digo novo na tela, corpo no digo_parado_APROVADA e o rosto passeando pelas
# expressões (piscar, olhar, sorriso, fala, bravo, surpresa) em laço de 240 quadros. Chaves nas formas de cada malha.
import bpy, math
rig = bpy.data.objects['Digo_novo_rig']; rig.data.pose_position = 'POSE'
cena = bpy.context.scene
for o in bpy.context.view_layer.objects:
    o.hide_set(not (o.name in bpy.data.collections['Digo_avatar'].objects and o.name != 'D_cilios'))
rig.hide_set(True)
rig.animation_data.action = bpy.data.actions['digo_parado_APROVADA']
cena.frame_start, cena.frame_end = 1, 240
# roteiro: (quadro, {forma: valor})
R = [(1, {}), (20, {}), (24, {'EYES_CLOSED_L': 1, 'EYES_CLOSED_R': 1}), (28, {}),
     (40, {'EYES_LOOK_LEFT_L': .8, 'EYES_LOOK_LEFT_R': .8}), (60, {'EYES_LOOK_LEFT_L': .8, 'EYES_LOOK_LEFT_R': .8}),
     (72, {'EYES_LOOK_RIGHT_L': .8, 'EYES_LOOK_RIGHT_R': .8}), (90, {'EYES_LOOK_RIGHT_L': .8, 'EYES_LOOK_RIGHT_R': .8}),
     (100, {}), (115, {'LIP_CORNER_PULLER_L': .9, 'LIP_CORNER_PULLER_R': .9, 'CHEEK_RAISER_L': .6, 'CHEEK_RAISER_R': .6, 'UPPER_LIP_RAISER_L': .35, 'UPPER_LIP_RAISER_R': .35, 'JAW_DROP': .12}),
     (135, {'LIP_CORNER_PULLER_L': .9, 'LIP_CORNER_PULLER_R': .9, 'CHEEK_RAISER_L': .6, 'CHEEK_RAISER_R': .6, 'UPPER_LIP_RAISER_L': .35, 'UPPER_LIP_RAISER_R': .35, 'JAW_DROP': .12}),
     (138, {'EYES_CLOSED_L': 1, 'EYES_CLOSED_R': 1, 'LIP_CORNER_PULLER_L': .9, 'LIP_CORNER_PULLER_R': .9, 'CHEEK_RAISER_L': .6, 'CHEEK_RAISER_R': .6}),
     (142, {'LIP_CORNER_PULLER_L': .6, 'LIP_CORNER_PULLER_R': .6}),
     (150, {'JAW_DROP': .45}), (154, {'JAW_DROP': .1, 'LIP_FUNNELER_LT': .4, 'LIP_FUNNELER_RT': .4}), (158, {'JAW_DROP': .5}), (162, {'JAW_DROP': .15}),
     (166, {'JAW_DROP': .4, 'INNER_BROW_RAISER_L': .5, 'INNER_BROW_RAISER_R': .5}), (171, {'JAW_DROP': .05}), (176, {}),
     (186, {'BROW_LOWERER_L': 1, 'BROW_LOWERER_R': 1, 'LID_TIGHTENER_L': .4, 'LID_TIGHTENER_R': .4, 'LIP_PRESSOR_L': .6, 'LIP_PRESSOR_R': .6, 'NOSE_WRINKLER_L': .4, 'NOSE_WRINKLER_R': .4}),
     (204, {'BROW_LOWERER_L': 1, 'BROW_LOWERER_R': 1, 'LID_TIGHTENER_L': .4, 'LID_TIGHTENER_R': .4, 'LIP_PRESSOR_L': .6, 'LIP_PRESSOR_R': .6, 'NOSE_WRINKLER_L': .4, 'NOSE_WRINKLER_R': .4}),
     (214, {'INNER_BROW_RAISER_L': 1, 'INNER_BROW_RAISER_R': 1, 'OUTER_BROW_RAISER_L': 1, 'OUTER_BROW_RAISER_R': 1, 'UPPER_LID_RAISER_L': .6, 'UPPER_LID_RAISER_R': .6, 'JAW_DROP': .35}),
     (230, {'INNER_BROW_RAISER_L': 1, 'INNER_BROW_RAISER_R': 1, 'OUTER_BROW_RAISER_L': 1, 'OUTER_BROW_RAISER_R': 1, 'UPPER_LID_RAISER_L': .6, 'UPPER_LID_RAISER_R': .6, 'JAW_DROP': .35}),
     (240, {})]
todas = set(k for _, d in R for k in d)
for o in bpy.data.collections['Digo_avatar'].objects:
    if o.type != 'MESH' or not o.data.shape_keys: continue
    key = o.data.shape_keys
    if key.animation_data: key.animation_data_clear()
    kb = key.key_blocks
    for nome in todas:
        if nome not in kb: continue
        for q, d in R:
            kb[nome].value = d.get(nome, 0.0); kb[nome].keyframe_insert('value', frame=q)
    print(o.name, 'chaves de expressão')
# vista: rosto e corpo inteiro, de frente-lado
import sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar")
import foto_lib as fl
w, a = fl.area3d(); sp = a.spaces.active; r3 = sp.region_3d
sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False
from mathutils import Vector, Euler
r3.view_perspective = 'PERSP'; r3.view_location = Vector((0, 0, 1.0)); r3.view_distance = 2.6
r3.view_rotation = Euler((math.radians(85), 0, math.radians(20)), 'XYZ').to_quaternion()
cena.frame_set(1)
cena.render.fps = 30
print('prévia pronta')
