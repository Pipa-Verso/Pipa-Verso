# 27/11: conferência do APROVAR_segurar_carretel_rolinho_2026-11-26.blend aberto no Blender (pedido do coordenador):
# palma da mão esquerda para cima (quadros 0/30/60), Biomecanica 0–120 (pela linha do tempo NLA), mão×peça e antebraço/mão×corpo
# por BVH, fotos em close da mão (frente/lado/cima nos quadros 0/30/60) e gerais (0/30/60/90/120).
import bpy, math, os, json
from mathutils import Vector
from mathutils.bvhtree import BVHTree
RAIZ = r"D:\Pipa Verse\Pipa-Verse"
PASTA = RAIZ + r"\tools\pedidos_2026-11-26b\t06_rolinhos\blender\fotos_conferencia_27-11"
os.makedirs(PASTA, exist_ok=True)
exec(open(RAIZ + r"\tools\animacao\biomecanica.py", encoding="utf-8").read(), globals())
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; M = bpy.data.objects["Default"]
ad = G.animation_data
def upd(): bpy.context.view_layer.update()
# Biomecanica no repouso (NLA desligado só para medir o repouso)
nla = ad.use_nla; act = ad.action
ad.use_nla = False; ad.action = None
for pb in G.pose.bones: pb.matrix_basis.identity()
upd(); bio = Biomecanica(G)
ad.use_nla = nla; ad.action = act
def P(b): return (G.matrix_world @ G.pose.bones[b].matrix).translation.copy()
# palma: lado para onde os dedos dobram (no repouso: médio dobra para −Z do osso da mão? medido pelo vetor nó→ponta dobrado)
GR = {g.index: g.name for g in M.vertex_groups}
dono = {v.index: GR[max(v.groups, key=lambda x: x.weight).group] for v in M.data.vertices if v.groups}
MAO = {l: [i for i, n in dono.items() if n.startswith(l + "Hand")] for l in ("Left", "Right")}
PALMA = {l: [i for i, n in dono.items() if n.startswith(l + "HandBind") or n == l + "Hand"] for l in ("Left", "Right")}
MEMBRO = [i for i, n in dono.items() if n.startswith(("LeftForeArm", "RightForeArm", "LeftHand", "RightHand"))]
TRONCO = ("HipsBind", "SpineBind", "Spine1Bind", "Spine2Bind", "LeftUpLeg", "RightUpLeg")
DIRS = [Vector((0.31, 0.52, 0.79)).normalized(), Vector((-0.7, 0.2, -0.68)).normalized(), Vector((0.1, -0.95, 0.3)).normalized()]
def cruz(bvh, p, d):
    n = 0; o = p.copy()
    for _ in range(60):
        h = bvh.ray_cast(o, d, 2.0)
        if h[0] is None: break
        n += 1; o = h[0] + d * 1e-5
    return n
def dentro(bvh, p): return all(cruz(bvh, p, d) % 2 == 1 for d in DIRS)
def malha():
    dg = bpy.context.evaluated_depsgraph_get(); me = M.evaluated_get(dg).to_mesh(); W = M.matrix_world
    vw = [W @ v.co for v in me.vertices]; pol = [tuple(p.vertices) for p in me.polygons]
    M.evaluated_get(dg).to_mesh_clear(); return vw, pol
def bvh_obj(ob):
    dg = bpy.context.evaluated_depsgraph_get(); me = ob.evaluated_get(dg).to_mesh(); W = ob.matrix_world
    b = BVHTree.FromPolygons([W @ v.co for v in me.vertices], [tuple(p.vertices) for p in me.polygons]); ob.evaluated_get(dg).to_mesh_clear(); return b
