# O12G — exporta para o Unity (FORA do Assets) o que o Eduardo aprovou: mansão Praca_Casa2 low poly + prédios low poly.
# Roda no Blender aberto (MCP). Trabalha em CÓPIAS temporárias (coleção TMP_export); o arquivo de aprovação não muda.
#   prédios:  LP_<nome>.glb (LOD0, sem texturas embutidas: materiais LP_* compartilhados, ver materiais_lp.json)
#             + nó "<nome>_COL" (caixa do corpo, 12 tri, sem material) -> no Unity vira BoxCollider e o renderer sai
#             LP_<nome>_LOD1.glb (versão de longe gerada pelo mesmo gerador, ~15% dos triângulos)
#   mansão:   Praca_Casa2_LP.glb (peças juntadas por material, texturas embutidas) + nó "Praca_Casa2_LP_COL" (malha de colisão
#             simplificada: casa, lote, muro e piscina; sem árvores, móveis, portão e vidro) e Praca_Casa2_LP_LOD1.glb
# Eixos: exportado com +Y para cima (glTF). A frente dos prédios é o -Y do Blender.
# Variáveis antes do exec: QUAIS = 'mansao' | 'predios' | 'tudo'; SO = lista de nomes (opcional)
import bpy, bmesh, json, os, mathutils, shutil

BASE = r'D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12g'
OUT = BASE + '/exportar'
os.makedirs(OUT, exist_ok=True)
g = {}; exec(open(BASE + '/gerador_predios.py', encoding='utf-8').read(), g)
K = {}; exec(open(BASE + '/tipo_k_sobrado.py', encoding='utf-8').read(), K)
_l = {}; exec(open(BASE + '/limpar_interno.py', encoding='utf-8').read(), _l); LIMPAR = _l['limpar']
sc = bpy.context.scene
tmp = bpy.data.collections.get('TMP_export') or bpy.data.collections.new('TMP_export')
if tmp.name not in sc.collection.children: sc.collection.children.link(tmp)
for lc in bpy.context.view_layer.layer_collection.children:
    if lc.name == tmp.name: lc.exclude = False
relatorio = []


def exportar(obs, caminho, imagens='NONE'):
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]
    bpy.ops.export_scene.gltf(filepath=caminho, use_selection=True, export_apply=True, export_format='GLB', export_yup=True,
                              export_image_format=imagens, export_lights=False, export_cameras=False, export_extras=True)


def tri_de(obs):
    return sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in obs if o.type == 'MESH')


def caixa_col(nome, c):
    x0, x1, y0, y1, z0, z1 = c
    me = bpy.data.meshes.new(nome); bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1)
    for v in bm.verts:
        v.co = mathutils.Vector((x0 + (v.co.x + .5) * (x1 - x0), y0 + (v.co.y + .5) * (y1 - y0), z0 + (v.co.z + .5) * (z1 - z0)))
    bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(nome, me); tmp.objects.link(o); o['colisor'] = 'box'
    return o


def limpar():
    obs = list(tmp.objects)
    mes = [o.data for o in obs if o.type == 'MESH']
    bpy.data.batch_remove(obs); bpy.data.batch_remove([m for m in mes if m.users == 0])


