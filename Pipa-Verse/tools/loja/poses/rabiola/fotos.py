import bpy, math, os
from mathutils import Vector, Matrix
PASTA = "D:/Pipa Verse/Pipa-Verse/tools/loja/poses/fotos"
os.makedirs(PASTA, exist_ok=True)
sc = bpy.context.scene; sc.frame_set(0)
G = bpy.data.objects["Genies"]; Wa = G.matrix_world
def PH(b): return Wa @ G.pose.bones[b].head
U = Vector((0, 0, 1))
F = (PH("LeftToeBase") - PH("LeftFoot")); F.z = 0; F.normalize()
L = (PH("LeftUpLeg") - PH("RightUpLeg")); L.z = 0; L.normalize()
mR = (PH("RightHandIndex3") + PH("RightHandThumb3")) * 0.5; mL = PH("LeftHandMiddle2")
centro = PH("Hips"); centro.z = 0.62
VISTAS = globals().get("VISTAS", None) or {
    "rabiola_frente": (centro, F * 2.6 + U * 0.25, 35),
    "rabiola_perfil": (centro, -L * 2.6 + U * 0.2, 35),
    "rabiola_34": (centro, (F - L).normalized() * 2.6 + U * 0.35, 35),
    "rabiola_zoom_maos": ((mR + mL) * 0.5, (F * 0.9 - L * 0.25).normalized() * 0.42 + U * 0.22, 35),
}
cam = bpy.data.objects.get("cam_ver") or bpy.data.objects.new("cam_ver", bpy.data.cameras.new("cam_ver"))
if cam.name not in sc.collection.objects: sc.collection.objects.link(cam)
sc.camera = cam; cam.data.clip_start = 0.005
for nome, (alvo, d, lente) in VISTAS.items():
    pos = alvo + d; cam.data.lens = lente
    cam.matrix_world = Matrix.Translation(pos) @ (alvo - pos).to_track_quat('-Z', 'Y').to_matrix().to_4x4()
    for w in bpy.context.window_manager.windows:
        for a in w.screen.areas:
            if a.type == 'VIEW_3D':
                sp = a.spaces[0]; sp.region_3d.view_perspective = 'CAMERA'; sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False
                with bpy.context.temp_override(window=w, area=a, region=[r for r in a.regions if r.type == 'WINDOW'][0]):
                    sc.render.resolution_x, sc.render.resolution_y = 1100, 1100
                    sc.render.filepath = PASTA + "/" + nome + ".png"
                    bpy.ops.render.opengl(write_still=True, view_context=True)
                break
        break
    print("foto", nome)
