# Passo G (20/10/2026): pele escondida debaixo de cada peça (igual ao Genies: escondeBase).
# Um vértice do corpo está coberto por uma peça se o raio que sai dele (pela normal) acerta a peça a até 6 cm.
# Triângulo escondido = os 3 vértices cobertos pela MESMA peça. Grava grupos "esconde_<peça>" e um Mask para a prévia.
import bpy, numpy as np, json
from mathutils import Vector
from mathutils.bvhtree import BVHTree
D = r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar/dados/"
rig = bpy.data.objects['Digo_novo_rig']; rig.data.pose_position = 'REST'
PECAS = ['P_camiseta', 'P_bermuda', 'P_meiaE', 'P_meiaD', 'P_tenisE', 'P_tenisD']
bv = {}
for p in PECAS:
    me = bpy.data.objects[p].data
    bv[p] = BVHTree.FromPolygons([v.co.copy() for v in me.vertices], [tuple(f.vertices) for f in me.polygons])
saida = {}
for nome in ['D_corpo', 'D_rosto']:
    ob = bpy.data.objects[nome]; me = ob.data
    cobre = {p: np.zeros(len(me.vertices), bool) for p in PECAS}
    for v in me.vertices:
        o = v.co + v.normal * 0.0005
        for p in PECAS:
            for sentido in (1, -1):
                hit = bv[p].ray_cast(o, v.normal * sentido, 0.06 if sentido > 0 else 0.004)
                if hit[0] is not None: cobre[p][v.index] = True; break
    tri = np.array([tuple(f.vertices) for f in me.polygons])
    for g in [g for g in ob.vertex_groups if g.name.startswith('esconde')]: ob.vertex_groups.remove(g)
    todos = np.zeros(len(me.vertices), bool)
    saida[nome] = {}
    for p in PECAS:
        tf = cobre[p][tri].all(1)
        if p.startswith('P_meia') and nome == 'D_corpo':
            # meia + tênis cobrem o pé inteiro: tudo abaixo da boca da meia (1 cm de folga) fica escondido
            mo = bpy.data.objects[p]; zt = max(v.co.z for v in mo.data.vertices) - 0.012
            lado = 1 if p.endswith('E') else -1
            cz = np.array([me.vertices[i].co.z for i in range(len(me.vertices))]); cx = np.array([me.vertices[i].co.x for i in range(len(me.vertices))])
            tf |= (cz[tri].max(1) < zt) & (np.sign(cx[tri].mean(1)) == lado)
        saida[nome][p] = np.nonzero(tf)[0].tolist()
        vs = np.unique(tri[tf])
        g = ob.vertex_groups.new(name='esconde_' + p[2:]); g.add(vs.tolist(), 1.0, 'REPLACE')
        # vértice some na prévia só se todos os triângulos em volta estiverem escondidos
        todos[vs] = True
        print(nome, p, 'triângulos escondidos', int(tf.sum()))
    # prévia: some o vértice cujos triângulos estão todos escondidos por alguma peça
    esc = np.zeros(len(tri), bool)
    for p in PECAS: esc[saida[nome][p]] = True
    vis = np.zeros(len(me.vertices), bool); vis[np.unique(tri[~esc])] = True
    g = ob.vertex_groups.get('previa_visivel') or ob.vertex_groups.new(name='previa_visivel')
    g.remove(list(range(len(me.vertices)))); g.add(np.nonzero(vis)[0].tolist(), 1.0, 'REPLACE')
    md = ob.modifiers.get('Esconde') or ob.modifiers.new('Esconde', 'MASK')
    md.vertex_group = 'previa_visivel'
    # máscara antes do esqueleto para não mexer em nada da deformação
    ob.modifiers.move(ob.modifiers.find('Esconde'), 0)
json.dump(saida, open(D + "esconde_base.json", "w"))
print('ok')
