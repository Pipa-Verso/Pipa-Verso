# O12G — refaz no Blender (MCP) os 80 prédios do lote B a partir de predios_params.json (gerador determinístico),
# em grade (linhas por tipo, a partir de y = -260), sem reimportar originais. Usar depois de reabrir o .blend.
import bpy, json
BASE = r'D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12g'
g = {}; exec(open(BASE + '/gerador_predios.py', encoding='utf-8').read(), g)
P = json.load(open(BASE + '/predios_params.json', encoding='utf-8'))
sc = bpy.context.scene
col = bpy.data.collections.get('LowPoly_Predios_Novos') or bpy.data.collections.new('LowPoly_Predios_Novos')
if col.name not in sc.collection.children: sc.collection.children.link(col)
linha = {}; y0 = -260.0; feitos = []
for tp in 'ABCDEFGHIJ':
    x = 0.0
    for nome, p in P.items():
        if p['tipo'] != tp or str(p.get('lote', '')).startswith('A') or p['tipo'] == 'K': continue  # K: tipo_k_sobrado.py
        velho = bpy.data.objects.get('LP_' + nome)
        if velho: bpy.data.objects.remove(velho, do_unlink=True)
        ob = g['predio']('LP_' + nome, p['W'], p['D'], p['H'], tp, p['cor'], p['past'], p['semente'], col, (x + p['W'] / 2, y0, 0))
        p['tri_lowpoly'] = g['tri'](ob); feitos.append(nome)
        x += p['W'] + 10
    if x: y0 -= 70
json.dump(P, open(BASE + '/predios_params.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
print(len(feitos), 'prédios refeitos')
