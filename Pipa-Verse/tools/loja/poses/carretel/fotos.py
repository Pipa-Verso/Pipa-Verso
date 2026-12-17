import bpy, math, os
from mathutils import Vector, Matrix
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; car = bpy.data.objects["carretel_manivela"]
PASTA = r"D:\Pipa Verse\Pipa-Verse\tools\loja\poses\fotos"
VIS = {"Genies", "Default", "unified-face", "carretel_manivela"}
for o in sc.objects:
    if o.name in bpy.context.view_layer.objects: o.hide_set(o.name not in VIS)
for n in ("Default", "unified-face"):
    me = bpy.data.objects[n].data
    for pg in me.polygons: pg.use_smooth = True          # só sombreamento da foto (a malha não muda)
sc.frame_set(0); bpy.context.view_layer.update()
W = G.matrix_world; PB = G.pose.bones
F = (W @ PB["LeftToeBase"].head - W @ PB["LeftFoot"].head); F.z = 0; F.normalize(); U = Vector((0, 0, 1)); Rt = F.cross(U).normalized()   # direita do avatar? (conferido na foto)
C = car.matrix_world.translation.copy()
peito = (W @ PB["Spine2"].head)
area = next(a for a in bpy.context.window.screen.areas if a.type == 'VIEW_3D')
sp = area.spaces.active; r3 = sp.region_3d; reg = next(r for r in area.regions if r.type == 'WINDOW')
sp.shading.type = 'SOLID'; sp.shading.color_type = 'TEXTURE'; sp.shading.light = 'STUDIO'
sp.overlay.show_overlays = False
sc.render.resolution_x = 1400; sc.render.resolution_y = 1400; sc.render.resolution_percentage = 100
def vista(nome, dirv, alvo, dist, lens=50):
    back = dirv.normalized(); right = U.cross(back).normalized(); up = back.cross(right)
    r3.view_rotation = Matrix((right, up, back)).transposed().to_quaternion()
    r3.view_location = alvo; r3.view_distance = dist; r3.view_perspective = 'PERSP'; sp.lens = lens
    with bpy.context.temp_override(window=bpy.context.window, area=area, region=reg):
        bpy.ops.render.opengl(write_still=False, view_context=True)
    img = bpy.data.images["Render Result"]; img.save_render(os.path.join(PASTA, nome))
    print("foto", nome)
corpo = (W @ PB["Hips"].head + peito) * 0.5
mL = W @ PB["LeftHand"].head; mR = W @ PB["RightHand"].head
vista("carretel_1_frente.png", F + U * 0.08, corpo + U * 0.12, 1.35)
vista("carretel_2_perfil.png", -Rt + U * 0.05, corpo + U * 0.12, 1.35)
vista("carretel_3_tres_quartos.png", F * 0.8 + Rt * 0.6 + U * 0.25, corpo + U * 0.12, 1.35)
vista("carretel_4_zoom_maos.png", F * 0.9 + U * 0.35 + Rt * 0.2, C, 0.38, 50)
if globals().get("EXTRA", True):
    vista("z_maos_baixo.png", F * 0.9 - U * 0.5, C, 0.38)
    vista("z_mao_esq_lado.png", Rt * -1 + F * 0.3, mL, 0.25)
    vista("z_mao_dir_lado.png", Rt + F * 0.3, mR, 0.25)
    vista("z_cotovelos_costas.png", -F + U * 0.3, peito, 0.9)
