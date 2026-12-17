"""Rig dos NPCs gerados pelo Hunyuan3D, no Blender.

    blender -b --factory-startup --python rig_npcs.py -- [NPC ...]

Para cada _trabalho/<NPC>/textured.glb:
  1. normaliza escala (altura do NPC) e poe os pes em z=0, de frente para -Y;
  2. mede a malha em T-pose (altura dos bracos, ombros, virilha, pescoco, pes)
     e posiciona o esqueleto nessas medidas — nada de esqueleto padrao;
  3. pesa por bone heat num proxy fechado (voxel remesh) e transfere os pesos
     para a malha final, para nao falhar em malha nao-manifold;
  4. exporta FBX (Unity: Humanoid) + .blend em Novos NPCs/<NPC>/.
"""
import os
import sys
import bpy
import bmesh
import numpy as np
from mathutils import Vector

RAIZ = r'D:\Pipa Verse\Pipa-Verse'
TRAB = os.path.join(RAIZ, 'Novos NPCs', '_trabalho')
SAIDA = os.path.join(RAIZ, 'Novos NPCs')

# Altura final em metros (escala de jogo). Cachorro: altura na cernelha+cabeca.
ALTURAS = {
    'Cachorro': 0.62,
    'DIgo 2': 1.55, 'Digo Modelo': 1.55,
    'Dona da venda': 1.65, 'Dona Josefa': 1.55, 'Dona Lucia': 1.65, 'Tia Marcia': 1.63,
    'Malandro da vila': 1.78, 'Mecanico': 1.75, 'Noiado': 1.72, 'Punk': 1.76,
    'Rapaz': 1.72, 'Seu Carlos': 1.74, 'Seu Zé': 1.66,
}
ALTURA_CRIANCA = 1.35
QUADRUPEDES = {'Cachorro'}


# ---------------------------------------------------------------- utilidades
def limpar_cena():
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.object.delete()
    for col in (bpy.data.meshes, bpy.data.armatures, bpy.data.materials, bpy.data.images):
        for b in list(col):
            if b.users == 0:
                col.remove(b)


def importar(npc):
    bpy.ops.import_scene.gltf(filepath=os.path.join(TRAB, npc, 'textured.glb'))
    malhas = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    bpy.ops.object.select_all(action='DESELECT')
    for o in malhas:
        o.select_set(True)
    bpy.context.view_layer.objects.active = malhas[0]
    if len(malhas) > 1:
        bpy.ops.object.join()
    obj = bpy.context.view_layer.objects.active
    # solta de empties do glTF e aplica transformacoes
    mw = obj.matrix_world.copy()
    obj.parent = None
    obj.matrix_world = mw
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    for o in list(bpy.context.scene.objects):
        if o.type == 'EMPTY':
            bpy.data.objects.remove(o)
    obj.name = npc.replace(' ', '_')
    obj.data.name = obj.name + '_Mesh'
    return obj


def verts(obj):
    co = np.empty(len(obj.data.vertices) * 3)
    obj.data.vertices.foreach_get('co', co)
    return co.reshape(-1, 3)


def normalizar(obj, altura):
    v = verts(obj)
    mn, mx = v.min(0), v.max(0)
    s = altura / (mx[2] - mn[2])
    centro = Vector(((mn[0] + mx[0]) / 2, (mn[1] + mx[1]) / 2, mn[2]))
    for vert in obj.data.vertices:
        vert.co = (vert.co - centro) * s
    # junta vertices duplicados nas costuras de UV nao (preserva UV): so remove soltos
    return verts(obj)


def virar_para_menos_y(obj, frente_lado):
    """Garante frente em -Y. frente_lado: +1 se a frente atual esta em +Y."""
    if frente_lado > 0:
        for vert in obj.data.vertices:
            vert.co.x, vert.co.y = -vert.co.x, -vert.co.y


