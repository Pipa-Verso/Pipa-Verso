# Esqueleto T do Digo novo com as articulações MEDIDAS no corpo novo (09/10). O Digo_rig antigo (Meshy) tinha o quadril
# a 0,79 m (na barriga), joelho a 0,46 e tornozelo a 0,15: a perna dobrava na camiseta. Medidas: gancho 0,501; coxa centro
# x 0,13; perna abaixo do short: joelho ~0,36 (entre a barra 0,40 e a panturrilha 0,33), tornozelo 0,10 (dentro do tênis);
# braço: ombro x 0,19 z 1,17; cotovelo x 0,43; pulso x 0,64 (o mais fino); ponta da mão x 0,845.
import bpy
from mathutils import Vector, Matrix
D = bpy.data.objects["Digo_rig"]; N = bpy.data.objects["Digo_novo_malha"]; col = bpy.data.collections["Digo_novo"]
v = bpy.data.objects.get("Digo_novo_rig")
if v: bpy.data.objects.remove(v, do_unlink=True)
R = D.copy(); R.data = D.data.copy(); R.name = R.data.name = "Digo_novo_rig"; R.animation_data_clear(); R.parent = None; R.matrix_world = Matrix.Identity(4)
for c in list(R.users_collection): c.objects.unlink(R)
col.objects.link(R)
if col not in N.users_collection: col.objects.link(N)
for c in list(N.users_collection):
    if c != col: c.objects.unlink(N)
J = {"Hips": (0, 0.012, 0.625), "Spine": (0, 0.012, 0.74), "Spine1": (0, 0.008, 0.88), "Spine2": (0, 0.004, 1.03), "Neck": (0, -0.018, 1.243),
     "Head": (0, -0.018, 1.311)}
FIM = {"Head": (0, -0.03, 1.47)}
for s, L in ((1, "Left"), (-1, "Right")):
    J.update({f"{L}Shoulder": (0.04 * s, 0.005, 1.20), f"{L}Arm": (0.19 * s, 0.02, 1.168), f"{L}ForeArm": (0.43 * s, 0.015, 1.18),
              f"{L}Hand": (0.64 * s, 0.008, 1.183), f"{L}UpLeg": (0.11 * s, 0.015, 0.58), f"{L}Leg": (0.146 * s, 0.05, 0.36),
              f"{L}Foot": (0.158 * s, 0.045, 0.10), f"{L}ToeBase": (0.213 * s, -0.108, 0.045)})
    FIM[f"{L}Hand"] = (0.845 * s, 0.002, 1.176); FIM[f"{L}ToeBase"] = (0.225 * s, -0.205, 0.045)
FILHO = {"Hips": "Spine", "Spine": "Spine1", "Spine1": "Spine2", "Spine2": "Neck", "Neck": "Head"}
for L in ("Left", "Right"):
    FILHO.update({f"{L}Shoulder": f"{L}Arm", f"{L}Arm": f"{L}ForeArm", f"{L}ForeArm": f"{L}Hand", f"{L}UpLeg": f"{L}Leg", f"{L}Leg": f"{L}Foot", f"{L}Foot": f"{L}ToeBase"})
w, ar = next((w, a) for w in bpy.context.window_manager.windows for a in w.screen.areas if a.type == 'VIEW_3D')
for o in bpy.context.view_layer.objects: o.select_set(False)
R.hide_set(False); R.select_set(True); bpy.context.view_layer.objects.active = R
with bpy.context.temp_override(window=w, area=ar, active_object=R, object=R):
    bpy.ops.object.mode_set(mode='EDIT')
    for e in R.data.edit_bones:
        if e.name not in J: continue
        r = e.roll; e.head = Vector(J[e.name]); e.tail = Vector(J[FILHO[e.name]] if e.name in FILHO else FIM[e.name]); e.roll = r
    eb = R.data.edit_bones
    eb["head_end"].head = Vector((0, -0.03, 1.47)); eb["head_end"].tail = Vector((0, -0.03, 1.60))
    eb["headfront"].head = Vector((0, -0.018, 1.311)); eb["headfront"].tail = Vector((0, -0.17, 1.311))
    bpy.ops.object.mode_set(mode='OBJECT')
for n in ("head_end", "headfront"): R.data.bones[n].use_deform = False
print({b.name: tuple(round(c, 3) for c in b.head_local) for b in R.data.bones if b.name in ("Hips", "LeftUpLeg", "LeftLeg", "LeftFoot", "LeftArm", "LeftForeArm", "LeftHand")})
