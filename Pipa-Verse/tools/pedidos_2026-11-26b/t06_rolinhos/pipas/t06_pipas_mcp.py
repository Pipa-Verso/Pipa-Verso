# 27/11 (LEI do Eduardo: nada de lote/script longo no Blender; só chamadas curtas pelo MCP). Este arquivo só DEFINE funções
# (carregado uma vez em bpy.app.driver_namespace["t06"]); cada passo é uma chamada curta pelo MCP, uma pipa por vez:
#   ini() → param(nome, salvo) → maos(nome, phi_salvo) → dedos(nome, "Left") → dedos(nome, "Right") → gravar_conferir(nome, q0)
# A pose é PARADA (sem respiração): as contas pesadas são feitas só no quadro da pose.
import bpy, math, json, os
import numpy as np
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
RAIZ = r"D:\Pipa Verse\Pipa-Verse"
PASTA = RAIZ + r"\tools\pedidos_2026-11-26b\t06_rolinhos\pipas"
ARQ_RES = PASTA + r"\resultado_pipas_mcp.json"

def ini():
    # a linha do tempo (NLA) desligada antes: senão o "repouso" da Biomecanica sai da pose que a NLA está mostrando
    for o in bpy.data.objects:
        if o.animation_data is not None and (o.name == "Genies" or o.name.startswith("PEGA_")):
            o.animation_data.use_nla = False; o.animation_data.action = None
    G0 = bpy.data.objects["Genies"]
    for pb in G0.pose.bones: pb.matrix_basis.identity()
    bpy.context.view_layer.update()
    g = {"bpy": bpy, "MODELOS": []}
    exec(open(PASTA + r"\t06_pipas.py", encoding="utf-8").read(), g)
    for k, v in g["lib"].items(): g.setdefault(k, v)   # polegar, DEDOS etc. da biblioteca t06_pose_nova
    bpy.app.driver_namespace["t06g"] = g
    return g

def G_():
    g = bpy.app.driver_namespace.get("t06g")
    return g if g is not None else ini()

def param(nome, salvo=None, inicio=0, quantos=24):
    """prepara a pipa; com 'salvo' (inclinação, descida, lado, afastamento já achados) só aplica; senão testa 'quantos'
    candidatos a partir de 'inicio' (rosto livre, pipa longe do corpo, braço dentro da lei) e devolve o 1º que passa"""
    g = G_()
    pz = g["preparar_pose"](nome)
    if salvo:
        pz["pitch"], pz["drop"], pz["lat"], pz["afasta"] = salvo
        Mw = g["pose_frame"](nome, 0); rosto, _ = g["rosto_e_corpo"](pz, Mw, margem=0.03)
        return {"aplicado": salvo, "rosto": rosto}
    cands = []
    for incl in (0, 15, 30, 45, 60, 75):
        for drop in (0.0, 0.05, 0.10, 0.15):
            for lat in (0.0, 0.12, 0.24):
                for af in (0.24, 0.30):
                    cands.append((incl / 90 + drop / 0.15 * 0.6 + lat / 0.24 * 0.6 + (af - 0.24) / 0.06 * 0.2, incl, drop, lat, af))
    cands.sort()
    fatia = cands[inicio:inicio + quantos]
    VANT = [i for i, n in g["dono"].items() if n.startswith(("LeftForeArm", "RightForeArm"))]
    for custo, incl, drop, lat, af in fatia:
        pz["pitch"] = incl; pz["drop"] = drop; pz["lat"] = lat; pz["afasta"] = af
        Mw = g["pose_frame"](nome, 0)
        rosto, q = g["rosto_e_corpo"](pz, Mw, margem=0.03)
        if rosto: continue
        vw, pol = g["malha"]()
        tri = [p for p in pol if all(g["dono"].get(x, "").startswith(g["CORPO_N"]) for x in p)]
        bt = BVHTree.FromPolygons(vw, tri)
        if any((bt.find_nearest(Vector(v), 0.02)[0] is not None) for v in q[::7]): continue
        bvh = g["bvh_pipa"](pz["c"]); pts = g["pontos_mundo"](pz, Mw); ok = True; phis = {}
        for l in ("Left", "Right"):
            P0, o = pts[l]; melhor = None
            for phi in range(-90, 91, 15):
                Rm, no0, polo, y_t = g["pegar"](l, P0, o, Mw, bvh, phi)
                _, erro = g["mao_em"](l, Rm, no0, polo)
                m = g["bio"].medir(); nota = max(abs(m[l + "_punho"]) / 80, abs(m[l + "_punho_lat"]) / 30, m[l + "_cotovelo_flex"] / 140)
                if erro > 0.01: nota += 1
                if melhor is None or nota < melhor[0]: melhor = (nota, phi)
            if melhor[0] > 0.85: ok = False; break
            phis[l] = melhor[1]
            Rm, no0, polo, y_t = g["pegar"](l, P0, o, Mw, bvh, melhor[1]); g["mao_em"](l, Rm, no0, polo)
        if not ok: continue
        vw, pol = g["malha"]()
        if any((bvh.find_nearest(vw[i], 0.006)[0] is not None) for i in VANT): continue
        if any((bt.find_nearest(vw[i], 0.004)[0] is not None) for i in g["VMEMBRO"]): continue
        pz["phi_ok"] = phis
        return {"achou": (incl, drop, lat, af), "phi": phis}
    return {"continuar": inicio + quantos, "total": len(cands)}