# ------------------------------------------------------------- medidas humano
def medir_humano(v):
    H = v[:, 2].max()
    x, y, z = v[:, 0], v[:, 1], v[:, 2]
    span = np.abs(x).max()

    # bracos em T: vertices bem para fora do tronco
    fora = np.abs(x) > 0.55 * span
    braco_z = float(np.median(z[fora]))
    ponta_mao_x = float(np.percentile(np.abs(x[fora]), 99.5))

    # largura do tronco logo abaixo dos bracos (so tronco ali)
    faixa = (z > braco_z - 0.10 * H) & (z < braco_z - 0.05 * H)
    tronco_meia = float(np.percentile(np.abs(x[faixa]), 97))
    ombro_x = tronco_meia * 0.80

    # virilha: menor z (subindo) com vertice no eixo central
    virilha_z = None
    for zz in np.arange(0.15 * H, 0.65 * H, 0.004 * H):
        sl = (z > zz) & (z < zz + 0.01 * H)
        if np.any(np.abs(x[sl]) < 0.012 * H):
            virilha_z = float(zz)
            break
    if virilha_z is None:  # saia/vestido: proporcao
        virilha_z = 0.47 * H
    # centro das pernas: abaixo da virilha
    sl = (z > virilha_z - 0.12 * H) & (z < virilha_z - 0.04 * H)
    perna_x = float(np.median(np.abs(x[sl]))) if sl.any() else 0.08 * H
    quadril_z = virilha_z + 0.035 * H

    # pescoco: secao mais estreita entre os ombros e o topo
    melhor, pesc_z = 1e9, braco_z + 0.06 * H
    for zz in np.arange(braco_z + 0.01 * H, H - 0.08 * H, 0.004 * H):
        sl = (z > zz) & (z < zz + 0.008 * H) & (np.abs(x) < tronco_meia * 1.2)
        if sl.sum() < 10:
            continue
        w = np.percentile(np.abs(x[sl]), 95)
        if w < melhor:
            melhor, pesc_z = w, float(zz)

    # pes
    sl = z < 0.05 * H
    dedo_y = float(np.percentile(y[sl], 1)) if sl.any() else -0.08 * H
    calcanhar_y = float(np.percentile(y[sl], 99)) if sl.any() else 0.03 * H
    tornozelo_z = 0.055 * H
    tornozelo_y = calcanhar_y - 0.35 * (calcanhar_y - dedo_y)

    # profundidade media do tronco (para por o esqueleto no meio do corpo)
    sl = (z > quadril_z) & (z < braco_z) & (np.abs(x) < tronco_meia)
    tronco_y = float(np.median(y[sl]))

    return dict(H=H, braco_z=braco_z, ponta_mao_x=ponta_mao_x, ombro_x=ombro_x,
                virilha_z=virilha_z, quadril_z=quadril_z, perna_x=perna_x, pesc_z=pesc_z,
                dedo_y=dedo_y, tornozelo_z=tornozelo_z, tornozelo_y=tornozelo_y, tronco_y=tronco_y)


