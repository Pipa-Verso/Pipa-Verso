ACAO="queda_ko_frente"; FOTOS=(); BACIA=(); CONTATOS={"LeftPe":[(0,4)],"RightPe":[(0,3),(7,8)],"LeftMao":[(24,38)],"RightMao":[(25,38)]}
# Conferidor das reações GTA IV (15/10/2026) — uma passada, TODOS os quadros, todas as leis:
#  1) biomecânica (tools/animacao/biomecanica.py, classe Biomecanica) — todas as juntas, inclusive tornozelo ≤20 cima / ≤35 baixo
#  2) torção por junta do braço (ArmTwist3 > ForeArmTwist1..3 > Hand) ≤ 36°
#  3) distorção da malha: razão das arestas pose/repouso por região (esmagada < 0,6 / esticada > 1,5)
#  4) colisão (tools/animacao/colisao.py): braço×tronco, braço×braço, perna×tronco, perna×perna (mm)
#  5) chão: nenhum vértice abaixo do chão; partes em apoio (CONTATOS) encostadas na MALHA a ≤ 8 mm
#  6) tremor (vaivém de aceleração em quadros seguidos) nos ossos principais
#  7) fotos das poses-chave (FOTOS) de frente / lado direito / 3/4 + zoom das juntas (pernas e braços)
# Globais: ACAO, FOTOS (quadros), CONTATOS {"LeftPe": [(q0,q1)], "RightMao": [...], ...}, PASTA_FOTOS
import bpy, math, time
import numpy as np
from mathutils import Vector
T0 = time.time()
ACAO = globals()["ACAO"]; FOTOS = globals().get("FOTOS", ()); CONTATOS = globals().get("CONTATOS", {})
B = "D:/Pipa Verse/Pipa-Verse/tools/animacao/"
PASTA = globals().get("PASTA_FOTOS", B + "gta4_luta/fotos/")
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; ad = G.animation_data; ad.use_nla = False
CORPO = bpy.data.objects["Default"]; ROSTO = bpy.data.objects.get("unified-face")
W = G.matrix_world
def PH(b): return W @ G.pose.bones[b].head
P = PH
act = bpy.data.actions[ACAO]; q0, q1 = map(int, act.frame_range)

# ---- repouso (para Biomecanica e eixos)
ad.action = None
for pb in G.pose.bones: pb.matrix_basis.identity()
bpy.context.view_layer.update()
ns = {"__name__": "bio", "bpy": bpy}; exec(compile(open(B + "biomecanica.py", encoding="utf-8").read(), "biomecanica.py", "exec"), ns)
bio = ns["Biomecanica"](G)
Fw = (PH("LeftToeBase") - PH("LeftFoot")); Fw.z = 0; Fw.normalize()
Lw = (PH("LeftUpLeg") - PH("RightUpLeg")); Lw.z = 0; Lw.normalize()
CHAO = W.translation.z
_ev0 = CORPO.evaluated_get(bpy.context.evaluated_depsgraph_get()); _me0 = _ev0.to_mesh()     # repouso AVALIADO (com os modificadores)
R0 = np.empty(len(_me0.vertices) * 3); _me0.vertices.foreach_get("co", R0); R0 = R0.reshape(-1, 3); _ev0.to_mesh_clear()
ED = np.empty(len(CORPO.data.edges) * 2, dtype=np.int64); CORPO.data.edges.foreach_get("vertices", ED); ED = ED.reshape(-1, 2)
GRP = {gr.index: gr.name for gr in CORPO.vertex_groups}
DONO = [GRP[max(v.groups, key=lambda x: x.weight).group] if v.groups else "" for v in CORPO.data.vertices]
def regiao(n):
    n = n.replace("Bind", "")
    for l, s in (("Left", "E"), ("Right", "D")):
        for pre, nome in (("ForeArm", "cotovelo/antebraço"), ("Hand", "punho/mão"), ("Arm", "ombro/braço"), ("Shoulder", "ombro/braço"),
                          ("UpLeg", "quadril/coxa"), ("Leg", "joelho/canela"), ("Foot", "tornozelo/pé"), ("ToeBase", "tornozelo/pé")):
            if n.startswith(l + pre): return nome + " " + s
    if n.startswith(("Neck", "Head")): return "pescoço"
    if n.startswith("Hips"): return "quadril/bacia"
    return "tronco"
REG = np.array([regiao(d) for d in DONO]); REG_E = REG[ED[:, 0]]
L0 = np.linalg.norm(R0[ED[:, 0]] - R0[ED[:, 1]], axis=1); OKE = L0 > 0.003      # arestas < 3 mm (costuras/dobras) não contam

# ---- 1) biomecânica (todos os quadros)
pior_bio, fora_bio = bio.conferir_acao(ACAO)
ad.action = act