def maos(nome, phi=None):
    """mão em cada ponta: giro dos dedos (phi) pelo menor punho (ou o já achado), mão encostada a 3–4 mm da pipa"""
    g = G_(); pz = g["POSE"][nome]; par = g["par"]
    Mw = g["pose_frame"](nome, 0); bvh = g["bvh_pipa"](pz["c"]); pts = g["pontos_mundo"](pz, Mw)
    phi = phi or pz.get("phi_ok")
    if not phi:
        phi = {}
        for l in ("Left", "Right"):
            P0, o = pts[l]; melhor = None
            for ph in range(-90, 91, 15):
                Rm, no0, polo, y_t = g["pegar"](l, P0, o, Mw, bvh, ph); g["mao_em"](l, Rm, no0, polo)
                m = g["bio"].medir(); nota = max(abs(m[l + "_punho"]) / 80, abs(m[l + "_punho_lat"]) / 30, m[l + "_cotovelo_flex"] / 140)
                if melhor is None or nota < melhor[0]: melhor = (nota, ph)
            phi[l] = melhor[1]
    g["zerar_dedos"]("Left", (0, 0, 0, 0)); g["zerar_dedos"]("Right", (0, 0, 0, 0))
    NO = {}
    for l in ("Left", "Right"):
        P0, o = pts[l]
        Rm, no0, polo, y_t = g["pegar"](l, P0, o, Mw, bvh, phi[l])
        no = g["encostar_mao"](l, Rm, no0, polo, bvh, o, alvo_mm=par("ENCOSTA_MM", 3.5))
        NO[l] = (Rm, Mw.inverted() @ no, polo, y_t, phi[l])
    for l in ("Left", "Right"):
        Rm, nl, polo, y_t, ph = NO[l]; g["mao_em"](l, Rm, Mw @ nl, polo)
    pz["NO"] = NO; pz["bvh0"] = bvh; pz["pts0"] = pts
    vw, _ = g["malha"]()
    return {"phi": phi, "mao_pipa_mm": {l: round(g["menor"](bvh, vw, g["VMAO"][l]) * 1000, 1) for l in ("Left", "Right")}}