def esqueleto_humano(m):
    H, ty = m['H'], m['tronco_y']
    hz, bz, nz = m['quadril_z'], m['braco_z'], m['pesc_z']
    ossos = {}  # nome: (cabeca, cauda, pai)

    def o(nome, a, b, pai=None):
        ossos[nome] = (Vector(a), Vector(b), pai)

    ch = bz - 0.04 * H  # altura do peito/clavicula
    o('Hips', (0, ty, hz), (0, ty, hz + 0.08 * H))
    o('Spine', (0, ty, hz + 0.08 * H), (0, ty, hz + 0.45 * (ch - hz)), 'Hips')
    o('Chest', (0, ty, hz + 0.45 * (ch - hz)), (0, ty, hz + 0.75 * (ch - hz)), 'Spine')
    o('UpperChest', (0, ty, hz + 0.75 * (ch - hz)), (0, ty, nz - 0.01 * H), 'Chest')
    o('Neck', (0, ty, nz - 0.01 * H), (0, ty, nz + 0.04 * H), 'UpperChest')
    o('Head', (0, ty, nz + 0.04 * H), (0, ty, H), 'Neck')

    total = m['ponta_mao_x'] - m['ombro_x']
    cot = m['ombro_x'] + total * 1.0 / 2.45
    pul = m['ombro_x'] + total * 1.9 / 2.45
    for lado, s in (('Left', 1), ('Right', -1)):
        o(f'{lado}Shoulder', (s * 0.012 * H, ty, ch + 0.01 * H), (s * m['ombro_x'], ty, bz), 'UpperChest')
        o(f'{lado}UpperArm', (s * m['ombro_x'], ty, bz), (s * cot, ty, bz), f'{lado}Shoulder')
        o(f'{lado}LowerArm', (s * cot, ty, bz), (s * pul, ty, bz), f'{lado}UpperArm')
        o(f'{lado}Hand', (s * pul, ty, bz), (s * m['ponta_mao_x'], ty, bz), f'{lado}LowerArm')

        px = s * m['perna_x']
        joelho_z = m['tornozelo_z'] + 0.5 * (hz - m['tornozelo_z'])
        o(f'{lado}UpperLeg', (px, ty, hz), (px, ty - 0.005 * H, joelho_z), 'Hips')
        o(f'{lado}LowerLeg', (px, ty - 0.005 * H, joelho_z), (px, m['tornozelo_y'], m['tornozelo_z']), f'{lado}UpperLeg')
        bola_y = m['tornozelo_y'] + 0.65 * (m['dedo_y'] - m['tornozelo_y'])
        o(f'{lado}Foot', (px, m['tornozelo_y'], m['tornozelo_z']), (px, bola_y, 0.015 * H), f'{lado}LowerLeg')
        o(f'{lado}Toes', (px, bola_y, 0.015 * H), (px, m['dedo_y'], 0.015 * H), f'{lado}Foot')
    return ossos


# --------------------------------------------------------- medidas quadrupede
def medir_quadrupede(v):
    """Cachorro de frente para -Y. Pernas = 4 colunas abaixo da barriga."""
    x, y, z = v[:, 0], v[:, 1], v[:, 2]
    H = z.max()
    yf, yt = y.min(), y.max()  # focinho (frente) e ponta do rabo (tras)
    L = yt - yf

    # pernas: tudo bem rente ao chao; frente/tras pela mediana em Y,
    # esquerda/direita pela mediana em X de cada par (o rabo desloca a caixa)
    baixo = z < 0.2 * H
    ym = float(np.median(y[baixo]))
    pernas = {}
    for frente, nomes in ((True, ('FrontLeft', 'FrontRight')), (False, ('BackLeft', 'BackRight'))):
        par = baixo & ((y < ym) if frente else (y >= ym))
        xm = float(np.median(x[par]))
        for nome, sx in zip(nomes, (1, -1)):
            sel = par & (np.sign(x - xm) == sx)
            chao = sel & (z < 0.04 * H)
            pernas[nome] = (float(np.median(x[sel])), float(np.median(y[sel])),
                            float(np.percentile(y[chao], 2)) if chao.any() else float(np.median(y[sel])) - 0.05 * L)
    cx = (sum(p[0] for p in pernas.values())) / 4

    ombro_y = (pernas['FrontLeft'][1] + pernas['FrontRight'][1]) / 2
    quadril_y = (pernas['BackLeft'][1] + pernas['BackRight'][1]) / 2
    # barriga: menor z no eixo central entre as patas da frente e de tras
    meio = (y > ombro_y + 0.08 * L) & (y < quadril_y - 0.08 * L) & (np.abs(x - cx) < 0.04 * H)
    barriga_z = float(np.percentile(z[meio], 5)) if meio.any() else 0.45 * H
    corpo = (y > ombro_y) & (y < quadril_y) & (np.abs(x - cx) < 0.1 * H)
    dorso_z = float(np.percentile(z[corpo], 97))
    eixo_z = (barriga_z + dorso_z) / 2

    # cabeca: parte acima do dorso na frente do ombro
    cab = (y < ombro_y) & (z > dorso_z)
    cabeca_z = float(np.median(z[cab])) if cab.any() else 0.8 * H
    cabeca_y = float(np.median(y[cab])) if cab.any() else yf + 0.1 * L
    # rabo: atras do quadril, acima da barriga
    rab = (y > quadril_y + 0.08 * L) & (z > barriga_z)
    rabo_base_z = float(np.percentile(z[rab], 50)) if rab.any() else dorso_z
    rabo_fim = v[rab][np.argmax(y[rab] + 0.5 * np.abs(x[rab] - cx))] if rab.any() else np.array([cx, yt, dorso_z])

    return dict(H=H, cx=cx, yf=yf, yt=yt, L=L, barriga_z=barriga_z, dorso_z=dorso_z, eixo_z=eixo_z,
                ombro_y=ombro_y, quadril_y=quadril_y, pernas=pernas, cabeca_z=cabeca_z,
                cabeca_y=cabeca_y, rabo_base_z=rabo_base_z, rabo_fim=rabo_fim)


