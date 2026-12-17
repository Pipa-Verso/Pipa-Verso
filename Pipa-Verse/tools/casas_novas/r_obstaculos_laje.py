# Exporta (2D, posição do jogo) os triângulos das escadas, pontes, rampa, praça e pátio da Laje Nova:
# nenhuma casa nova pode ficar em cima deles. Saída: obstaculos_laje.json
import bpy, json
cols = ["LN_Escadas", "LN_Pontes", "LN_Rampa"]
extra = ["Praca_Piso", "Praca_Canteiro", "Patio_Festival"]
obs = [o for c in cols for o in bpy.data.collections[c].all_objects if o.type == 'MESH']
obs += [o for o in bpy.data.collections["Ctx_Laje"].all_objects if o.type == 'MESH' and any(o.name.startswith(e) for e in extra)]
dg = bpy.context.evaluated_depsgraph_get()
out = {}
for o in obs:
    ev = o.evaluated_get(dg); me = ev.to_mesh(); me.calc_loop_triangles()
    M = o.matrix_world
    vs = [M @ v.co for v in me.vertices]
    out[o.name] = [[[round(vs[i].x, 2), round(vs[i].y, 2)] for i in t.vertices] for t in me.loop_triangles]
    ev.to_mesh_clear()
json.dump(out, open(r"D:\Pipa Verse\Pipa-Verse\tools\casas_novas\obstaculos_laje.json", "w"))
print({k: len(v) for k, v in out.items()})
