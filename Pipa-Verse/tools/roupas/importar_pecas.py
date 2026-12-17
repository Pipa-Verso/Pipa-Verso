# 29/10/2026 — roupas novas (gari e policial) feitas sobre o NOSSO avatar (cópia do Genies, catálogo próprio).
# Traz para o Blender aberto: o esqueleto padrão (pose de ligação = pose da malha), o corpo base feminino e o masculino,
# e peças do catálogo como referência de encaixe (como o Genies veste: distância do corpo, laços nas juntas, recorte da pele).
# Cada peça vira uma coleção com uma malha por parte, grupos de vértices com os nomes dos ossos e a textura de cor.
# Uso pela fila: PECAS = [(id, coleção, masculino?)] no fim.
import sys, importlib, re, os
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar")
import unity_mesh as um; importlib.reload(um)
import numpy as np, bpy
from mathutils import Vector

R = um.RAIZ
ESQ = R + "/Resources/AvatarProprio/EsqueletoAvatar.prefab"
PECAS_DIR = R + "/Resources/AvatarProprio/Pecas"


def _guid_textura():
    d = {}
    for raiz, _, arqs in os.walk(R + "/AvatarProprio"):
        for n in arqs:
            if n.endswith(('.png.meta', '.tga.meta', '.jpg.meta')):
                with open(os.path.join(raiz, n), encoding='utf-8') as f:
                    m = re.search(r'guid: ([0-9a-f]+)', f.read())
                if m: d[m.group(1)] = os.path.join(raiz, n[:-5])
    return d


def _guid_material():
    d = {}
    for raiz, _, arqs in os.walk(R + "/AvatarProprio"):
        for n in arqs:
            if n.endswith('.mat.meta'):
                with open(os.path.join(raiz, n), encoding='utf-8') as f:
                    m = re.search(r'guid: ([0-9a-f]+)', f.read())
                if m: d[m.group(1)] = os.path.join(raiz, n[:-5])
    return d


G_TEX = _guid_textura(); G_MAT = _guid_material()


def ler_peca(caminho, masc):
    """Partes da peça (ou as partesMasculino, se houver e masc=True): malha, ossos, raiz, papel, material."""
    txt = open(caminho, encoding='utf-8').read()
    g2m = um.guid_para_malha()
    def bloco(chave, fim):
        if '\n  ' + chave + ':' not in txt: return []
        s = txt.split('\n  ' + chave + ':')[1].split('\n  ' + fim + ':')[0]
        out = []
        for b in re.split(r'\n  - malha: ', s)[1:]:
            guid = re.search(r'guid: ([0-9a-f]+)', b).group(1)
            mg = re.search(r'material: \{fileID: \d+, guid: ([0-9a-f]+)', b)
            ossos = re.findall(r'\n    - (\S+)', b.split('ossos:')[1].split('ossoRaiz:')[0])
            out.append(dict(malha=g2m.get(guid), ossos=ossos, raiz=re.search(r'ossoRaiz: (\S*)', b).group(1),
                            papel=re.search(r'papel: (\S*)', b).group(1), mat=G_MAT.get(mg.group(1)) if mg else None))
        return out
    p = bloco('partes', 'ossosExtras')
    if masc:
        pm = bloco('partesMasculino', 'escondeBaseMasculino')
        if pm: p = pm
    return p


def textura_cor(mat):
    if not mat or not os.path.exists(mat): return None
    t = open(mat, encoding='utf-8').read()
    for prop in ('_BaseMap', '_MainTex', '_Albedo', '_AlbedoTransparency', '_BaseColorMap', '_Diffuse'):
        m = re.search(r'- ' + prop + r':\n\s+m_Texture: \{fileID: \d+, guid: ([0-9a-f]+)', t)
        if m and m.group(1) in G_TEX: return G_TEX[m.group(1)]
    m = re.search(r'm_Texture: \{fileID: \d+, guid: ([0-9a-f]+)', t)
    return G_TEX.get(m.group(1)) if m else None


def hierarquia():
    txt = open(ESQ, encoding='utf-8').read()
    go_nome, tr_go, tr_pai = {}, {}, {}
    for bl in txt.split('\n--- ')[1:]:
        cab = bl.split('\n')[0]; fid = re.search(r'&(\d+)', cab).group(1)
        if cab.startswith('!u!1 '): go_nome[fid] = re.search(r'm_Name: (\S+)', bl).group(1)
        elif cab.startswith('!u!4 '):
            tr_go[fid] = re.search(r'm_GameObject: \{fileID: (\d+)\}', bl).group(1)
            tr_pai[fid] = re.search(r'm_Father: \{fileID: (\d+)\}', bl).group(1)
    return {go_nome[g]: (go_nome[tr_go[tr_pai[t]]] if tr_pai[t] in tr_go else None) for t, g in tr_go.items()}


