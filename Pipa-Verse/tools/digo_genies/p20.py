import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import olhos_digo, foto; importlib.reload(olhos_digo); importlib.reload(foto)
print(olhos_digo.fazer())
from mathutils import Vector
ob = bpy.data.objects['Digo_cabeca']
C = ['Digo_genies', 'Esqueleto_Esq_Digo_genies', 'Digo_cabeca']
for c in bpy.context.view_layer.layer_collection.children: c.hide_viewport = c.name not in C
for o in bpy.context.scene.collection.objects: o.hide_set(True)
alvo = Vector((0, -0.05, 1.35))
def pose(nomes):
    for k in ob.data.shape_keys.key_blocks: k.value = 0.0
    for n in nomes: ob.data.shape_keys.key_blocks[n].value = 1.0
    bpy.context.view_layer.update()
for nome, ks in (('aberto', []), ('esq', ['EYES_LOOK_LEFT_L', 'EYES_LOOK_LEFT_R']), ('dir', ['EYES_LOOK_RIGHT_L', 'EYES_LOOK_RIGHT_R']), ('cima', ['EYES_LOOK_UP_L', 'EYES_LOOK_UP_R']), ('baixo', ['EYES_LOOK_DOWN_L', 'EYES_LOOK_DOWN_R']), ('fechado', ['EYES_CLOSED_L', 'EYES_CLOSED_R'])):
    pose(ks)
    foto.foto('o_' + nome, None, alvo + Vector((0, -1, 0.05)).normalized() * 0.30, alvo, 50)
pose(['EYES_CLOSED_L', 'EYES_CLOSED_R']); foto.foto('o_fechado34', None, alvo + Vector((0.7, -0.7, 0.05)).normalized() * 0.30, alvo, 50)
pose(['EYES_LOOK_LEFT_L', 'EYES_LOOK_LEFT_R']); foto.foto('o_esq34', None, alvo + Vector((0.7, -0.7, 0.05)).normalized() * 0.30, alvo, 50)
pose([])
bpy.ops.wm.save_mainfile()
# meio da piscada: pálpebra não pode entrar no globo
import numpy as np
for k in ob.data.shape_keys.key_blocks: k.value = 0.0
ob.data.shape_keys.key_blocks['EYES_CLOSED_L__50'].value = 1.0; ob.data.shape_keys.key_blocks['EYES_CLOSED_R__50'].value = 1.0
bpy.context.view_layer.update()
foto.foto('o_meio', None, alvo + Vector((0, -1, 0.05)).normalized() * 0.30, alvo, 50)
dg = bpy.context.evaluated_depsgraph_get(); ev = ob.evaluated_get(dg).to_mesh()
Pm = np.array([v.co[:] for v in ev.vertices]); ob.evaluated_get(dg).to_mesh_clear()
eg = np.zeros(len(ob.data.vertices), np.int32); ob.data.attributes['globo'].data.foreach_get('value', eg)
for nome, c, r in (('L', (0.0468, -0.0496, 1.3456), 0.0231), ('R', (-0.0487, -0.0483, 1.3456), 0.024)):
    d = np.linalg.norm(Pm - np.array(c), axis=1); m = (eg == 0) & (d < r * 0.985) & (Pm[:, 1] < c[1])
    print('meio da piscada', nome, 'vértices de pele dentro do globo:', int(m.sum()), 'pior mm', round(float((r - d[m]).max() * 1000), 2) if m.any() else 0)
for k in ob.data.shape_keys.key_blocks: k.value = 0.0
for k in ob.data.shape_keys.key_blocks: k.value = 0.0
ob.data.shape_keys.key_blocks['EYES_CLOSED_L'].value = 1.0; ob.data.shape_keys.key_blocks['EYES_CLOSED_R'].value = 1.0
for nome, c in (('canto_L', Vector((0.03, -0.075, 1.345))), ('canto_R', Vector((-0.03, -0.075, 1.345))), ('fora_L', Vector((0.07, -0.06, 1.345)))):
    foto.foto('o_' + nome, None, c + Vector((0, -1, 0.02)).normalized() * 0.11, c, 50)
for k in ob.data.shape_keys.key_blocks: k.value = 0.0
for k in ob.data.shape_keys.key_blocks: k.value = 0.0
for nome, d in (('cab_34', (0.8, -0.3, 0.25)), ('cab_lado', (1, 0.3, 0.1)), ('cab_tras', (-0.3, 1, 0.3))):
    foto.foto('o_' + nome, None, Vector((0, 0.03, 1.36)) + Vector(d).normalized() * 0.55, Vector((0, 0.03, 1.36)), 50)
for nome, d in (('nariz_lado', (1, 0, 0.05)), ('nariz_34', (0.7, -0.7, 0.05)), ('nariz_baixo', (0.25, -0.8, -0.5)), ('nariz_frente', (0, -1, 0.02))):
    c = Vector((0, -0.1, 1.31)); foto.foto('o_' + nome, None, c + Vector(d).normalized() * 0.30, c, 50)