# --------------------------------------------------------------------------------------------- prédios
def exportar_predios(so=None):
    params = json.load(open(BASE + '/predios_params.json', encoding='utf-8'))
    for nome, p in params.items():
        if so and nome not in so: continue
        fonte = bpy.data.objects.get('LP_' + nome)
        if fonte is None:
            relatorio.append((nome, 'SEM OBJETO NO BLENDER')); continue
        fonte.name = '_src_' + nome   # o nó exportado leva o nome limpo LP_<nome> (sem .001)
        c = fonte.copy(); c.data = fonte.data.copy(); c.name = 'LP_' + nome; tmp.objects.link(c)
        c.location = (0, 0, 0)
        col = caixa_col('LP_' + nome + '_COL', list(fonte['o12g_corpo']))
        t0 = tri_de([c])
        exportar([c, col], f'{OUT}/LP_{nome}.glb')
        if p['tipo'] == 'K':
            l1 = K['sobrado']('LP_' + nome + '_LOD1', p['W'], p['D'], p['H'], p['cor'], tmp, (0, 0, 0), lod=1)
        else:
            l1 = g['predio']('LP_' + nome + '_LOD1', p['W'], p['D'], p['H'], p['tipo'], p['cor'], p['past'], p['semente'], tmp, (0, 0, 0), lod=1)
        LIMPAR([l1])   # nada dentro também no LOD1
        t1 = tri_de([l1])
        exportar([l1], f'{OUT}/LP_{nome}_LOD1.glb')
        relatorio.append((nome, p['tipo'], p.get('tri_original'), t0, t1, round(os.path.getsize(f'{OUT}/LP_{nome}.glb') / 1e3), round(os.path.getsize(f'{OUT}/LP_{nome}_LOD1.glb') / 1e3)))
        limpar(); fonte.name = 'LP_' + nome
    # manifesto dos materiais compartilhados (o Unity cria UM material por nome e reaproveita em todos os prédios)
    mats = {}
    for m in bpy.data.materials:
        if not m.name.startswith('LP_') or m.name.startswith('LP_Mansao'): continue
        nt = m.node_tree; b = nt.nodes.get('Principled BSDF')
        imgs = {n.image.name: n.image.colorspace_settings.name for n in nt.nodes if n.type == 'TEX_IMAGE' and n.image}
        tinta = [1, 1, 1]
        for n in nt.nodes:
            if n.type == 'MIX' and n.blend_type == 'MULTIPLY': tinta = [round(x, 4) for x in list(n.inputs[7].default_value)[:3]]
        if b and not imgs: tinta = [round(x, 4) for x in list(b.inputs['Base Color'].default_value)[:3]]
        cor = next((k for k in imgs if k.endswith('_cor')), None)
        mats[m.name] = dict(cor=cor and cor + '.png', normal=next((k + '.png' for k in imgs if k.endswith('_normal')), None),
                            mascara_metal_R_rugosidade_G=next((k + '.png' for k in imgs if k.endswith('_mascara')), None),
                            tinta_linear=tinta, rugosidade=round(b.inputs['Roughness'].default_value, 3) if b else None,
                            recorte_alfa=_l['_alfa'](m), duas_faces=_l['_alfa'](m))
    json.dump(mats, open(OUT + '/materiais_lp.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
    os.makedirs(OUT + '/texturas', exist_ok=True)
    for f in os.listdir(BASE + '/texturas'):
        shutil.copy2(BASE + '/texturas/' + f, OUT + '/texturas/' + f)


# --------------------------------------------------------------------------------------------- mansão
NAO_COLIDE = ('Arvore', 'Portao', 'GLASS', 'couch', 'Sofa', 'Puff', 'CouchPuff', 'Fogueira', 'Bonfire', 'Janela', 'Porta')


def exportar_mansao():
    dg = bpy.context.evaluated_depsgraph_get()
    T = mathutils.Matrix.Translation((-42, 0, 0))          # o lote low poly está a +42 m do original
    por_mat = {}; col_bm = bmesh.new()
    for o in bpy.data.collections['LowPoly_Mansao'].objects:
        if o.type != 'MESH': continue
        me = o.evaluated_get(dg).to_mesh()
        for idx, m in enumerate([s.material for s in o.material_slots] or [None]):
            bm = bmesh.new(); bm.from_mesh(me)
            bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index != idx], context='FACES')
            if not bm.faces: bm.free(); continue
            bm.transform(T @ o.matrix_world)
            for f in bm.faces: f.material_index = 0
            t = bpy.data.meshes.new('_t'); bm.to_mesh(t); bm.free()
            dst = por_mat.setdefault(m.name if m else '_sem', (bmesh.new(), m))[0]; dst.from_mesh(t)
            if not any(k in o.name for k in NAO_COLIDE): col_bm.from_mesh(t)
            bpy.data.meshes.remove(t)
        o.evaluated_get(dg).to_mesh_clear()
    obs = []
    for k, (bm, m) in por_mat.items():
        me = bpy.data.meshes.new('Praca_Casa2_LP_' + k); bm.to_mesh(me); bm.free()
        if m: me.materials.append(m)
        ob = bpy.data.objects.new(me.name, me); tmp.objects.link(ob); obs.append(ob)
    # colisão: malha simplificada (sem UV/material), dizimada e com vértices soldados
    bmesh.ops.remove_doubles(col_bm, verts=col_bm.verts, dist=0.01)
    cm = bpy.data.meshes.new('Praca_Casa2_LP_COL'); col_bm.to_mesh(cm); col_bm.free()
    for l in list(cm.uv_layers): cm.uv_layers.remove(l)
    co = bpy.data.objects.new('Praca_Casa2_LP_COL', cm); tmp.objects.link(co); co['colisor'] = 'malha'
    dmc = co.modifiers.new('d', 'DECIMATE'); dmc.ratio = 0.35
    t0 = tri_de(obs)
    exportar(obs + [co], OUT + '/Praca_Casa2_LP.glb', 'AUTO')
    for o in obs:
        if len(o.data.polygons) >= 200 and not o.name.endswith(('Arvore1', 'Arvore2', 'Arvore3', 'Portao')):
            md = o.modifiers.new('lod', 'DECIMATE'); md.ratio = 0.2
    exportar(obs, OUT + '/Praca_Casa2_LP_LOD1.glb', 'NONE')   # mesmos materiais (por nome) do LOD0: texturas não se repetem
    dg = bpy.context.evaluated_depsgraph_get()
    t1 = sum(len(o.evaluated_get(dg).to_mesh().loop_triangles) for o in obs)
    tc = len(co.evaluated_get(dg).to_mesh().loop_triangles)
    relatorio.append(('Praca_Casa2_LP', 'mansao', 304547, t0, t1, round(os.path.getsize(OUT + '/Praca_Casa2_LP.glb') / 1e3),
                      round(os.path.getsize(OUT + '/Praca_Casa2_LP_LOD1.glb') / 1e3), 'colisor_tri', tc, 'malhas', len(obs)))
    limpar()


if QUAIS in ('mansao', 'tudo'): exportar_mansao()
if QUAIS in ('predios', 'tudo'): exportar_predios(globals().get('SO'))
json.dump(relatorio, open(OUT + f'/relatorio_export_{QUAIS}.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
print(relatorio)
