# Passo 1 (20/10/2026): traz o corpo base do Genies (catálogo próprio) para o Blender, ao lado do Digo.
# Cada parte vira um objeto com UV, grupos de vértices (nomes dos ossos Genies) e as expressões como shape keys.
# Esqueleto "Genies_bind" montado pelas bindposes (pose de ligação = pose T da malha).
import sys, importlib, re
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar")
import unity_mesh as um; importlib.reload(um)
import numpy as np, bpy
from mathutils import Matrix, Vector

PECA = um.RAIZ + "/Resources/AvatarProprio/Pecas/AvatarBase_recmDqoKYpEG1TQV.asset"
ESQ = um.RAIZ + "/Resources/AvatarProprio/EsqueletoAvatar.prefab"
NOMES_PARTE = {0: 'G_dentes', 1: 'G_gengiva', 2: 'G_lingua', 3: 'G_rosto', 4: 'G_olhoD', 5: 'G_olhoE', 6: 'G_corpo',
               7: 'G_roupa_baixo', 8: 'G_roupa_cima', 9: 'G_sobrancelha', 10: 'G_cilios'}

col = bpy.data.collections.get('Genies_base') or bpy.data.collections.new('Genies_base')
if col.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col)
for o in list(col.objects): bpy.data.objects.remove(o, do_unlink=True)

# hierarquia do esqueleto (nome -> pai)
txt = open(ESQ, encoding='utf-8').read()
go_nome, tr_go, tr_pai = {}, {}, {}
for bloco in txt.split('\n--- ')[1:]:
    cab = bloco.split('\n')[0]
    fid = re.search(r'&(\d+)', cab).group(1)
    if cab.startswith('!u!1 '):
        go_nome[fid] = re.search(r'm_Name: (\S+)', bloco).group(1)
    elif cab.startswith('!u!4 '):
        tr_go[fid] = re.search(r'm_GameObject: \{fileID: (\d+)\}', bloco).group(1)
        tr_pai[fid] = re.search(r'm_Father: \{fileID: (\d+)\}', bloco).group(1)
pai = {}
for t, g in tr_go.items():
    p = tr_pai[t]
    pai[go_nome[g]] = go_nome[tr_go[p]] if p in tr_go else None

partes = um.ler_peca(PECA)
mundo_osso = {}  # nome -> matriz 4x4 (Blender) do osso na pose de ligação
objs = []
for i, p in enumerate(partes):
    m = um.ler_malha(p['malha'])
    nv = len(m['pos'])
    pos = um.u2b(m['pos'])
    tris = m['tris'][:, ::-1]  # espelhar a base inverte o sentido dos triângulos
    me = bpy.data.meshes.new(NOMES_PARTE[i])
    me.from_pydata(pos.tolist(), [], tris.tolist())
    uv = me.uv_layers.new(name='UVMap')
    lu = m['uv0'][:, :2][np.asarray([l.vertex_index for l in me.loops])]
    lu[:, 1] = lu[:, 1]  # o Unity já usa V para cima, igual ao Blender
    uv.data.foreach_set('uv', lu.ravel())
    me.update()
    ob = bpy.data.objects.new(NOMES_PARTE[i], me)
    col.objects.link(ob)
    ob['papel'] = p['papel']; ob['malha_unity'] = m['nome']
    # grupos de vértices
    grupos = [ob.vertex_groups.new(name=n) for n in p['ossos']]
    if 'peso' in m:
        for v in range(nv):
            for k in range(4):
                w = m['peso'][v, k]
                if w > 0: grupos[int(m['osso'][v, k])].add([v], float(w), 'ADD')
    else:
        grupos[0].add(list(range(nv)), 1.0, 'REPLACE')
    for n, B in zip(p['ossos'], m['bindposes']):
        if n not in mundo_osso: mundo_osso[n] = um.mat_u2b(np.linalg.inv(B))
    # expressões
    if m['blendshapes']:
        ob.shape_key_add(name='Basis', from_mix=False)
        for nome, quadros in m['blendshapes']:
            peso, d = quadros[-1]
            sk = ob.shape_key_add(name=nome, from_mix=False)
            sk.data.foreach_set('co', (pos + um.u2b(d)).ravel())
            sk.slider_max = 1.0; sk.value = 0.0
        ob['bs_peso_cheio'] = float(m['blendshapes'][0][1][-1][0])
    objs.append(ob)

# esqueleto
arm = bpy.data.armatures.new('Genies_bind')
ao = bpy.data.objects.new('Genies_bind', arm); col.objects.link(ao)
bpy.context.view_layer.objects.active = ao
for o in bpy.context.view_layer.objects: o.select_set(False)
ao.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')
cab = {n: Vector(M[:3, 3]) for n, M in mundo_osso.items()}
for n in mundo_osso:
    b = arm.edit_bones.new(n); b.head = cab[n]
    filhos = [c for c, pp in pai.items() if pp == n and c in cab and (cab[c] - cab[n]).length > 1e-4]
    if filhos: b.tail = sum((cab[c] for c in filhos), Vector()) / len(filhos)
    else:
        eixo = Vector(mundo_osso[n][:3, 1]).normalized()
        b.tail = cab[n] + eixo * 0.03
    if (b.tail - b.head).length < 1e-3: b.tail = b.head + Vector((0, 0, 0.02))
for n in mundo_osso:
    pp = pai.get(n)
    while pp and pp not in mundo_osso: pp = pai.get(pp)
    if pp: arm.edit_bones[n].parent = arm.edit_bones[pp]
bpy.ops.object.mode_set(mode='OBJECT')
arm.display_type = 'STICK'
for ob in objs:
    ob.parent = ao
    md = ob.modifiers.new('Esqueleto', 'ARMATURE'); md.object = ao
# ao lado do Digo, para comparar
ao.location = (1.2, 0, 0)
print('ossos', len(mundo_osso), 'partes', [(o.name, len(o.data.vertices)) for o in objs])
alt = max(Vector(M[:3, 3]).z for M in mundo_osso.values())
print('altura ossos', round(alt, 3))
