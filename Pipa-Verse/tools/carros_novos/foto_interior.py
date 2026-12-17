import bpy, os, math
from mathutils import Vector
SAIDA = r"D:\Pipa Verse\Pipa-Verse\tools\carros_novos\fotos"
NOMES = globals().get("NOMES", ["Chevette"])
sc = bpy.context.scene; cam = bpy.data.objects["EP_cam"]; cam.data.lens = 18; cam.data.clip_start = 0.01
area = next(a for w in bpy.context.window_manager.windows for a in w.screen.areas if a.type == "VIEW_3D")
win = bpy.context.window_manager.windows[0]
sp = area.spaces.active; sp.shading.type = "MATERIAL"; sp.overlay.show_overlays = False; sp.region_3d.view_perspective = "CAMERA"
reg = next(r for r in area.regions if r.type == "WINDOW"); sc.camera = cam
ocultos = []
for nome in NOMES:
    raiz = bpy.data.objects["Veiculo_" + nome]; R = raiz.matrix_world
    v = bpy.data.objects[nome + "_Volante"]
    vs = [v.matrix_world @ p.co for p in v.data.vertices]; cv = sum(vs, Vector()) / len(vs)
    lc = R.inverted() @ cv
    # esconde as portas/vidros do lado do motorista: câmera de fora, pela janela, olhando o assoalho e o painel
    for o in raiz.children_recursive:
        if o.type == "MESH" and ("glass" in o.name.lower() or "door" in o.name.lower()) and not o.hide_get():
            o.hide_set(True); ocultos.append(o)
    for tag, pos, alvo in (("pedais", lc + Vector((-0.05, -0.25, 0.05)), lc + Vector((0.0, 0.45, -0.55))),
                           ("banco", lc + Vector((-0.2, 0.55, 0.25)), lc + Vector((0.0, -0.55, -0.35)))):
        cam.location = R @ pos; cam.rotation_euler = ((R @ alvo) - cam.location).to_track_quat("-Z", "Y").to_euler()
        with bpy.context.temp_override(window=win, area=area, region=reg):
            bpy.ops.render.opengl(view_context=True)
        bpy.data.images["Render Result"].save_render(os.path.join(SAIDA, f"int_{nome}_{tag}.png"))
    print(nome, "volante (local)", tuple(round(x, 3) for x in lc))
for o in ocultos: o.hide_set(False)
sp.overlay.show_overlays = True; sp.region_3d.view_perspective = "PERSP"; cam.data.lens = 50
