# O12G lote B — gera os prédios restantes (um por vez): importa o original no "estúdio", mede, gera o low poly na mesma
# pegada/altura, tira as duas fotos no mesmo ângulo, apaga o original (fica só 1 original por tipo, ao lado do seu low poly).
# Uso no Blender (MCP): exec com INICIO/FIM definidos antes. Grava/atualiza predios_params.json.
import bpy, json, os, mathutils, random
BASE = r'D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12g'
ASSETS = r'D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenario/'
FOT = BASE + '/fotos/'
g = {}; exec(open(BASE + '/gerador_predios.py', encoding='utf-8').read(), g)
foto = bpy.app.driver_namespace['o12g_foto']
sc = bpy.context.scene; vl = bpy.context.view_layer
lista = json.load(open(BASE + '/predios_lista.json', encoding='utf-8'))['predios']
FEITOS_A = {'libertad_-_edificio_c.glb', 'Predio_Q21_047.glb', '52_residential_complex_modern_apartment_bui.glb'}
pend = [r for r in sorted(lista, key=lambda r: (r['tipo'], r['arq'])) if r['arq'] not in FEITOS_A]
PARAMS = BASE + '/predios_params.json'
params = json.load(open(PARAMS, encoding='utf-8')) if os.path.exists(PARAMS) else {}
CORES = list(g['PALETA_REBOCO']); PASTS = list(g['PALETA_PASTILHA'])
REPRES = {'C': 'Predio_Q3_032.glb', 'D': 'Predio_Q21_048.glb', 'F': '72_high_rise_office_building.glb',
          'G': '83_residential_complex_modern_apartment_bui.glb', 'H': '70_commercial_building.glb', 'I': '203_genipabu_build.glb',
          'J': '93_mega_moduler_apartment_building.glb'}


def col(n):
    c = bpy.data.collections.get(n) or bpy.data.collections.new(n)
    if c.name not in sc.collection.children: sc.collection.children.link(c)
    return c


def so(nomes):
    for lc in vl.layer_collection.children: lc.exclude = lc.name not in nomes


def caixa_de(objs, so_predio=False):
    """Caixa em metros. so_predio: ignora calçada/chão (peça com menos de 0,6 m de altura) e postes/placas (pegada < 2 m²),
    para a pegada ser a do PRÉDIO e não a da calçada que veio junto no arquivo do Sketchfab."""
    lo = mathutils.Vector((1e9,) * 3); hi = -lo
    for o in objs:
        if o.type == 'MESH' and so_predio:
            bb = [o.matrix_world @ mathutils.Vector(v) for v in o.bound_box]
            dx = max(v.x for v in bb) - min(v.x for v in bb); dy = max(v.y for v in bb) - min(v.y for v in bb); dz = max(v.z for v in bb) - min(v.z for v in bb)
            if dz < 0.6 or dx * dy < 2.0:
                continue
        if o.type == 'MESH':
            for v in o.bound_box:
                w = o.matrix_world @ mathutils.Vector(v); lo = mathutils.Vector(map(min, lo, w)); hi = mathutils.Vector(map(max, hi, w))
    return lo, hi


todos = col('LowPoly_Predios_Novos')
est = col('Estudio_Original')
EST = mathutils.Vector((600, 600, 0))
for idx in range(INICIO, min(FIM, len(pend))):
    r = pend[idx]; arq = r['arq']; nome = os.path.splitext(arq)[0]
    sub = {'Predio_': 'ReeloCity/PrediosCentro/Reais/', 'T31_': 'ReeloCity/PrediosCentro/T31/', 'Predio1': 'CasasNovas/'}
    pasta = next((v for k, v in sub.items() if arq.startswith(k)), 'ReeloCity/PrediosCentro/')
    vl.active_layer_collection = vl.layer_collection.children[est.name]
    antes = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=ASSETS + pasta + arq)
    novos = [o for o in bpy.data.objects if o not in antes]
    lo, hi = caixa_de(novos, so_predio=True)
    lo_t, hi_t = caixa_de(novos)
    if lo.x > 1e8: lo, hi = lo_t, hi_t
    velho = bpy.data.objects.get('LP_' + nome)
    if velho: bpy.data.objects.remove(velho, do_unlink=True)
    d = EST - mathutils.Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z))
    for o in novos:
        if o.parent is None: o.location += d
    W, D, H = hi.x - lo.x, hi.y - lo.y, hi.z - lo.z
    centro_glb = [round((lo.x + hi.x) / 2, 3), round((lo.y + hi.y) / 2, 3), round(lo.z, 3)]  # Blender, antes de mover (glb na origem)
    calcada = round(max(hi_t.x - lo_t.x - W, hi_t.y - lo_t.y - D), 2)  # quanto de calçada/poste o arquivo trazia
    tri0 = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in novos if o.type == 'MESH')
    rnd = random.Random(1000 + idx)
    cor = CORES[(idx * 3 + rnd.randrange(3)) % len(CORES)]; past = PASTS[(idx * 5 + rnd.randrange(2)) % len(PASTS)]
    sem = 1000 + idx
    def _tipo(l, p_, h):  # mesma regra de lista_tipos.py, agora com a pegada só do prédio
        big = max(l, p_)
        if h <= 14.5: return 'I' if l * p_ >= 600 else 'A'
        if h > 60: return 'H'
        if h > 36: return 'G'
        if h > 32: return 'F'
        if big >= 30: return 'J'
        if h <= 17: return 'B'
        if h <= 23: return 'C'
        if h <= 26: return 'D'
        return 'E'
    tp = _tipo(W, D, H)
    lp = g['predio']('LP_' + nome, W, D, H, tp, cor, past, sem, todos, EST)
    t1 = g['tri'](lp)
    dist = max(H * 1.9, max(W, D) * 1.7, 32); alvo = (EST.x, EST.y, H * 0.45)
    # fotos: original sozinho, depois o low poly sozinho, mesmo ângulo
    so([est.name]); foto(FOT + f'tipo{tp}_{nome}_0_original.png', alvo, dist, 15, -30)
    so([todos.name]); 
    for o in todos.objects: o.hide_set(o != lp)
    foto(FOT + f'tipo{tp}_{nome}_0_lowpoly.png', alvo, dist, 15, -30)
    for o in todos.objects: o.hide_set(False)
    for lc in vl.layer_collection.children: lc.exclude = False
    params[nome] = dict(arq=pasta + arq, tipo=tp, W=round(W, 3), D=round(D, 3), H=round(H, 3), cor=cor, past=past, semente=sem,
                        tri_original=tri0, tri_lowpoly=t1, caixa=lp['o12g_caixa'], calcada_fora=calcada, centro_no_glb_blender=centro_glb)
    # o representante do tipo fica guardado ao lado do seu low poly; os outros originais saem
    if arq == REPRES.get(tp) and not bpy.data.collections.get('Original_Tipo_' + tp):
        c2 = col('Original_Tipo_' + tp)
        for o in novos:
            for cc in list(o.users_collection): cc.objects.unlink(o)
            c2.objects.link(o)
        params[nome]['representante'] = True
    else:
        bpy.data.batch_remove(novos)
    bpy.data.orphans_purge(do_recursive=True)
    json.dump(params, open(PARAMS, 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
print('feitos', INICIO, min(FIM, len(pend)), 'de', len(pend))
