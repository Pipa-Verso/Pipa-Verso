# 12/11/2026: lê (sem alterar) as ações APROVADAS dos cães do perseguicao_APROVADA_2026-11-12.blend e grava, por ação, a pose de
# TODOS os ossos (espaço da armadura, cabeça do osso + quaternion) em cada quadro 0..N (o quadro N = o 0: fecha o ciclo), o repouso,
# a pipa (se houver) e medidas do Blender para comparar no Unity (almofada mais baixa de cada pata por quadro, chão z = 0).
import bpy, json, math
from mathutils import Vector
sc = bpy.context.scene
OUT = "D:/Pipa Verse/Pipa-Verse/tools/perseguicao/unity_anim/dados/"
ACOES = [("cur_gamerig", "cao_cur_galope_8ms", None), ("german_gamerig", "cao_german_galope_8ms", None),
         ("pug_gamerig", "cao_pug_galope_8ms", None), ("chihuahua_gamerig", "cao_chihuahua_galope_8ms", None),
         ("cur_pipa_gamerig", "cao_cur_pipa_boca_latindo", "Pipa_boca_cur")]
PATAS = {"FE": "DEF-front_toe.L", "FD": "DEF-front_toe.R", "TE": "DEF-toe.L", "TD": "DEF-toe.R"}
def q7(M):
    t = M.translation; q = M.to_quaternion(); return [round(t.x, 6), round(t.y, 6), round(t.z, 6), round(q.w, 7), round(q.x, 7), round(q.y, 7), round(q.z, 7)]
res = []
f0 = sc.frame_current
for armn, acn, pipan in ACOES:
    arm = bpy.data.objects[armn]; ac = arm.animation_data.action
    assert ac is not None and ac.name == acn, (armn, ac.name if ac else None)
    N = int(round(ac.frame_end - ac.frame_start + 1)); fs = int(ac.frame_start)
    malha = [c for c in arm.children if c.type == 'MESH'][0]
    vg = {g.index: g.name for g in malha.vertex_groups}
    # patas = vértices cujo osso DOMINANTE é o dedo/almofada da pata (a mesma regra do gerador: galope_cao._patas)
    idx = {k: [] for k in PATAS}
    for v in malha.data.vertices:
        if not v.groups: continue
        g = max(v.groups, key=lambda g: g.weight); n = vg.get(g.group, "")
        for k in PATAS:
            s_ = "L" if k[1] == "E" else "R"
            if not n.endswith("." + s_): continue
            if k[0] == "F" and (n.startswith(("DEF-front_toe", "DEF-f_")) or n == "DEF-front_foot.%s.001" % s_): idx[k].append(v.index)
            if k[0] == "T" and (n.startswith(("DEF-toe", "DEF-r_")) or n == "DEF-foot.%s.001" % s_): idx[k].append(v.index)
    Ainv = arm.matrix_world.inverted()
    ossos = [{"nome": b.name, "pai": b.parent.name if b.parent else "", "rest": q7(b.matrix_local)} for b in arm.data.bones]
    quadros = []; escmax = 0.0; patas = {k: [] for k in PATAS}; pipa = []
    ob = bpy.data.objects[pipan] if pipan else None
    for f in range(fs, fs + N + 1):
        sc.frame_set(f)
        lin = []
        for b in arm.data.bones:
            M = arm.pose.bones[b.name].matrix; s = M.to_scale(); escmax = max(escmax, max(abs(s.x - 1), abs(s.y - 1), abs(s.z - 1)))
            lin += q7(M)
        quadros.append(lin)
        dg = bpy.context.evaluated_depsgraph_get(); me = malha.evaluated_get(dg).to_mesh(); Mw = Ainv @ malha.matrix_world
        for k, ids in idx.items():
            pts = [Mw @ me.vertices[i].co for i in ids]; p = min(pts, key=lambda p: p.z)
            patas[k].append([round(p.x, 5), round(p.y, 5), round(p.z, 5)])
        malha.evaluated_get(dg).to_mesh_clear()
        if ob: pipa.append(q7(Ainv @ ob.matrix_world))
    d = {"acao": acn, "rig": armn, "fps": sc.render.fps, "n": N, "ossos": ossos, "quadros": quadros, "patas_blender": patas,
         "n_vert_patas": {k: len(v) for k, v in idx.items()}}
    if ob:
        xs = [v.co for v in ob.data.vertices]
        d["pipa"] = {"objeto": ob.name, "acao": ob.animation_data.action.name, "quadros": pipa,
                     "min": [min(v[i] for v in xs) for i in range(3)], "max": [max(v[i] for v in xs) for i in range(3)]}
    with open(OUT + acn + ".json", "w", encoding="utf-8") as fp: json.dump(d, fp, separators=(",", ":"))
    # velocidade da almofada no apoio (Blender), para conferir
    vel = []
    for k, L in patas.items():
        for i in range(N):
            if L[i][2] < 0.004 and L[i + 1][2] < 0.004: vel.append((L[i + 1][1] - L[i][1]) * sc.render.fps)
    res.append(f"{acn}: {len(ossos)} ossos, {N} q a {sc.render.fps} q/s, escala≠1 máx {escmax:.2e}, pipa={'sim' if ob else 'não'}, "
               f"patas verts {d['n_vert_patas']}, vel. almofada no apoio (y, m/s) méd {sum(vel)/max(1,len(vel)):.3f} [{min(vel) if vel else 0:.3f}..{max(vel) if vel else 0:.3f}] n={len(vel)}, "
               f"min z patas mm {min(p[2] for L in patas.values() for p in L)*1000:.2f}")
sc.frame_set(f0)
print("\n".join(res))