rol = bpy.data.objects.get("APROVAR_rolinho"); car = bpy.data.objects.get("APROVAR_carretel_novo")
res = {"palma_para_cima": {}, "fora": [], "pior": {}, "mao_peca_mm": {}, "mao_dentro": 0, "membro_corpo_dentro": 0, "membro_corpo_min_mm": 9e3, "objetos_no_arquivo": sorted(o.name for o in bpy.data.objects if o.type in ('MESH', 'ARMATURE'))[:60]}
for f in range(0, 121):
    sc.frame_set(f); upd()
    m = bio.medir()
    for k, v in m.items():
        if k not in res["pior"] or abs(v) > abs(res["pior"][k][0]): res["pior"][k] = (round(v, 1), f)
    for k, v, lim in bio.fora(m): res["fora"].append((f, k, v))
    if f % 3: continue
    vw, pol = malha()
    peca = rol if f <= 60 else car
    if peca is not None:
        b = bvh_obj(peca); menor = 9.0
        for l in ("Left", "Right"):
            for i in MAO[l]:
                r = b.find_nearest(vw[i], 0.06)
                if r[0] is None: continue
                ins = r[3] < 0.02 and dentro(b, vw[i]); d = -r[3] if ins else r[3]
                res["mao_dentro"] += ins
                k = ("rolinho_" if f <= 60 else "carretel_") + l
                res["mao_peca_mm"][k] = min(res["mao_peca_mm"].get(k, 9e3), round(d * 1000, 1))
    tri = [p for p in pol if all(dono.get(x, "").startswith(TRONCO) for x in p)]
    bt = BVHTree.FromPolygons(vw, tri)
    for i in MEMBRO:
        r = bt.find_nearest(vw[i], 0.03)
        if r[0] is None: continue
        ins = dentro(bt, vw[i]); res["membro_corpo_dentro"] += ins
        res["membro_corpo_min_mm"] = min(res["membro_corpo_min_mm"], round((-r[3] if ins else r[3]) * 1000, 1))
    if f in (0, 30, 60):
        # palma para cima: normal média da palma (vértices da mão sem os dedos, do dorso para a palma) — mede pela direção do
        # nó do dedo médio dobrado: vetor da ponta do médio ao punho ⟂ ... simples: média das normais das faces da palma
        dg = bpy.context.evaluated_depsgraph_get(); me = M.evaluated_get(dg).to_mesh(); W = M.matrix_world.to_3x3()
        pal = set(PALMA["Left"]); n = Vector()
        cen = Vector()
        for p in me.polygons:
            if all(v in pal for v in p.vertices): n += (W @ p.normal) * p.area
        for i in pal: cen += W @ me.vertices[i].co
        M.evaluated_get(dg).to_mesh_clear()
        # a palma é o lado da mão virado para o rolinho: direção mão→rolinho
        para_rolinho = (rol.matrix_world.translation - P("LeftHand")).normalized() if rol else Vector((0, 0, 1))
        res["palma_para_cima"][f] = {"mao_para_rolinho_z": round(para_rolinho.z, 2),
                                    "rolinho_acima_da_mao_cm": round((rol.matrix_world.translation.z - P("LeftHand").z) * 100, 1) if rol else None,
                                    "dedos_medio_ponta_z_rel_cm": round(((G.matrix_world @ G.pose.bones["LeftHandMiddle3"].tail).z - P("LeftHandMiddle1").z) * 100, 1)}
res["fora"] = res["fora"][:20]
res["bio"] = "OK" if not res["fora"] else "FORA"
res["pior_bracos"] = {k: v for k, v in sorted(res["pior"].items()) if any(s in k for s in ("cotovelo", "punho", "ombro"))}
del res["pior"]
json.dump(res, open(PASTA + r"\numeros.json", "w", encoding="utf-8"), ensure_ascii=False, indent=1)
# ---- fotos (OpenGL pela câmera)
cam = bpy.data.objects.get("t06_cam_conf")
if cam is None:
    cd = bpy.data.cameras.new("t06_cam_conf"); cd.lens = 70; cam = bpy.data.objects.new("t06_cam_conf", cd); sc.collection.objects.link(cam)
antes = sc.camera; sc.camera = cam
sc.render.resolution_x = 900; sc.render.resolution_y = 900; sc.render.resolution_percentage = 100
Fw = (P("LeftToeBase") - P("LeftFoot")); Fw.z = 0; Fw.normalize(); Up = Vector((0, 0, 1)); Lw = (P("LeftUpLeg") - P("RightUpLeg")); Lw.z = 0; Lw.normalize()
def mirar(alvo, d, dist, lente):
    pos = alvo + d.normalized() * dist; cam.location = pos; cam.rotation_euler = (alvo - pos).to_track_quat('-Z', 'Y').to_euler()
    cam.data.lens = lente; cam.data.clip_start = 0.01
def foto(nome):
    win = bpy.context.window_manager.windows[0]; area = next(a for a in win.screen.areas if a.type == 'VIEW_3D')
    with bpy.context.temp_override(window=win, area=area, region=next(r for r in area.regions if r.type == 'WINDOW')):
        bpy.ops.render.opengl(view_context=False)
    bpy.data.images["Render Result"].save_render(os.path.join(PASTA, nome + ".png"))
fotos = []
for f in (0, 30, 60):
    sc.frame_set(f); upd(); mao = P("LeftHand").lerp(P("LeftHandMiddle2"), 0.6)
    for an, d in (("frente", Fw + Up * 0.15), ("lado", Lw + Fw * 0.3), ("cima", Up + Fw * 0.25)):
        mirar(mao, d, 0.45, 70); n = f"mao_q{f:03d}_{an}"; foto(n); fotos.append(n)
for f in (0, 30, 60, 90, 120):
    sc.frame_set(f); upd(); cen = P("Spine1")
    mirar(cen - Up * 0.1, Fw + Up * 0.1, 2.2, 50); n = f"geral_q{f:03d}"; foto(n); fotos.append(n)
sc.camera = antes
res["fotos"] = fotos
result = res