def colecao(nome, pai=None):
    c = bpy.data.collections.get(nome) or bpy.data.collections.new(nome)
    dono = pai.children if pai else bpy.context.scene.collection.children
    if c.name not in [x.name for x in dono]: dono.link(c)
    for o in list(c.objects): bpy.data.objects.remove(o, do_unlink=True)
    return c


MUNDO = {}


def importar(id_peca, nome_col, masc):
    arq = PECAS_DIR + "/" + id_peca.replace('/', '_') + ".asset"
    partes = ler_peca(arq, masc)
    col = colecao(nome_col)
    objs = []
    for i, p in enumerate(partes):
        if not p['malha']: print('  sem malha', i); continue
        m = um.ler_malha(p['malha'])
        pos = um.u2b(m['pos']); tris = m['tris'][:, ::-1]
        me = bpy.data.meshes.new(f"{nome_col}_{i}_{p['papel']}")
        me.from_pydata(pos.tolist(), [], tris.tolist())
        if 'uv0' in m:
            uv = me.uv_layers.new(name='map1')
            lu = m['uv0'][:, :2][np.asarray([l.vertex_index for l in me.loops])]
            uv.data.foreach_set('uv', lu.ravel())
        me.update()
        ob = bpy.data.objects.new(me.name, me); col.objects.link(ob)
        ob['papel'] = p['papel']; ob['malha_unity'] = m['nome']; ob['peca'] = id_peca
        gr = [ob.vertex_groups.new(name=n) for n in p['ossos']]
        if 'peso' in m:
            for v in range(len(pos)):
                for k in range(4):
                    w = m['peso'][v, k]
                    if w > 0: gr[int(m['osso'][v, k])].add([v], float(w), 'ADD')
        for n, B in zip(p['ossos'], m['bindposes']):
            if n not in MUNDO: MUNDO[n] = um.mat_u2b(np.linalg.inv(B))
        # material com a textura de cor (só para ver)
        mt = bpy.data.materials.new(me.name)
        mt.use_nodes = True; bsdf = mt.node_tree.nodes['Principled BSDF']
        tx = textura_cor(p['mat'])
        if tx and ('Metallic' in tx or 'normal' in tx.lower() or not tx.endswith('.png')): tx = None
        if tx and os.path.exists(tx):
            no = mt.node_tree.nodes.new('ShaderNodeTexImage'); no.image = bpy.data.images.load(tx, check_existing=True)
            mt.node_tree.links.new(no.outputs['Color'], bsdf.inputs['Base Color'])
        elif p['papel'] == 'pele': bsdf.inputs['Base Color'].default_value = (0.62, 0.42, 0.32, 1)
        ob.data.materials.append(mt)
        objs.append(ob)
        print(f"  {ob.name}: {len(pos)} vért, {len(tris)} tri, textura {os.path.basename(tx) if tx else '-'}")
    return objs


def esqueleto(objs_todos, nome='Genies_bind', loc=(0, 0, 0)):
    pai = hierarquia()
    col = colecao('Esqueleto_' + nome)
    arm = bpy.data.armatures.new(nome); ao = bpy.data.objects.new(nome, arm); col.objects.link(ao)
    bpy.context.view_layer.objects.active = ao
    for o in bpy.context.view_layer.objects: o.select_set(False)
    ao.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    cab = {n: Vector(M[:3, 3]) for n, M in MUNDO.items()}
    for n in MUNDO:
        b = arm.edit_bones.new(n); b.head = cab[n]
        filhos = [c for c, pp in pai.items() if pp == n and c in cab and (cab[c] - cab[n]).length > 1e-4]
        b.tail = sum((cab[c] for c in filhos), Vector()) / len(filhos) if filhos else cab[n] + Vector(MUNDO[n][:3, 1]).normalized() * 0.03
        if (b.tail - b.head).length < 1e-3: b.tail = b.head + Vector((0, 0, 0.02))
    for n in MUNDO:
        pp = pai.get(n)
        while pp and pp not in MUNDO: pp = pai.get(pp)
        if pp: arm.edit_bones[n].parent = arm.edit_bones[pp]
    bpy.ops.object.mode_set(mode='OBJECT')
    arm.display_type = 'STICK'
    for ob in objs_todos:
        ob.parent = ao
        md = ob.modifiers.new('Esqueleto', 'ARMATURE'); md.object = ao
    ao.location = loc
    return ao
