import bpy, os, re, json
import numpy as np
R = r"D:\Pipa Verse\Pipa-Verse\cenarios\Mapa Relo City"
MAPAS = {"Arena": (r"Arena Relo\Arena_Reelo.blend", r"(?i)^Rua_asfalto"), "Centro": (r"Centro\Centro_Reelo.blend", r"^Rua_"),
         "LajeNova": (r"Laje nova\Laje_Nova.blend", r"(?i)asfalto|rua"), "Parque": (r"Parque Solto\Parque_Solto.blend", r"(?i)^Rua_"),
         "Praca": (r"Praça do vento\Praca_do_Vento.blend", r"(?i)^Asfalto_ruas")}
res = {}
for nome, (rel, padrao) in MAPAS.items():
    p = os.path.join(R, rel)
    with bpy.data.libraries.load(p, link=True) as (src, dst):
        dst.objects = [o for o in src.objects if re.search(padrao, o)]
    pts = []; nomes = []
    for o in dst.objects:
        if not o or o.type != 'MESH': continue
        me = o.data; co = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
        M = np.array(o.matrix_world); co = co @ M[:3, :3].T + M[:3, 3]
        pts.append(co); nomes.append(o.name)
    P = np.concatenate(pts); x0, x1, y0, y1 = P[:, 0].min(), P[:, 0].max(), P[:, 1].min(), P[:, 1].max()
    saidas = []
    for lado, eixo, val, outro in (("N", 1, y1, 0), ("S", 1, y0, 0), ("L", 0, x1, 1), ("O", 0, x0, 1)):
        q = P[np.abs(P[:, eixo] - val) < 1.0]
        if not len(q): continue
        s = np.sort(np.unique(np.round(q[:, outro], 1)))
        grupos = []; ini = s[0]; ant = s[0]
        for v in s[1:]:
            if v - ant > 3.0: grupos.append((ini, ant)); ini = v
            ant = v
        grupos.append((ini, ant))
        for a, b in grupos:
            if b - a < 3: continue
            zs = q[(q[:, outro] >= a) & (q[:, outro] <= b), 2]
            saidas.append(dict(lado=lado, centro=round(float((a + b) / 2), 2), largura=round(float(b - a), 2), borda=round(float(val), 2), z=round(float(zs.mean()), 3)))
    res[nome] = dict(limites=[round(float(v), 2) for v in (x0, x1, y0, y1)], saidas=saidas, objetos=nomes[:12])
    print("==", nome, "ruas", [round(float(v), 1) for v in (x0, x1, y0, y1)], "objs", len(nomes))
    for s_ in saidas: print("   ", s_)
    for l in list(bpy.data.libraries): bpy.data.batch_remove(ids=[l])
json.dump(res, open(r"D:\Pipa Verse\Pipa-Verse\tools\uniao\saidas_ruas.json", "w"), indent=1)
