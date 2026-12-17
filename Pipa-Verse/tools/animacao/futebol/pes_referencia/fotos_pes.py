# Fotos das fases (mesma ideia de tools/animacao/fotos_fases.py), mas por uma câmera própria (Camera_fotos_PES) com
# render.opengl SEM view_context — não mexe no viewport que o Eduardo está olhando. Fotografa a cópia PES_<nn>[_<ID>] da grade.
# Uso: ITENS = ["10_chute_forte", "19_goleiro_ponte__0x06A", ...] (None = as principais) ; ZOOM = False
# Saída: tools/animacao/futebol/fotos_pes/<item>/<vista>_q<quadro>.png  (+ zoom_<junta>_q<quadro>.png com ZOOM)
import bpy, os, json, re, math
from mathutils import Vector
RAIZ = r"C:\tools\pes\referencia_animacoes"
SAI = r"D:\Pipa Verse\Pipa-Verse\tools\animacao\futebol\fotos_pes"
sc = bpy.context.scene; ITENS = globals().get("ITENS"); ZOOM = globals().get("ZOOM", False); QX = globals().get("QX")
if ITENS is None:
    ITENS = sorted([d for d in os.listdir(RAIZ) if re.match(r"^\d\d[a-z]?_", d)], key=lambda d: (int(d[:2]), d[2] if d[2] != "_" else ""))
cam = bpy.data.objects.get("Camera_fotos_PES")
if cam is None:
    cam = bpy.data.objects.new("Camera_fotos_PES", bpy.data.cameras.new("Camera_fotos_PES")); bpy.data.collections["PES_Referencia"].objects.link(cam)
cam.data.lens = 50; cam.data.clip_start = 0.05; cam.data.clip_end = 200
cam_antes = sc.camera; sc.camera = cam
sc.display.shading.light = 'STUDIO'; sc.display.shading.color_type = 'MATERIAL'
r0 = (sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage)
sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = 520, 600, 100
tocando = bpy.context.window_manager.windows[0].screen.is_animation_playing
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D' and tocando:
            with bpy.context.temp_override(window=w, area=a): bpy.ops.screen.animation_cancel(restore_frame=False)
            break
JUNTAS = {"tornozelo_E": "LeftFoot", "tornozelo_D": "RightFoot", "joelho_E": "LeftLeg", "joelho_D": "RightLeg",
          "punho_E": "LeftHand", "punho_D": "RightHand", "cotovelo_E": "LeftForeArm", "cotovelo_D": "RightForeArm", "pescoco": "Neck"}


def foto(alvo, direcao, dist, caminho):
    cam.location = alvo + direcao.normalized() * dist
    cam.rotation_mode = 'QUATERNION'; cam.rotation_quaternion = (-direcao).normalized().to_track_quat('-Z', 'Y')
    bpy.ops.render.opengl(write_still=False, view_context=False)
    bpy.data.images["Render Result"].save_render(caminho)


feitas = 0
for it in ITENS:
    pasta = it.split("__")[0]; vid = it.split("__")[1] if "__" in it else None
    dj = os.path.join(RAIZ, pasta, "variantes", vid) if vid else os.path.join(RAIZ, pasta)
    ref = json.load(open(os.path.join(dj, "ref.json"), encoding="utf-8")); n = ref["n_quadros"]
    arm = bpy.data.objects["PES_" + it.split("_")[0] + ("_" + vid if vid else "")]
    qs = sorted({fa["de"] for fa in ref.get("fases", [])} | {c["quadro"] for c in ref.get("contatos", [])} | {n - 1})
    qs = [q for q in qs if 0 <= q < n]
    if QX: qs = sorted(set(qs) | set(QX.get(it, [])))
    d = os.path.join(SAI, it); os.makedirs(d, exist_ok=True)
    for q in qs:
        sc.frame_set(q); bpy.context.view_layer.update()
        hp = arm.matrix_world @ arm.pose.bones["Hips"].head; alvo = Vector((hp.x, hp.y, max(0.55, hp.z - 0.05)))
        foto(alvo, Vector((0.25, -1.0, 0.25)), 3.0, os.path.join(d, f"frente_q{q:03d}.png"))
        foto(alvo, Vector((1.0, 0.1, 0.2)), 3.0, os.path.join(d, f"lado_q{q:03d}.png"))
        feitas += 2
        if ZOOM:
            for nome, osso in JUNTAS.items():
                p = arm.matrix_world @ arm.pose.bones[osso].head
                foto(p, Vector((0.8, -1.0, 0.35)), 0.75, os.path.join(d, f"zoom_{nome}_q{q:03d}.png")); feitas += 1
sc.camera = cam_antes
sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = r0
if tocando:
    for w in bpy.context.window_manager.windows:
        for a in w.screen.areas:
            if a.type == 'VIEW_3D':
                with bpy.context.temp_override(window=w, area=a): bpy.ops.screen.animation_play()
                break
print("fotos:", feitas, "em", len(ITENS), "animações")
