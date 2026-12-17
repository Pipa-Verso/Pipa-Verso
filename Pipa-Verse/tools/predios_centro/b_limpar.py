# [19/10/2026] Blender (fila_predios): "eu quero somente os prédios". Em cada coleção importada por b_importar.py:
# 1) apaga malhas de entorno pelo nome/material (rua, calçada, faixa, praia, muro, chão, grama, carro, árvore, gente);
# 2) apaga o que fica FORA do corpo do prédio (centro fora da caixa das peças altas + 10%) e placas chatas maiores que ele;
# 3) prende tudo num vazio PREDIO_<nome> no pé-centro e converte unidade (altura > 400 = centímetro → ×0,01).
# Relatório: limpeza.json (removidas, altura e base em metros). Enfileira de novo numa linha por largura real.
import bpy, json, re
from mathutils import Vector
OUT = r"D:\Pipa Verse\Pipa-Verse\tools\predios_centro\limpeza.json"
FORA = re.compile(r"road|footpath|praia|beach|^lines|street|\brua\b|calcad|calçad|sidewalk|asphalt|asfalto|grass|grama|gramado|ground|terrain|terreno|\bchao\b|chão|floor_plane|muro|fence|cerca|\bcar\b|carro|vehicle|tree|arvore|árvore|plant_ext|people|person|human|pessoa|sky|ocean|water|agua", re.I)
def caixa(objs):
    cs = [o.matrix_world @ Vector(c) for o in objs for c in o.bound_box]
    return Vector([min(c[k] for c in cs) for k in range(3)]), Vector([max(c[k] for c in cs) for k in range(3)])
rel = {}; x_cursor = 0.0
for col in [c for c in bpy.data.collections if c.name not in ("Collection",)]:
    malhas = [o for o in col.all_objects if o.type == "MESH"]
    if not malhas: continue
    removidas = []
    for o in list(malhas):
        txt = o.name + " " + " ".join(m.name for m in o.data.materials if m)
        if FORA.search(txt): removidas.append(o.name); malhas.remove(o); bpy.data.objects.remove(o, do_unlink=True)
    if not malhas: rel[col.name] = {"erro": "tudo removido"}; continue
    bpy.context.view_layer.update()
    info = []
    for o in malhas:
        mn, mx = caixa([o]); info.append((o, mn, mx, mx - mn))
    alturas = sorted(d.z for _, _, _, d in info)
    hmax = alturas[-1]
    altas = [i for i in info if i[3].z >= 0.5 * hmax]
    cmn, cmx = caixa([i[0] for i in altas]); tam = cmx - cmn
    m = Vector((tam.x * 0.1 + 1e-3, tam.y * 0.1 + 1e-3, 0))
    area_core = max(tam.x * tam.y, 1e-6)
    for o, mn, mx, d in info:
        c = (mn + mx) / 2
        fora = c.x < cmn.x - m.x or c.x > cmx.x + m.x or c.y < cmn.y - m.y or c.y > cmx.y + m.y
        chata = d.z < 0.02 * hmax and d.x * d.y > 1.5 * area_core
        if fora or chata: removidas.append(o.name); malhas.remove(o); bpy.data.objects.remove(o, do_unlink=True)
    bpy.context.view_layer.update()
    mn, mx = caixa(malhas); h = mx.z - mn.z
    esc = 0.01 if h > 400 else 1.0
    vazio = bpy.data.objects.new("PREDIO_" + col.name[:50], None); col.objects.link(vazio)
    vazio.location = Vector(((mn.x + mx.x) / 2, (mn.y + mx.y) / 2, mn.z))
    bpy.context.view_layer.update()
    for o in [o for o in col.all_objects if o.parent is None and o is not vazio]:
        mw = o.matrix_world.copy(); o.parent = vazio; o.matrix_world = mw
    vazio.scale = (esc, esc, esc)
    larg = (mx.x - mn.x) * esc
    vazio.location = Vector((x_cursor + larg / 2, 0, 0)); x_cursor += larg + 8
    rel[col.name] = {"removidas": len(removidas), "nomes_removidos": removidas[:15], "escala": esc,
                     "larg": round(larg, 2), "prof": round((mx.y - mn.y) * esc, 2), "alt": round(h * esc, 2)}
json.dump(rel, open(OUT, "w", encoding="utf8"), ensure_ascii=False, indent=1)
print("limpos", len(rel))
