# P01c: confere que as originais estão intactas, deixa a v2 na tela no quadro mais apertado e salva o arquivo de aprovação.
import bpy, json
from mathutils import Vector, Matrix
G = bpy.data.objects['Genies']; SK = bpy.data.objects['Skate']; sc = bpy.context.scene; P = G.pose.bones
M0 = Matrix(bpy.data.objects['Skate']['SK_M0'])
PA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/medidas/"
for nome in ("xl_remar", "xl_remar_entra", "xl_remar_sai", "xl_andar"):
    ant = json.load(open(PA + f"antes_{nome}.json")); G.animation_data.action = bpy.data.actions[nome + "_APROVADA"]; SK.animation_data.action = bpy.data.actions[nome + "_APROVADA_skate"]; pior = 0.0
    for r in ant:
        sc.frame_set(r['q']); bpy.context.view_layer.update()
        Ti = (SK.matrix_world @ M0.inverted()).inverted()
        for o, p in r['pos'].items(): pior = max(pior, ((Ti @ (G.matrix_world @ P[o].head)) - Vector(p)).length)      # posições em relação ao shape
    print(nome + "_APROVADA intacta: maior diferença para a 1ª medição", round(pior * 1000, 3), "mm")
mk = bpy.data.objects['Default'].modifiers.get('P01c_mascara')
if mk: mk.show_viewport = True
for a in bpy.data.actions:
    if a.name.endswith("_v2") or a.name.endswith("_v2_skate"): a.use_fake_user = True
G.animation_data.action = bpy.data.actions["xl_remar_v2"]; SK.animation_data.action = bpy.data.actions["xl_remar_v2_skate"]
sc.frame_start = 0; sc.frame_end = 41; sc.frame_set(32); bpy.context.view_layer.update()
lab = bpy.data.objects.get('_Nome_Anim')
if lab and lab.type == 'FONT': lab.data.body = "REMADA v2 COM TENIS (P01c 23/11)  xl_remar_v2"
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]; rv = area.spaces.active.region_3d
c = sum(((G.matrix_world @ P[b].head) for b in ("LeftToeBase", "RightToeBase", "LeftFoot", "RightFoot")), Vector((0, 0, 0))) / 4
rv.view_location = c; rv.view_distance = 0.75; rv.view_perspective = 'PERSP'; rv.view_rotation = Vector((0.12, -1, 0.5)).normalized().to_track_quat('Z', 'Y')
area.spaces.active.overlay.show_overlays = True
bpy.ops.wm.save_mainfile()
print("salvo", bpy.data.filepath, "| ação", G.animation_data.action.name, "| quadro", sc.frame_current)
print("ações novas:", sorted(a.name for a in bpy.data.actions if "_v2" in a.name))
