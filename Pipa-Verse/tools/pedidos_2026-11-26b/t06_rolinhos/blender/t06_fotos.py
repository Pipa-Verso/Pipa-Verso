# t06: fotos em zoom de punhos, cotovelos e mão×peça nos quadros de pior caso (pose aprovada + Afastar), 4+ ângulos por junta.
import bpy, math, os
from mathutils import Vector, Matrix
PASTA = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-26b\t06_rolinhos\blender\fotos"
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; car = bpy.data.objects["carretel_manivela"]
CASOS = [("rolinho", "t06_Rolinho_Linha_Nivel1_X+.001", "t06_Rolinho_Linha_Nivel1.001", 0.015, (17,)),
         ("carretel", "t06_Carretel_Novo_X+", "t06_Carretel_Novo", 0.0, (18,))]
vis = {o.name: o.hide_get() for o in bpy.context.view_layer.objects}
for o in bpy.data.objects:
    if o.type == 'MESH' and o.name not in ("Default",) and o.name in vis: o.hide_set(True)
cam_d = bpy.data.cameras.new("t06_cam"); cam_d.lens = 50; cam_d.clip_start = 0.01
cam = bpy.data.objects.new("t06_cam", cam_d); sc.collection.objects.link(cam); sc.camera = cam
sc.render.resolution_x = 600; sc.render.resolution_y = 600; sc.render.resolution_percentage = 100
sc.render.engine = 'BLENDER_WORKBENCH'; sc.display.shading.light = 'STUDIO'; sc.display.shading.color_type = 'MATERIAL'
sc.display.shading.show_cavity = True
def P(b): return (G.matrix_world @ G.pose.bones[b].matrix).translation.copy()
def mirar(alvo, direcao, dist):
    pos = alvo + direcao.normalized() * dist
    cam.location = pos; cam.rotation_euler = (alvo - pos).to_track_quat('-Z', 'Y').to_euler()
def foto(nome):
    win = bpy.context.window_manager.windows[0]; area = next(a for a in win.screen.areas if a.type == 'VIEW_3D')
    with bpy.context.temp_override(window=win, area=area, region=next(r for r in area.regions if r.type == 'WINDOW')):
        bpy.ops.render.opengl(view_context=False)
    bpy.data.images["Render Result"].save_render(os.path.join(PASTA, nome + ".png"))
feitas = []
for tag, acao, peca, acima, quadros in CASOS:
    ob = bpy.data.objects[peca]; ob.hide_set(False)
    G.animation_data.action = bpy.data.actions[acao]
    for fr in quadros:
        G.animation_data.action = bpy.data.actions["segurar_carretel"]; sc.frame_set(fr)   # o eixo do carretel no quadro
        W = car.matrix_world; R = W.to_3x3(); C = W @ Vector((0, 0, 0.049)); L = -(R @ Vector((0, 0, 1))).normalized(); U = (R @ Vector((0, 1, 0))).normalized()
        G.animation_data.action = bpy.data.actions[acao]; sc.frame_set(fr)
        X = L; Y = U; Z = X.cross(Y)
        ob.matrix_world = Matrix.Translation(C + U * acima) @ Matrix((X, Y, Z)).transposed().to_4x4()
        F = Z if Z.dot(P("Hips") - C) < 0 else -Z   # frente do avatar = do corpo para a peça
        F = (C - P("Hips")); F.z = 0; F.normalize()
        Lh = L
        # visão geral
        mirar(C + U * 0.05, F + U * 0.3, 0.9); foto(f"{tag}_q{fr:02d}_geral"); feitas.append(f"{tag}_q{fr:02d}_geral")
        for lado, fora in (("Left", Lh), ("Right", -Lh)):
            mao = P(lado + "Hand").lerp(P(lado + "HandMiddle1"), 0.5)
            angs = {"frente": F, "cima": U + F * 0.2, "baixo": -U * 0.7 + fora * 0.4 + F * 0.4, "dentro": -fora + F * 0.6 + U * 0.6}
            for an, d in angs.items():
                mirar(mao, d, 0.28); n = f"{tag}_q{fr:02d}_{lado}_mao_{an}"; foto(n); feitas.append(n)
            cot = P(lado + "ForeArm")
            for an, d in {"fora": fora + F * 0.2, "frente": F, "cima": U + fora * 0.3, "tras": -F + fora * 0.3}.items():
                mirar(cot, d, 0.45); n = f"{tag}_q{fr:02d}_{lado}_cotovelo_{an}"; foto(n); feitas.append(n)
    ob.hide_set(True)
for o in bpy.data.objects:
    if o.name in vis: o.hide_set(vis[o.name])
G.animation_data.action = bpy.data.actions["segurar_carretel"]; sc.frame_set(0)
# folhas de 2x2 (cada junta, 4 ângulos) para conferir
import numpy as np
def ler(n):
    im = bpy.data.images.load(os.path.join(PASTA, n + ".png")); a = np.array(im.pixels[:]).reshape(im.size[1], im.size[0], 4); bpy.data.images.remove(im); return a
folhas = []
grupos = {}
for n in feitas:
    if n.endswith("_geral"): continue
    grupos.setdefault(n.rsplit("_", 1)[0], []).append(n)
for g, ns in grupos.items():
    a = [ler(n) for n in ns[:4]]
    while len(a) < 4: a.append(np.ones_like(a[0]))
    top = np.concatenate([a[2], a[3]], axis=1); bot = np.concatenate([a[0], a[1]], axis=1)   # pixels de baixo para cima
    f = np.concatenate([top, bot], axis=0)
    im = bpy.data.images.new("folha", f.shape[1], f.shape[0], alpha=True); im.pixels = f.ravel().tolist()
    im.filepath_raw = os.path.join(PASTA, "FOLHA_" + g + ".png"); im.file_format = 'PNG'; im.save(); bpy.data.images.remove(im)
    folhas.append("FOLHA_" + g + " = " + ", ".join(x.rsplit("_", 1)[1] for x in ns[:4]))
result = {"fotos": len(feitas), "folhas": folhas}
