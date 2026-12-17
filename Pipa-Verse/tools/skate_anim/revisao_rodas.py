# 17/10/2026 — ARQUIVO DE REVISÃO (pedido do Eduardo: ver tudo o que foi feito no Blender num arquivo só, antes de prosseguir).
# Cópia do skate_genies.blend (o original fica intacto) + Reelo Bikes e Reelo Skate com o balcão corrigido + pista de skate com
# os 13 trilhos de grind; o boneco toca em sequência as animações já feitas, com o nome em cima.
import bpy, sys
from mathutils import Vector
REV = r"D:\Pipa Verse\Pipa-Verse\Animacoes\Blender\aprovar\REVISAO_rodas_2026-10-17.blend"
import os; os.makedirs(os.path.dirname(REV), exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=REV)
sc = bpy.context.scene
def anexar(arq, cols, desloc):
    with bpy.data.libraries.load(arq, link=False) as (src, dst): dst.collections = [c for c in src.collections if c in cols]
    for c in dst.collections:
        sc.collection.children.link(c)
        for o in c.all_objects:
            if o.parent is None: o.location += Vector(desloc)
anexar(r"D:\Pipa Verse\Pipa-Verse\cenarios\Lojas\Lojas_Bike_Skate.blend", ["PF_Shop_ReeloBikes", "PF_Shop_ReeloSkate"], (-7, 14, 0))
anexar(r"D:\Pipa Verse\Pipa-Verse\cenarios\Pistas\Pistas_Skate.blend", ["PISTA_SkateReelo", "GRIND"], (-45, 0, 0))
# sequência do boneco: o que já está pronto (manobras completas) e o que já foi convertido do Skater XL (grinds, manuais)
ORDEM = [("xl_andar_APROVADA", "ANDAR (aprovado 15/10)"), ("xl_ollie_APROVADA", "OLLIE (aprovado 15/10)"),
         ("sk_trick_kickflip", "KICKFLIP (novo, completo)"),
         ("mn_manual", "MANUAL (Skater XL)"), ("mn_nose_manual", "NOSE MANUAL (Skater XL)"), ("mn_fakie", "FAKIE (Skater XL)"),
         ("mn_5050", "50-50 GRIND (braço ainda a corrigir)"), ("mn_5_0", "5-0 GRIND (braço ainda a corrigir)"),
         ("mn_nosegrind", "NOSEGRIND (braço ainda a corrigir)"), ("mn_boardslide", "BOARDSLIDE (Skater XL)"),
         ("mn_lipslide", "LIPSLIDE (Skater XL)"), ("mn_tailslide", "TAILSLIDE (Skater XL)"), ("mn_feeble", "FEEBLE (Skater XL)"),
         ("mn_crooked", "CROOKED (braço ainda a corrigir)"), ("mn_salad", "SMITH = salad do Skater XL")]
ORDEM = [x for x in ORDEM if bpy.data.actions.get(x[0]) and bpy.data.actions.get(x[0] + "_skate")]
G = bpy.data.objects["Genies"]; SK = bpy.data.objects["Skate"]
for n in ("Bola", "Celular", "Lata"):
    if bpy.data.objects.get(n): bpy.data.objects[n].hide_set(True)
tx = bpy.data.objects.get("_Nome_Anim")
if tx is None:
    cu = bpy.data.curves.new("_Nome_Anim", 'FONT'); tx = bpy.data.objects.new("_Nome_Anim", cu); sc.collection.objects.link(tx)
tx.hide_set(False); tx.data.size = 0.16; tx.data.align_x = 'CENTER'
hips = G.matrix_world @ G.pose.bones['Hips'].head
tx.location = hips + Vector((0, 0, 1.15))
w = bpy.context.window_manager.windows[0]; area = [ar for ar in w.screen.areas if ar.type == 'VIEW_3D'][0]; sp = area.spaces.active; rv = sp.region_3d
sp.overlay.show_overlays = False; sp.shading.type = 'MATERIAL'; rv.view_location = hips + Vector((0, 0, 0.3)); rv.view_distance = 4.0; rv.view_perspective = 'PERSP'
tx.rotation_euler = rv.view_rotation.to_euler()
_tm = sys.modules.setdefault("_skate_player", type(sys)("_skate_player"))
if getattr(_tm, "tick", None) and bpy.app.timers.is_registered(_tm.tick): bpy.app.timers.unregister(_tm.tick)
_tm.acao = "__todas__"; _tm.i = -1; _tm.voltas = 0
def trocar():
    _tm.i = (_tm.i + 1) % len(ORDEM); nome, rot = ORDEM[_tm.i]
    G.animation_data.action = bpy.data.actions[nome]; SK.animation_data.action = bpy.data.actions[nome + "_skate"]
    sc.frame_start, sc.frame_end = 0, int(bpy.data.actions[nome].frame_range[1]); sc.frame_set(0); _tm.voltas = 0
    tx.data.body = f"{_tm.i + 1}/{len(ORDEM)}  {rot}"
def tick():
    if _tm.acao != "__todas__": return None
    f = sc.frame_current + 1
    if f > sc.frame_end:
        _tm.voltas += 1
        if _tm.voltas >= 2: trocar(); return 1.0 / 30.0
        f = sc.frame_start
    sc.frame_set(f)
    for ar in w.screen.areas:
        if ar.type in ('VIEW_3D', 'DOPESHEET_EDITOR', 'TIMELINE'): ar.tag_redraw()
    return 1.0 / 30.0
trocar(); _tm.tick = tick; bpy.app.timers.register(tick, first_interval=0.1, persistent=True)
bpy.ops.wm.save_mainfile()
print("revisão:", REV, "|", len(ORDEM), "animações:", [x[0] for x in ORDEM])