def dedos(nome, l, folga=0.004):
    """fecha cada falange por busca binária até a malha daquele dedo ficar a 'folga' da pipa; polegar numa grade curta"""
    g = G_(); pz = g["POSE"][nome]; bvh = pz["bvh0"]; G = g["G"]
    for d in ("Index", "Middle", "Ring", "Pinky"):
        for k, lim in ((1, 95), (2, 100), (3, 80)):
            pb = G.pose.bones[f"{l}Hand{d}{k}"]; pb.rotation_mode = 'XYZ'
            a0 = math.degrees(pb.rotation_euler.x); lo, hi = a0, float(lim)
            def ok(a):
                pb.rotation_euler = (math.radians(a), 0, 0); g["upd"](); vw, _ = g["malha"]()
                return g["menor"](bvh, vw, g["SEG"][l][d][k]) >= folga
            if not ok(lo + 1): pb.rotation_euler = (math.radians(lo), 0, 0); g["upd"](); continue
            # varredura de 6 em 6° até o 1º ângulo que encosta (o dedo pode passar pela pipa e se afastar: não é monótono),
            # depois busca binária entre o último que não encosta e esse
            a = lo; achou = False
            while a + 2 <= hi:   # 2° por passo: a ponta anda ~2,5 mm, não atravessa a vela de 1 mm sem ser vista
                if not ok(a + 2): hi = a + 2; achou = True; break
                a += 2
            lo = a
            if not achou:
                pb.rotation_euler = (math.radians(lo), 0, 0); g["upd"](); continue
            for _ in range(2):
                mid = 0.5 * (lo + hi)
                if ok(mid): lo = mid
                else: hi = mid
            pb.rotation_euler = (math.radians(lo), 0, 0); g["upd"]()
    P0, o = pz["pts0"][l]; y_t = pz["NO"][l][3]
    g["polegar"](l, bvh, folga, oposto=(P0, y_t), faixa1=range(-40, 61, 20), faixa2=range(0, 61, 20), faixaz=range(-40, 41, 40))
    if g["menor"](bvh, g["malha"]()[0], g["VDEDO"][l]["Thumb"]) > 0.008:   # sem polegar oposto a ≤ 8 mm: o mais perto que der
        g["polegar"](l, bvh, folga, faixa1=range(-40, 61, 20), faixa2=range(0, 61, 20), faixaz=range(-40, 41, 40))
    vw, _ = g["malha"]()
    return {l: {d: round(g["menor"](bvh, vw, g["VDEDO"][l][d]) * 1000, 1) for d in g["DEDOS"]}}