# ---- colisão
cns = {"__name__": "col", "bpy": bpy, "CORPO": CORPO, "P": P, "W": W, "PH": PH}
exec(compile(open(B + "colisao.py", encoding="utf-8").read(), "colisao.py", "exec"), cns)
medir_todos = cns["medir_todos"]

def tor(a, b):
    ra = G.data.bones[a].matrix_local.to_3x3().normalized(); rb = G.data.bones[b].matrix_local.to_3x3().normalized()
    wa = (W @ G.pose.bones[a].matrix).to_3x3().normalized(); wb = (W @ G.pose.bones[b].matrix).to_3x3().normalized()
    q = ((ra.inverted() @ rb).inverted() @ wa.inverted() @ wb).to_quaternion()
    t = math.degrees(2 * math.atan2(q.y, q.w)); return (t + 180) % 360 - 180

OS = ("Hips", "Spine2", "Head", "LeftHand", "RightHand", "LeftForeArm", "RightForeArm", "LeftFoot", "RightFoot", "LeftLeg", "RightLeg")
pos = {}; pior_tor = {}; dist = {}; col = {}; chao_pen = (0.0, q0); cont = {}
for fr in range(q0, q1 + 1):
    sc.frame_set(fr); bpy.context.view_layer.update()
    pos[fr] = {b: PH(b).copy() for b in OS}
    for l in ("Left", "Right"):
        for a, b in ((l + "ArmTwist3Bind", l + "ForeArmTwist1Bind"), (l + "ForeArmTwist1Bind", l + "ForeArmTwist2Bind"),
                     (l + "ForeArmTwist2Bind", l + "ForeArmTwist3Bind"), (l + "ForeArmTwist3Bind", l + "Hand")):
            if a not in G.pose.bones or b not in G.pose.bones: continue
            t = abs(tor(a, b)); k = l[0] + ":" + a.replace(l, "").replace("Bind", "") + ">" + b.replace(l, "").replace("Bind", "")
            if t > pior_tor.get(k, (0, 0))[0]: pior_tor[k] = (round(t, 1), fr)
    dg = bpy.context.evaluated_depsgraph_get(); ev = CORPO.evaluated_get(dg); me = ev.to_mesh()
    C = np.empty(len(me.vertices) * 3); me.vertices.foreach_get("co", C); C = C.reshape(-1, 3); ev.to_mesh_clear()
    r = np.linalg.norm(C[ED[:, 0]] - C[ED[:, 1]], axis=1)[OKE] / L0[OKE]
    for reg in np.unique(REG_E):
        rr = r[REG_E[OKE] == reg]
        d0 = dist.get(reg, [9.0, 0.0, 0, 0, q0, q0])
        if rr.min() < d0[0]: d0[0] = float(rr.min()); d0[4] = fr
        if rr.max() > d0[1]: d0[1] = float(rr.max()); d0[5] = fr
        d0[2] = max(d0[2], int((rr < 0.6).sum())); d0[3] = max(d0[3], int((rr > 1.5).sum())); dist[reg] = d0
    Mw = np.array(CORPO.matrix_world); Cw = C @ Mw[:3, :3].T + Mw[:3, 3]
    zmin = float(Cw[:, 2].min())
    if ROSTO is not None:
        evr = ROSTO.evaluated_get(dg); mr = evr.to_mesh(); Cr = np.empty(len(mr.vertices) * 3); mr.vertices.foreach_get("co", Cr)
        evr.to_mesh_clear(); Mr = np.array(ROSTO.matrix_world); zmin = min(zmin, float((Cr.reshape(-1, 3) @ Mr[:3, :3].T + Mr[:3, 3])[:, 2].min()))
    if CHAO - zmin > chao_pen[0]: chao_pen = (CHAO - zmin, fr)
    for parte, faixas in CONTATOS.items():
        if any(a <= fr <= b for a, b in faixas):
            l = "Left" if parte.startswith("Left") else "Right"
            ossos = (l + "Foot", l + "ToeBase") if parte.endswith("Pe") else (l + "Hand",)
            mask = np.array([d.startswith(ossos) for d in DONO])
            gap = float(Cw[mask, 2].min()) - CHAO
            c0 = cont.get(parte, [-9.0, 9.0, q0, q0])
            if gap > c0[0]: c0[0] = gap; c0[2] = fr
            if gap < c0[1]: c0[1] = gap; c0[3] = fr
            cont[parte] = c0
    m = medir_todos()
    for mb, alvos in m.items():
        for alvo, (pen, nrm, n, fundo) in alvos.items():
            k = mb + "×" + alvo
            if pen > col.get(k, (0.0, q0))[0]: col[k] = (pen, fr)
