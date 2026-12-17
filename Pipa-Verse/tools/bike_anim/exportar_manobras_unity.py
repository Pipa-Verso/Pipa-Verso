# Exporta as manobras BMX *_APROVADA para o Unity (ordem do Eduardo, 18/10/2026) — SÓ para tools/manobras/unity/Resources/BMX
# (nada em Assets). Por manobra:
#   bmx_<id>.json       corpo: MESMO formato/referencial de pose_bmx_bunnyhop.json (exportador do skate, com os Twist)
#   bmx_<id>_bike.json  bike no MESMO referencial do corpo (origem do armature = origem da BMX no repouso, chão sob o pedivela),
#                       eixos do Unity (x direita, y cima, z frente): pos[N*3], rot[N*4] (x,y,z,w), theta/roda (rad, convenção
#                       do Bicicleta.cs), pecas[{nome, pos, rot}] locais à bike, avanco_m, giro_final_graus, decola, pousa, rampa, pegs
#   indice.json
# Bike/peças: matriz da bike NO REFERENCIAL (T(−O)·M_mundo) direto do quadro — nunca (M_f·M0⁻¹)@ponto local (erro de 14/10).
import bpy, json, math, os
from mathutils import Vector, Matrix, Quaternion
OUT = r"D:/Pipa Verse/Pipa-Verse/tools/manobras/unity/Resources/BMX/"; os.makedirs(OUT, exist_ok=True)
exec(open(r"D:/Pipa Verse/Pipa-Verse/tools/skate_anim/exportar_pose_json_skate.py", encoding="utf-8").read())
IDS = ["manual", "nose_manual", "endo", "track_stand", "hop_180", "hop_360", "one_hander", "one_footer",
       "wheelie_andando", "fakie", "half_cab", "no_footer", "tabletop",
       "hop_barspin", "double_barspin", "truckdriver", "backflip", "hang_five", "hitchhiker", "peg_wheelie", "seat_grab", "superman_seat_grab"]
LACO = {"manual", "nose_manual", "track_stand", "wheelie_andando", "fakie", "hang_five", "hitchhiker", "peg_wheelie"}
PEGS = {"hang_five", "hitchhiker", "peg_wheelie"}; RAMPA = {"backflip"}
PEDALA = {"wheelie_andando": 36}                      # quadros por volta do pedivela
G = bpy.data.objects["Genies"]; BR = bpy.data.objects["BMX_Azul"]; sc = bpy.context.scene
PECAS = {o.name: o for o in BR.children}
O = G.matrix_world.translation.copy(); O.z = 0.0
TH0 = math.pi / 2                                      # pedais nivelados, pé direito na frente (−y)
GIRA = {n for n in PECAS if n.startswith(("Crankset", "Dental", "Pedal", "Chain", "Back Wheel", "Hear"))}   # pedivela/pedais/roda de trás (theta/roda)


def vU(v): return [round(-v.x, 5), round(v.z, 5), round(-v.y, 5)]
def qU(q): return _q_unity(q)
def sl(ad, a):
    ad.action = a
    if a is not None and hasattr(ad, "action_slot") and a.slots: ad.action_slot = a.slots[0]


def loc0(n):
    """Local da peça no repouso da manobra parada (pedivela a TH0): o que o gerador grava em BR['loc_th0_<peça>']."""
    v = list(BR["loc_th0_" + n]); return Matrix([v[k * 4:k * 4 + 4] for k in range(4)])


G.animation_data_create(); BR.animation_data_create()
for o in PECAS.values(): o.animation_data_create()
REP = {n: loc0(n) for n in PECAS}
indice = []; LOG = []
for o in [BR] + list(PECAS.values()): sl(o.animation_data, None)
BR.matrix_world = Matrix.Translation(O)
for n, o in PECAS.items(): o.matrix_local = REP[n]
bpy.context.view_layer.update()
def _baixo_rep(n):
    o = PECAS[n]; dg = bpy.context.evaluated_depsgraph_get(); me = o.evaluated_get(dg).to_mesh(); M = o.matrix_world
    z = min((M @ v.co).z for v in me.vertices); o.evaluated_get(dg).to_mesh_clear(); return z