def esqueleto_quadrupede(m):
    H, ez, cx = m['H'], m['eixo_z'], m['cx']
    ossos = {}

    def o(nome, a, b, pai=None):
        ossos[nome] = (Vector(a), Vector(b), pai)

    qy, oy = m['quadril_y'], m['ombro_y']
    o('Hips', (cx, qy, ez), (cx, qy - 0.25 * (qy - oy), ez))
    o('Spine', (cx, qy - 0.25 * (qy - oy), ez), (cx, qy - 0.6 * (qy - oy), ez + 0.02 * H), 'Hips')
    o('Chest', (cx, qy - 0.6 * (qy - oy), ez + 0.02 * H), (cx, oy, ez + 0.04 * H), 'Spine')
    pescoco_base = Vector((cx, oy - 0.02 * m['L'], ez + 0.08 * H))
    cabeca = Vector((cx, m['cabeca_y'] + 0.05 * m['L'], m['cabeca_z']))
    o('Neck', pescoco_base, cabeca, 'Chest')
    o('Head', cabeca, (cx, m['yf'], m['cabeca_z'] - 0.05 * H), 'Neck')

    base = Vector((cx, qy + 0.04 * m['L'], m['rabo_base_z']))
    fim = Vector(m['rabo_fim'])
    for i in range(3):
        a = base.lerp(fim, i / 3)
        b = base.lerp(fim, (i + 1) / 3)
        o(f'Tail{i + 1}', a, b, 'Hips' if i == 0 else f'Tail{i}')

    for nome, (px, py, pdedo) in m['pernas'].items():
        pai = 'Chest' if nome.startswith('Front') else 'Hips'
        topo = Vector((px, py, ez))
        joelho = Vector((px, py + (0.02 if nome.startswith('Front') else -0.03) * m['L'], 0.5 * ez))
        tornozelo = Vector((px, py, 0.12 * ez))
        dedo = Vector((px, pdedo, 0.02 * H))
        o(f'{nome}UpperLeg', topo, joelho, pai)
        o(f'{nome}LowerLeg', joelho, tornozelo, f'{nome}UpperLeg')
        o(f'{nome}Foot', tornozelo, dedo, f'{nome}LowerLeg')
    return ossos


# -------------------------------------------------------------- rig + pesos
def criar_armature(nome, ossos):
    arm = bpy.data.armatures.new(nome + '_Rig')
    rig = bpy.data.objects.new(nome + '_Rig', arm)
    bpy.context.scene.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode='EDIT')
    for n, (a, b, _) in ossos.items():
        eb = arm.edit_bones.new(n)
        eb.head, eb.tail = a, b
    for n, (a, b, pai) in ossos.items():
        if pai:
            eb = arm.edit_bones[n]
            eb.parent = arm.edit_bones[pai]
            eb.use_connect = (eb.head - arm.edit_bones[pai].tail).length < 1e-4
    bpy.ops.object.mode_set(mode='OBJECT')
    arm.display_type = 'STICK'
    rig.show_in_front = True
    return rig