n = q1 - q0 + 1
# ---- 4b) mãos/antebraços × ROSTO (unified-face é outra malha: o colisao.py não pega punho dentro do nariz)
rosto_pen = (0.0, q0, "")
if ROSTO is not None:
    from mathutils.bvhtree import BVHTree
    _mask_m = np.array([d.startswith(("LeftHand", "RightHand", "LeftForeArm", "RightForeArm")) for d in DONO])
    for fr in range(q0, q1 + 1):
        sc.frame_set(fr); dg = bpy.context.evaluated_depsgraph_get()
        evr = ROSTO.evaluated_get(dg); mr = evr.to_mesh(); Mr = ROSTO.matrix_world
        fv = [Mr @ v.co for v in mr.vertices]; fp = [tuple(p.vertices) for p in mr.polygons]; evr.to_mesh_clear()
        arv = BVHTree.FromPolygons(fv, fp)
        ev = CORPO.evaluated_get(dg); me = ev.to_mesh(); Mc = CORPO.matrix_world
        for i in np.nonzero(_mask_m)[0]:
            v = Mc @ me.vertices[int(i)].co; loc, nrm, idx, dd = arv.find_nearest(v, 0.05)
            if loc is not None and (v - loc).dot(nrm) < 0 and dd > rosto_pen[0]: rosto_pen = (dd, fr, DONO[int(i)])
        ev.to_mesh_clear()
trem = []
for b in OS:
    acc = {k: ((pos[min(k + 1, q1)][b] - pos[k][b]) - (pos[k][b] - pos[max(k - 1, q0)][b])) for k in range(q0, q1 + 1)}
    for k in range(q0 + 1, q1):
        if min(acc[k].length, acc[k - 1].length, acc[k + 1].length) > 0.004 and acc[k].dot(acc[k - 1]) < 0 and acc[k].dot(acc[k + 1]) < 0: trem.append((b, k))

# ---- relatório
print(f"=== CONFERIDOR {ACAO}: {n} quadros ({n / sc.render.fps:.2f} s a {sc.render.fps} fps)")
print("1) " + ns["Biomecanica"].resumo(pior_bio, fora_bio))
def lim(k):
    base = k.split('_', 1)[1] if k.startswith(('Right_', 'Left_')) else k; return ns["LIMITES"][base]
folgas = sorted(((min(v - lim(k)[0], lim(k)[1] - v), k, v, f) for k, (v, f) in pior_bio.items()))
print("   juntas mais perto do limite:", "; ".join(f"{k} {v:+.1f}° q{f} (limite {lim(k)}, folga {fo:.1f}°)" for fo, k, v, f in folgas[:8]))
print("   tornozelos:", {k: pior_bio[k] for k in pior_bio if "tornozelo" in k}, "| joelhos:", {k: pior_bio[k] for k in pior_bio if "joelho_flex" in k or "joelho_rot" in k})
print("2) torção braço (≤36°):", "OK" if all(v[0] <= 36 for v in pior_tor.values()) else "FORA", {k: v for k, v in sorted(pior_tor.items(), key=lambda x: -x[1][0])[:4]})
pd = sorted(dist.items(), key=lambda x: min(x[1][0], 1 / max(x[1][1], 1e-6)))
import json, os
BASEJ = B + "gta4_luta/distorcao_base_aprovadas.json"
if globals().get("GRAVAR_BASE"):
    base = json.load(open(BASEJ, encoding="utf-8")) if os.path.exists(BASEJ) else {}
    for k, v in dist.items():
        b0 = base.get(k, [9.0, 0.0, 0, 0]); base[k] = [min(b0[0], v[0]), max(b0[1], v[1]), max(b0[2], v[2]), max(b0[3], v[3])]
    json.dump(base, open(BASEJ, "w", encoding="utf-8"), ensure_ascii=False, indent=1); print("base gravada com", ACAO)
