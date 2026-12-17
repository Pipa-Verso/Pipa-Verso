# t06: fotos em zoom (punho/mão com os dedos contra a peça, cotovelo) das poses NOVAS, 4 ângulos cada, + folhas 2x2.
import bpy, math, os
import numpy as np
from mathutils import Vector
PASTA = globals().get("PASTA", r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-26b\t06_rolinhos\pipas\fotos")
os.makedirs(PASTA, exist_ok=True)
sc = bpy.context.scene; G = bpy.data.objects["Genies"]
CASOS = globals().get("CASOS", [("rolinho", "segurar_rolinho", "APROVAR_rolinho", (17,), ("Left", "Right")),
                                ("carretel", "segurar_carretel_novo", "APROVAR_carretel_novo", (17, 44), ("Left", "Right"))])
vis = {o.name: o.hide_get() for o in bpy.context.view_layer.objects}
for o in bpy.context.view_layer.objects:
    if o.type == 'MESH' and o.name != "Default": o.hide_set(True)
cam = bpy.data.objects.get("t06_cam_nova")
if cam is None:
    cd = bpy.data.cameras.new("t06_cam_nova"); cd.lens = 50; cd.clip_start = 0.005
    cam = bpy.data.objects.new("t06_cam_nova", cd); sc.collection.objects.link(cam)
cam_antes = sc.camera; sc.camera = cam
sc.render.resolution_x = 600; sc.render.resolution_y = 600; sc.render.resolution_percentage = 100
def P(b): return (G.matrix_world @ G.pose.bones[b].matrix).translation.copy()
def mirar(alvo, d, dist):
    pos = alvo + d.normalized() * dist; cam.location = pos; cam.rotation_euler = (alvo - pos).to_track_quat('-Z', 'Y').to_euler()
    cam.data.lens = 85 if dist < 0.5 else 50
    cam.data.clip_start = max(0.005, dist - 0.12) if dist < 0.5 else (max(0.05, dist - 0.16) if dist < 0.7 else 0.05)   # o que estiver entre a câmera e 7 cm antes do alvo não entra na foto (braço/peça na frente)
def foto(nome):
    win = bpy.context.window_manager.windows[0]; area = next(a for a in win.screen.areas if a.type == 'VIEW_3D')
    with bpy.context.temp_override(window=win, area=area, region=next(r for r in area.regions if r.type == 'WINDOW')):
        bpy.ops.render.opengl(view_context=False)
    bpy.data.images["Render Result"].save_render(os.path.join(PASTA, nome + ".png"))
def ler(n):
    im = bpy.data.images.load(os.path.join(PASTA, n + ".png")); a = np.array(im.pixels[:]).reshape(im.size[1], im.size[0], 4); bpy.data.images.remove(im); return a
def folha(nome, ns):
    a = [ler(n) for n in ns[:4]]
    while len(a) < 4: a.append(np.ones_like(a[0]))
    f = np.concatenate([np.concatenate([a[2], a[3]], axis=1), np.concatenate([a[0], a[1]], axis=1)], axis=0)
    im = bpy.data.images.new("folha", f.shape[1], f.shape[0], alpha=True); im.pixels = f.ravel().tolist()
    im.filepath_raw = os.path.join(PASTA, nome + ".png"); im.file_format = 'PNG'; im.save(); bpy.data.images.remove(im)
F = (P("LeftToeBase") - P("LeftFoot")); F.z = 0; F.normalize(); U = Vector((0, 0, 1)); Lw = F.cross(U).normalized() * -1   # esquerda do avatar
if (P("LeftUpLeg") - P("RightUpLeg")).dot(Lw) < 0: Lw = -Lw
feitas = []
for tag, acao, peca, quadros, lados in CASOS:
    col = bpy.data.collections[peca]
    CAUDA = ("fita", "laco", "manga", "rabiola", "rabo", "biruta")
    mostrar = [o for o in col.all_objects if o.type == 'MESH' and not any(k in o.name.replace(peca + "_", "") for k in CAUDA)]
    for o in mostrar: o.hide_set(False)
    G.animation_data.use_nla = False; G.animation_data.action = bpy.data.actions[acao]
    emp = bpy.data.objects["PEGA_" + peca]; emp.animation_data.use_nla = False; emp.animation_data.action = bpy.data.actions[acao + "_pipa"]
    for fr in quadros:
        sc.frame_set(fr)
        cen = (P("LeftHand") + P("RightHand")) * 0.5
        mirar(cen, F + U * 0.25, 0.85); n = f"{tag}_q{fr:02d}_geral"; foto(n); feitas.append(n)
        mirar(cen, F * 0.3 + Lw + U * 0.2, 0.85); n = f"{tag}_q{fr:02d}_geral_lado"; foto(n); feitas.append(n)
        for lado in lados:
            fora = Lw if lado == "Left" else -Lw
            mao = P(lado + "Hand").lerp(P(lado + "HandMiddle2"), 0.6)
            ns = []
            for an, d in (("frente", F), ("cima", U + F * 0.2), ("fora", fora + F * 0.3), ("baixo", -U * 0.8 + F * 0.4 + fora * 0.2)):
                mirar(mao, d, 0.30); n = f"{tag}_q{fr:02d}_{lado}_mao_{an}"; foto(n); ns.append(n)
            folha(f"FOLHA_{tag}_q{fr:02d}_{lado}_mao", ns); feitas += ns
            ns = []
            cand = (("dentro", -fora + F * 0.8 + U * 0.4), ("tras", -F + fora * 0.2 + U * 0.3), ("lado_baixo", fora - U * 0.5), ("cima_fora", U + fora * 0.5),
                    ("frente_baixo", F - U * 0.6), ("fora_frente", fora + F), ("tras_baixo", -F - U * 0.5 + fora * 0.3), ("dentro_baixo", -fora - U * 0.6 + F * 0.4))
            for an, d in cand:
                if len(ns) == 4: break
                mirar(mao, d, 0.30)
                # a própria peça tapando a mão (entre o corte da câmera e a mão)? esse ângulo não mostra os dedos: vai o próximo
                dg = bpy.context.evaluated_depsgraph_get(); o = cam.location.copy(); dv = (mao - o); dist = dv.length; dv.normalize()
                hit, loc, nor, idx, hob, mat = sc.ray_cast(dg, o + dv * cam.data.clip_start, dv, distance=dist - cam.data.clip_start - 0.03)
                if hit and hob is not None and hob.name in col.all_objects: continue
                n = f"{tag}_q{fr:02d}_{lado}_dedos_{an}"; foto(n); ns.append(n)
            folha(f"FOLHA_{tag}_q{fr:02d}_{lado}_dedos", ns); feitas += ns
            ns = []
            cot = P(lado + "ForeArm")
            for an, d in (("fora", fora + F * 0.2), ("frente", F), ("cima", U + fora * 0.3), ("tras", -F + fora * 0.3)):
                mirar(cot, d, 0.60); n = f"{tag}_q{fr:02d}_{lado}_cotovelo_{an}"; foto(n); ns.append(n)
            folha(f"FOLHA_{tag}_q{fr:02d}_{lado}_cotovelo", ns); feitas += ns
    for o in mostrar: o.hide_set(True)
for o in bpy.context.view_layer.objects:
    if o.name in vis: o.hide_set(vis[o.name])
sc.camera = cam_antes
result = {"fotos": len(feitas)}
