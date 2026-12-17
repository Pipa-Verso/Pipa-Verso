# Digo_genies com uma ação aprovada do jogador (as mesmas, sem cópia), no lugar do Genies na BMX azul.
import bpy, math
from mathutils import Matrix
ACAO = globals().get("ACAO", "pedalar_sentado_bmx_APROVADA")
G = bpy.data.objects["Genies"]; N = bpy.data.objects["Digo_genies"]; C = bpy.data.objects["Digo_corpo"]
# 1) grupos sem osso -> Head (soma de pesos)
for nome in ("head_end", "headfront"):
    vg = C.vertex_groups.get(nome)
    if vg is None: continue
    hd = C.vertex_groups.get("Head") or C.vertex_groups.new(name="Head")
    for v in C.data.vertices:
        for g in v.groups:
            if g.group == vg.index and g.weight > 0: hd.add([v.index], g.weight, 'ADD')
    C.vertex_groups.remove(vg)
# 2) conferência de orientação (ângulo mínimo entre quatérnios)
def ang(a, b):
    q = a.to_quaternion().rotation_difference(b.to_quaternion()); x = abs(q.w); return math.degrees(2 * math.acos(min(1, x)))
pior = max((ang(N.data.bones[b.name].matrix_local.to_3x3().normalized(), b.matrix_local.to_3x3().normalized()), b.name) for b in G.data.bones)
print("maior diferença de orientação de repouso: %.4f° em %s" % pior)
# 3) ação do jogador no Digo, no lugar do Genies
def por(obj, nome):
    obj.animation_data_create(); a = bpy.data.actions[nome]; obj.animation_data.action = a
    if obj.animation_data.action_slot is None and len(a.slots): obj.animation_data.action_slot = a.slots[0]
por(N, ACAO)
N.matrix_world = G.matrix_world.copy()
for o in [G] + [o for o in bpy.data.objects if o.type == 'MESH' and o.find_armature() == G]: o.hide_set(True)
bmx = bpy.data.objects["BMX_Azul"]
if bmx.animation_data: bmx.animation_data.action = None
bmx.rotation_mode = 'XYZ'; bmx.rotation_euler = (0, 0, 0)
for o in bmx.children:
    n = o.get("acao_pedalar")
    if n and n in bpy.data.actions: por(o, n)
a = bpy.data.actions[ACAO]; sc = bpy.context.scene
sc.frame_start, sc.frame_end = int(a.frame_range[0]), int(a.frame_range[1]) - 1
sc.frame_set(0)
# viewport: de lado, enquadrando o Digo na bike, modo material
for w in bpy.context.window_manager.windows:
    for ar in w.screen.areas:
        if ar.type == 'VIEW_3D':
            sp = ar.spaces[0]; sp.shading.type = 'MATERIAL'
            r3 = sp.region_3d; r3.view_location = N.matrix_world.translation + __import__("mathutils").Vector((0, 0, 0.75))
            r3.view_rotation = __import__("mathutils").Euler((math.radians(80), 0, math.radians(90))).to_quaternion(); r3.view_distance = 3.2
            r3.view_perspective = 'PERSP'
print("Digo com", ACAO, "quadros", sc.frame_start, sc.frame_end)