base = json.load(open(BASEJ, encoding="utf-8")) if os.path.exists(BASEJ) else {}
ruins = [k for k, v in dist.items() if k in base and (v[2] > base[k][2] * 1.2 + 2 or v[3] > base[k][3] * 1.2 + 2 or v[0] < base[k][0] * 0.9 or v[1] > base[k][1] * 1.1)]
print("3) distorção da malha vs. linha de base das APROVADAS (arestas ≥3 mm; nº esmagadas<0,6/esticadas>1,5 e extremos por região):", "OK — nenhuma região pior que nas aprovadas" if not ruins else "PIOR que as aprovadas em " + ", ".join(f"{k} (agora {dist[k][2]}/{dist[k][3]} {dist[k][0]:.2f}…{dist[k][1]:.2f}, base {base[k][2]}/{base[k][3]} {base[k][0]:.2f}…{base[k][1]:.2f})" for k in ruins))
print("   " + "; ".join(f"{k} {v[0]:.2f} (q{v[4]})…{v[1]:.2f} (q{v[5]})" + (f" [{v[2]} esmag/{v[3]} estic]" if v[2] or v[3] else "") for k, v in pd[:8]))
cmax = max(col.values(), key=lambda x: x[0]) if col else (0, 0)
print("4) colisão (mm):", "; ".join(f"{k} {v[0] * 1000:.1f} q{v[1]}" for k, v in sorted(col.items(), key=lambda x: -x[1][0])))
print(f"4b) mão/antebraço × ROSTO: maior penetração {rosto_pen[0] * 1000:.1f} mm (q{rosto_pen[1]} {rosto_pen[2]})" + (" -> OK" if rosto_pen[0] < 0.001 else " -> FORA"))
print(f"5) chão: maior penetração {chao_pen[0] * 1000:.1f} mm (q{chao_pen[1]})")
for parte, (gmax, gmin, fmax, fmin) in cont.items():
    print(f"   contato {parte} {CONTATOS[parte]}: maior vão {gmax * 1000:.1f} mm (q{fmax}), mais fundo {gmin * 1000:.1f} mm (q{fmin}) -> {'OK' if gmax <= 0.008 and gmin >= -0.0015 else 'FORA'}")
print("6) TREMOR:", len(trem), trem[:10])

# ---- 7) fotos
if FOTOS:
    w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]; sp = area.spaces.active; rv = sp.region_3d
    ov = sp.overlay.show_overlays; sh0 = sp.shading.type
    sp.overlay.show_overlays = False; sp.shading.type = 'MATERIAL'; sc.render.resolution_x, sc.render.resolution_y = 560, 560
    vistas = (("frente", Fw + Vector((0, 0, 0.15))), ("lado", -Lw + Vector((0, 0, 0.10))), ("tres", Fw * 0.8 - Lw + Vector((0, 0, 0.35))))
    def foto(nome, centro, d, dist_):
        rv.view_location = centro; rv.view_distance = dist_; rv.view_perspective = 'PERSP'; rv.view_rotation = d.normalized().to_track_quat('Z', 'Y')
        with bpy.context.temp_override(window=w, area=area): bpy.ops.render.opengl(view_context=True)
        bpy.data.images["Render Result"].save_render(PASTA + nome)
    for fr in FOTOS:
        sc.frame_set(fr); bpy.context.view_layer.update()
        c = (PH("Hips") + PH("Head")) * 0.5; c.z = max(0.25, c.z)
        for nome, d in vistas: foto(f"{ACAO}_{fr:03d}_{nome}.png", c, d, 2.6)
        pern = (PH("LeftLeg") + PH("RightLeg") + PH("LeftFoot") + PH("RightFoot")) * 0.25
        foto(f"{ACAO}_{fr:03d}_zoom_pernas_lado.png", pern, -Lw + Vector((0, 0, 0.25)), 1.1)
        foto(f"{ACAO}_{fr:03d}_zoom_pernas_frente.png", pern, Fw + Lw * 0.3 + Vector((0, 0, 0.2)), 1.1)
        brac = (PH("LeftForeArm") + PH("RightForeArm") + PH("LeftHand") + PH("RightHand")) * 0.25
        foto(f"{ACAO}_{fr:03d}_zoom_bracos.png", brac, Fw * 0.6 - Lw * 0.5 + Vector((0, 0, 0.5)), 1.1)
        foto(f"{ACAO}_{fr:03d}_zoom_bracos_cima.png", brac, Fw * 0.2 + Lw * 0.6 + Vector((0, 0, 0.9)), 1.1)
    for fr in globals().get("BACIA", ()):                          # zoom da bacia/virilha/nádegas (4 lados, rente)
        sc.frame_set(fr); bpy.context.view_layer.update()
        c = (PH("Hips") + PH("LeftUpLeg") + PH("RightUpLeg")) / 3
        for nome, d in (("tras", -Fw + Vector((0, 0, 0.15))), ("lado_d", -Lw + Vector((0, 0, 0.05))), ("lado_e", Lw + Vector((0, 0, 0.05))),
                        ("baixo", Fw * 0.3 - Lw * 0.3 + Vector((0, 0, -0.35))), ("frente", Fw + Vector((0, 0, 0.3)))):
            foto(f"{ACAO}_{fr:03d}_zoom_bacia_{nome}.png", c, d, 0.85)
    sp.overlay.show_overlays = ov; sp.overlay.show_bones = False; sp.shading.type = sh0
    print("7) fotos:", len(FOTOS) * 7, "em", PASTA)
sc.frame_set(q0)
print(f"(conferidor {time.time() - T0:.0f} s)")