def pesar(obj, rig, H):
    """Bone heat num proxy fechado e transferencia para a malha real."""
    proxy = obj.copy()
    proxy.data = obj.data.copy()
    proxy.name = obj.name + '_proxy'
    bpy.context.scene.collection.objects.link(proxy)
    rm = proxy.modifiers.new('remesh', 'REMESH')
    rm.mode = 'VOXEL'
    rm.voxel_size = H / 160
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = proxy
    proxy.select_set(True)
    bpy.ops.object.modifier_apply(modifier='remesh')

    bpy.ops.object.select_all(action='DESELECT')
    proxy.select_set(True)
    rig.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.parent_set(type='ARMATURE_AUTO')

    for b in rig.data.bones:
        obj.vertex_groups.new(name=b.name)
    dt = obj.modifiers.new('pesos', 'DATA_TRANSFER')
    dt.object = proxy
    dt.use_vert_data = True
    dt.data_types_verts = {'VGROUP_WEIGHTS'}
    dt.vert_mapping = 'POLYINTERP_NEAREST'
    dt.layers_vgroup_select_src = 'ALL'
    dt.layers_vgroup_select_dst = 'NAME'
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.modifier_apply(modifier='pesos')
    bpy.data.objects.remove(proxy)

    # normaliza e limita a 4 influencias (Unity)
    bpy.ops.object.vertex_group_limit_total(group_select_mode='ALL', limit=4)
    bpy.ops.object.vertex_group_normalize_all(lock_active=False)

    sem_peso = sum(1 for v in obj.data.vertices if not any(g.weight > 0 for g in v.groups))
    obj.parent = rig
    mod = obj.modifiers.new('Armature', 'ARMATURE')
    mod.object = rig
    return sem_peso


def exportar(npc, obj, rig):
    pasta = os.path.join(SAIDA, npc)
    os.makedirs(pasta, exist_ok=True)
    nome = npc.replace(' ', '_')
    # textura tambem como arquivo solto (Unity / reimportacao)
    for img in bpy.data.images:
        if img.has_data or img.packed_file:
            img.filepath_raw = os.path.join(pasta, f'{nome}_albedo.png')
            img.file_format = 'PNG'
            img.save()
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    rig.select_set(True)
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(pasta, f'{nome}.fbx'), use_selection=True,
        object_types={'ARMATURE', 'MESH'}, apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z', axis_up='Y', add_leaf_bones=False, bake_anim=False,
        path_mode='COPY', embed_textures=True, mesh_smooth_type='FACE',
        armature_nodetype='NULL', primary_bone_axis='Y', secondary_bone_axis='X')
    bpy.ops.export_scene.gltf(
        filepath=os.path.join(pasta, f'{nome}.glb'), use_selection=True,
        export_skins=True, export_animations=False)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(pasta, f'{nome}.blend'), copy=True)


def processar(npc):
    limpar_cena()
    obj = importar(npc)
    quad = npc in QUADRUPEDES
    altura = ALTURAS.get(npc, ALTURA_CRIANCA)
    v = normalizar(obj, altura)
    # Hunyuan exporta de frente para -Y no Blender; confere pelo nariz/pes
    if quad:
        m = medir_quadrupede(v)
        ossos = esqueleto_quadrupede(m)
    else:
        m = medir_humano(v)
        ossos = esqueleto_humano(m)
    print(f'[rig] {npc}: medidas', {k: (round(val, 3) if isinstance(val, float) else '...') for k, val in m.items()})
    rig = criar_armature(obj.name, ossos)
    sem_peso = pesar(obj, rig, m['H'])
    print(f'[rig] {npc}: {len(rig.data.bones)} ossos, {sem_peso} vertices sem peso')
    exportar(npc, obj, rig)
    return sem_peso


if __name__ == '__main__':
    args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    npcs = args or sorted(d for d in os.listdir(TRAB) if os.path.exists(os.path.join(TRAB, d, 'textured.glb')))
    for npc in npcs:
        try:
            processar(npc)
        except Exception as e:
            import traceback
            traceback.print_exc()
            print(f'[rig] {npc}: FALHOU {e}')