CHAO_REP = min(_baixo_rep("Back Wheel"), _baixo_rep("Front Wheel"))
for mid in IDS:
    corpo = "bmx_%s_APROVADA" % mid; bike = "bmx_%s_bike_APROVADA" % mid
    pecas_ac = {n: (bpy.data.actions.get(f"bmx_{mid}_peca_{n}_APROVADA") or bpy.data.actions.get(f"bmx_{mid}_guidao_{n}_APROVADA")) for n in PECAS}
    pecas_ac = {n: a for n, a in pecas_ac.items() if a}
    d = exportar(corpo, G, OUT + f"bmx_{mid}.json")
    N = d["quadros"]; f0 = int(bpy.data.actions[corpo].frame_range[0])
    sl(G.animation_data, bpy.data.actions[corpo]); sl(BR.animation_data, bpy.data.actions[bike])
    for n, o in PECAS.items(): sl(o.animation_data, pecas_ac.get(n))
    pos, rot, theta, roda, alt = [], [], [], [], []
    mov = sorted(n for n in pecas_ac if n not in GIRA)          # peças que se mexem além de pedivela/pedais/rodas
    pp = {n: {"nome": n, "pos": [], "rot": [], "repouso_pos": vU(REP[n].translation), "repouso_rot": qU(REP[n].to_3x3().to_quaternion())} for n in mov}
    no_ar = []; err_mao = []
    for f in range(f0, f0 + N):
        sc.frame_set(f)
        for n, o in PECAS.items():
            if n not in pecas_ac: o.matrix_local = REP[n]
        bpy.context.view_layer.update()
        Mb = Matrix.Translation(-O) @ BR.matrix_world                   # bike no referencial do corpo
        pos += vU(Mb.translation); rot += qU(Mb.to_3x3().normalized().to_quaternion())
        th = TH0 + (2 * math.pi * (f - f0) / PEDALA[mid] if mid in PEDALA else 0.0)
        theta.append(round(th, 5)); roda.append(round(2 * (th - TH0), 5))
        for n in mov:
            L = PECAS[n].matrix_local
            pp[n]["pos"] += vU(L.translation); pp[n]["rot"] += qU(L.to_3x3().normalized().to_quaternion())
        # rodas no chão? (ponto mais baixo de cada pneu)
        def baixo(n):
            o = PECAS[n]; dg = bpy.context.evaluated_depsgraph_get(); me = o.evaluated_get(dg).to_mesh(); M = o.matrix_world
            z = min((M @ v.co).z for v in me.vertices); o.evaluated_get(dg).to_mesh_clear(); return z
        zt, zf = baixo("Back Wheel"), baixo("Front Wheel"); alt.append(max(zt, zf))
        no_ar.append((zt, zf))
        # conferência: manopla direita (pela bike exportada × repouso) × mão direita do corpo, no Blender e recomposta
        grip_w = PECAS["Grip.001"].matrix_world.translation if "Grip.001" in PECAS else None
        # manopla recomposta pelos dados exportados (bike pos/rot × local da manopla) × a mesma manopla no Blender
        loc_g = PECAS["Grip.001"].matrix_local.translation
        qb = Quaternion((rot[-1], rot[-4], rot[-3], rot[-2])); pb = Vector(pos[-3:])
        rec = pb + qb @ Vector(vU(loc_g)); ref = Vector(vU(Matrix.Translation(-O) @ grip_w))
        knuckle = Vector(vU(Matrix.Translation(-O) @ (G.matrix_world @ G.pose.bones["RightHandMiddle1"].head)))
        err_mao.append((f - f0, (rec - ref).length, (knuckle - ref).length, (knuckle - rec).length))
        ultimo_yaw = math.degrees(math.atan2(2 * (qb.w * qb.y + qb.x * qb.z), 1 - 2 * (qb.y * qb.y + qb.x * qb.x)))
    _ct = CHAO_REP                                                    # chão = pneu da bike em repouso
    abaixo = min(min(z) for z in no_ar) - CHAO_REP
    # o empino gira em volta do contato e o eixo desce R(1−cos θ): o pneu entraria no chão → bike E corpo sobem juntos o que faltar
    sobe_q = [max(0.0, CHAO_REP - min(z)) for z in no_ar]
    for i, dz in enumerate(sobe_q):
        pos[3 * i + 1] = round(pos[3 * i + 1] + dz, 5)
    _c = json.load(open(OUT + f"bmx_{mid}.json", encoding="utf-8"))
    for i, dz in enumerate(sobe_q): _c["quadril"][3 * i + 1] = round(_c["quadril"][3 * i + 1] + dz, 5)
    json.dump(_c, open(OUT + f"bmx_{mid}.json", "w", encoding="utf-8"), ensure_ascii=False, separators=(",", ":"))
    corr_max = max(sobe_q)
    no_ar = [(zt > _ct + 0.01 and zf > _ct + 0.01) for zt, zf in no_ar]
    decola = next((i for i in range(N) if no_ar[i]), -1)
    pousa = next((i for i in range(decola + 1, N) if not no_ar[i]), -1) if decola >= 0 else -1
    yaw0 = Quaternion(rot[3:4] + rot[0:3]) if False else None
    q_fim = Matrix.Translation(-O) @ BR.matrix_world
    giro = math.degrees(q_fim.to_euler('XYZ').z)
    acao_b = bpy.data.actions[bike]
    yaw_keys = None
    giro_final = {"hop_180": 180, "half_cab": -180, "hop_360": 360, "truckdriver": 360}.get(mid, 0)   # roteiros (yaw total)
    avanco = round((Matrix.Translation(-O) @ BR.matrix_world).translation.y * -1, 4) if False else 0.0
    bd = {"quadros": N, "fps": 30, "laco": mid in LACO, "pos": pos, "rot": rot, "theta": theta, "roda": roda,
          "pecas": [pp[n] for n in mov], "avanco_m": 0.0, "giro_final_graus": giro_final, "decola": decola, "pousa": pousa,
          "rampa": mid in RAMPA, "pegs": mid in PEGS,
          "nota": "referencial = origem da BMX no repouso (chão sob o pedivela), mesmo do corpo; eixos do Unity (x dir, y cima, z frente); "
                  "rot = quaternion x,y,z,w; peças: localPosition/localRotation absolutos no espaço do Unity (repouso_* = quadro parado)"}
    json.dump(bd, open(OUT + f"bmx_{mid}_bike.json", "w", encoding="utf-8"), separators=(",", ":"))
    indice.append({"id": mid, "quadros": N, "laco": mid in LACO, "decola": decola, "pousa": pousa, "rampa": mid in RAMPA, "pegs": mid in PEGS,
                   "giro_final_graus": giro_final, "avanco_m": 0.0})
    # leitura de volta: quadros, NaN, alturas, mão×manopla (q de chão e de voo)
    c = json.load(open(OUT + f"bmx_{mid}.json", encoding="utf-8")); b = json.load(open(OUT + f"bmx_{mid}_bike.json", encoding="utf-8"))
    nan = any(x != x for x in c["rot"] + c["quadril"] + b["pos"] + b["rot"] + b["theta"])
    hmax = max(b["pos"][1::3]); ok_q = (c["quadros"] == N == b["quadros"] == len(b["pos"]) // 3 == len(b["rot"]) // 4 == int(bpy.data.actions[corpo].frame_range[1]) - f0 + 1)
    q_chao = 0; q_voo = (decola + pousa) // 2 if decola >= 0 else -1
    em = {q: (round(e * 1000, 2), round(k1 * 1000, 1), round(k2 * 1000, 1)) for q, e, k1, k2 in err_mao if q in (q_chao, q_voo)}
    LOG.append(f"{mid:20s} q {N:3d} | laço {str(mid in LACO):5s} | voo {decola:3d}–{pousa:3d} | bike: altura máx origem {hmax:.3f} m, ponto mais alto dos pneus {max(alt):.3f} m | "
               f"pneu abaixo do chão no blend {abaixo*1000:.1f} mm → corrigido subindo bike+corpo até {corr_max*1000:.1f} mm | peças {len(mov)} | NaN {nan} | quadros batem {ok_q} | yaw final (dados) {ultimo_yaw:.0f}° | manopla D recomposta×Blender, nó dos dedos×manopla Blender/recomposta (mm) {em}")
json.dump(indice, open(OUT + "indice.json", "w", encoding="utf-8"), indent=1, ensure_ascii=False)
# wheelie q0 × pedalar sentado aprovado (mesmo ângulo do pedivela θ = π/2 → q9 do ciclo de 36)
ps = bpy.data.actions.get("pedalar_sentado_bmx_APROVADA")
if ps:
    sl(G.animation_data, bpy.data.actions["bmx_wheelie_andando_APROVADA"]); sl(BR.animation_data, bpy.data.actions["bmx_wheelie_andando_bike_APROVADA"])
    sc.frame_set(0); bpy.context.view_layer.update()
    Mb = Matrix.Translation(-O) @ BR.matrix_world; Bi = Mb.inverted()
    hip_w = Bi @ (Matrix.Translation(-O) @ (G.matrix_world @ G.pose.bones["Hips"].head))
    pit = math.degrees(Mb.to_euler().x)
    sl(G.animation_data, ps); sl(BR.animation_data, None); BR.matrix_world = Matrix.Translation(O); sc.frame_set(9); bpy.context.view_layer.update()
    hip_s = Matrix.Translation(-O) @ (G.matrix_world @ G.pose.bones["Hips"].head)
    LOG.append(f"wheelie q0 × pedalar_sentado q9 (θ=π/2): quadril no referencial da bike {tuple(round(v, 3) for v in hip_w)} × {tuple(round(v, 3) for v in hip_s)} "
               f"(dif {(hip_w - hip_s).length*1000:.0f} mm); bike do wheelie a {pit:.1f}° de pitch no q0 (sentado = 0°)")
print("\n".join(LOG)); print("arquivos em", OUT)