def gravar_conferir(nome, foto=True):
    """grava a pose parada (quadros 0 e 60 iguais) na ação segurar_pipa_<nome> e a pipa no empty; confere no quadro da pose:
    Biomecanica, mão×pipa (≤ 8 mm, 0 dentro), antebraço/mão×tronco/coxas, pipa×corpo, rosto livre; tira o print e salva"""
    g = G_(); pz = g["POSE"][nome]; G = g["G"]; e = pz["e"]; sc = bpy.context.scene
    DED = {pb.name: tuple(pb.rotation_euler) for pb in G.pose.bones if pb.name[:-1].endswith(g["DEDOS"]) and "Hand" in pb.name}
    nomeA = "segurar_pipa_" + nome
    for n in (nomeA, nomeA + "_pipa"):
        a = bpy.data.actions.get(n)
        if a: bpy.data.actions.remove(a)
    acao = bpy.data.actions.new(nomeA); acao.use_fake_user = True
    G.animation_data.use_nla = False; G.animation_data.action = acao
    if e.animation_data is None: e.animation_data_create()
    e.animation_data.use_nla = False; e.animation_data.action = bpy.data.actions.new(nomeA + "_pipa"); e.animation_data.action.use_fake_user = True
    Mw = g["pose_frame"](nome, 0)
    for l in ("Left", "Right"):
        Rm, nl, polo, y_t, ph = pz["NO"][l]; g["mao_em"](l, Rm, Mw @ nl, polo)
    for n, ang in DED.items():
        pb = G.pose.bones[n]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = ang
    g["upd"]()
    for f in (0, 60):
        for pb in G.pose.bones:
            if pb.name.endswith("Bind") and not any(pb.name.endswith(t) for t in g["TWB"]): continue
            pb.keyframe_insert("location", frame=f)
            pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=f)
        e.keyframe_insert("location", frame=f); e.keyframe_insert("rotation_quaternion", frame=f); e.keyframe_insert("scale", frame=f)
    sc.frame_set(0); g["upd"]()
    m = g["bio"].medir(); fora = g["bio"].fora(m)
    TOR = max(abs(g["torcao"](a, b)) for l in ("Left", "Right") for a, b in g["CADEIA"][l])
    vw, pol = g["malha"](); bvh = g["bvh_pipa"](pz["c"])
    mao = {}; dentro_mao = 0
    for l in ("Left", "Right"):
        mn = 9.0
        for i in g["VMAO"][l]:
            r = bvh.find_nearest(vw[i], 0.06)
            if r[0] is None: continue
            dd = r[3] if r[3] > 0.0003 else -r[3]; mn = min(mn, dd); dentro_mao += dd < 0
        mao[l] = round(mn * 1000, 1)
    tri = [p for p in pol if all(g["dono"].get(x, "").startswith(g["CORPO_N"]) for x in p)]
    bt = BVHTree.FromPolygons(vw, tri); mc_dentro = 0; mc_min = 9.0
    for i in g["VMEMBRO"]:
        r = bt.find_nearest(vw[i], 0.03)
        if r[0] is None: continue
        ins = g["dentro"](bt, vw[i]); mc_dentro += ins; mc_min = min(mc_min, -r[3] if ins else r[3])
    cp_dentro = 0; cp_min = 9.0
    for i, n in g["dono"].items():
        if n.startswith(("LeftHand", "RightHand")): continue
        r = bvh.find_nearest(vw[i], 0.05)
        if r[0] is None: continue
        dd = r[3] if r[3] > 0.0003 else -r[3]; cp_min = min(cp_min, dd); cp_dentro += dd < 0
    rosto, _ = g["rosto_e_corpo"](pz, e.matrix_world, margem=0.02)
    mm = lambda x: round(x * 1000, 1) if x < 5 else ">30"
    res = {"par": pz["par"], "dist_maos_m": round(pz["d"], 3), "giro_pipa": round(math.degrees(pz["th"]), 1), "escala": round(pz["S"], 3),
           "inclinacao": pz.get("pitch", 0), "descida": pz.get("drop", 0), "lado": pz.get("lat", 0), "afasta": pz.get("afasta"),
           "phi": {l: pz["NO"][l][4] for l in ("Left", "Right")},
           "bio": "OK" if not fora else "FORA: " + ", ".join(f"{k} {v}" for k, v, lim in fora),
           "punho": {k: round(m[k], 1) for k in ("Left_punho", "Left_punho_lat", "Right_punho", "Right_punho_lat")},
           "cotovelo": {k: round(m[k], 1) for k in ("Left_cotovelo_flex", "Right_cotovelo_flex")}, "torcao_max": round(TOR, 1),
           "mao_mm": mao, "mao_dentro": dentro_mao, "membro_corpo": [mm(mc_min), mc_dentro], "corpo_pipa": [mm(cp_min), cp_dentro],
           "pts_na_frente_do_rosto": rosto}
    res["passa"] = (res["bio"] == "OK" and dentro_mao == 0 and mc_dentro == 0 and cp_dentro == 0 and rosto == 0 and max(mao.values()) <= 8.0)
    try: tudo = json.load(open(ARQ_RES, encoding="utf-8"))
    except Exception: tudo = {}
    tudo[nome] = res; json.dump(tudo, open(ARQ_RES, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    if foto: res["foto"] = print_geral(nome)
    bpy.ops.wm.save_mainfile()
    return res

def print_geral(nome):
    """um print de frente (câmera própria, OpenGL) da pose desta pipa"""
    g = G_(); sc = bpy.context.scene; P = g["P"]; F, U = g["F"], g["U"]
    cam = bpy.data.objects.get("t06_cam_pipa")
    if cam is None:
        cd = bpy.data.cameras.new("t06_cam_pipa"); cd.lens = 40; cam = bpy.data.objects.new("t06_cam_pipa", cd); sc.collection.objects.link(cam)
    antes = sc.camera; sc.camera = cam
    sc.render.resolution_x = 700; sc.render.resolution_y = 700; sc.render.resolution_percentage = 100
    alvo = P("Spine1"); pos = alvo + (F + U * 0.15).normalized() * 2.3
    cam.location = pos; cam.rotation_euler = (alvo - pos).to_track_quat('-Z', 'Y').to_euler(); cam.data.clip_start = 0.05
    # só esta pipa visível (as outras e as caudas escondidas)
    vis = {}
    for c in bpy.data.collections["PIPAS_SEGURAR"].children:
        for o in c.all_objects:
            if o.type != 'MESH': continue
            vis[o.name] = o.hide_get()
            o.hide_set(not (c.name == nome and not g["eh_cauda"](c, o)))
    os.makedirs(PASTA + r"\prints", exist_ok=True); arq = PASTA + r"\prints\geral_" + nome + ".png"
    win = bpy.context.window_manager.windows[0]; area = next(a for a in win.screen.areas if a.type == 'VIEW_3D')
    with bpy.context.temp_override(window=win, area=area, region=next(r for r in area.regions if r.type == 'WINDOW')):
        bpy.ops.render.opengl(view_context=False)
    bpy.data.images["Render Result"].save_render(arq)
    for n, h in vis.items(): bpy.data.objects[n].hide_set(h)
    sc.camera = antes
    return arq
