# Ação "parado" do gato (72 q = 3 s, ciclo). Patas plantadas (dianteiras recalculadas porque o tórax respira);
# cabeça olha devagar para os lados; orelhas viram para trás e voltam (uma de cada vez); rabo em onda.
import bpy, math
from mathutils import Vector, Matrix, Quaternion
arm = bpy.data.objects["Gamba_rig"]; sc = bpy.context.scene
T = 72; X = Vector((1, 0, 0)); Z = Vector((0, 0, 1))
REST = {b.name: b.matrix_local.copy() for b in arm.data.bones}; COMP = {b.name: b.length for b in arm.data.bones}
RABO_P = [-1, -1, -1, 0, 0, 0]   # rabo um pouco erguido, curva gradual
def ss(t): t = max(0, min(1, t)); return t * t * (3 - 2 * t)
def apontar(nome, cab, alvo):
    R0 = REST[nome].to_3x3(); d0 = (R0 @ Vector((0, 1, 0))).normalized(); q = d0.rotation_difference((alvo - cab).normalized())
    M = (q.to_matrix() @ R0).to_4x4(); M.translation = cab; return M
def dois_ossos(a0, alvo, a, b, dobra):
    d = alvo - a0; dist = min(d.length, a + b - 1e-4); dn = d.normalized()
    x = (a * a - b * b + dist * dist) / (2 * dist); h = math.sqrt(max(0, a * a - x * x))
    perp = (dobra - dn * dobra.dot(dn)).normalized(); return a0 + dn * x + perp * h
CHAVES = [(0, 0), (8, 0), (20, 14), (34, 14), (44, -12), (58, -12), (66, 0), (72, 0)]   # tatu: cheira em volta, devagar   # quati: curioso, olha em volta   # (quadro, guinada da cabeça em graus)
def guinada(f):
    for (f0, a0), (f1, a1) in zip(CHAVES, CHAVES[1:]):
        if f0 <= f <= f1: return a0 + (a1 - a0) * ss((f - f0) / max(1, f1 - f0))
    return 0
def orelha(f, ini):   # vira para trás em 3 q, volta em 8 q
    d = f - ini
    if 0 <= d <= 3: return 30 * ss(d / 3)
    if 3 < d <= 11: return 30 * (1 - ss((d - 3) / 8))
    return 0
ac = bpy.data.actions.get("gb_parado")
if ac: bpy.data.actions.remove(ac)
ac = bpy.data.actions.new("gb_parado"); arm.animation_data.action = ac
for pb in arm.pose.bones: pb.rotation_mode = 'QUATERNION'
for f in range(T + 1):
    for pb in arm.pose.bones: pb.location = (0, 0, 0); pb.rotation_quaternion = (1, 0, 0, 0)
    bpy.context.view_layer.update()
    fase = f / T
    resp = math.sin(4 * math.pi * fase)              # 2 respirações em 3 s
    arm.pose.bones["torax"].rotation_quaternion = Quaternion(X, math.radians(0.7 * resp))
    arm.pose.bones["lombar"].rotation_quaternion = Quaternion(X, math.radians(-0.7 * resp)); bpy.context.view_layer.update()
    for lado in "ED":   # patas da frente ficam no lugar
        esc = arm.pose.bones[f"escapula.{lado}"]; ombro = esc.tail.copy()
        bola = REST[f"dedosf.{lado}"].translation.copy(); punho = REST[f"mao.{lado}"].translation.copy()
        cot = dois_ossos(ombro, punho, COMP[f"braco.{lado}"], COMP[f"antebraco.{lado}"], Vector((0, 1, 0)))
        for nm, a, b in ((f"braco.{lado}", ombro, cot), (f"antebraco.{lado}", cot, punho), (f"mao.{lado}", punho, bola)):
            arm.pose.bones[nm].matrix = apontar(nm, a, b); bpy.context.view_layer.update()
        Md = REST[f"dedosf.{lado}"].copy(); arm.pose.bones[f"dedosf.{lado}"].matrix = Md; bpy.context.view_layer.update()
    g = math.radians(guinada(f))
    arm.pose.bones["pescoco"].rotation_quaternion = Quaternion(Z, 0.0 * g) @ Quaternion(X, math.radians(1.0 * resp))
    bpy.context.view_layer.update()
    pc = arm.pose.bones["cabeca"]; hc = pc.head.copy()
    Mh = Matrix.Translation(hc) @ Quaternion(Z, g).to_matrix().to_4x4() @ Matrix.Translation(-hc) @ Matrix.Translation(hc - REST["cabeca"].translation) @ REST["cabeca"]
    pc.matrix = Mh; bpy.context.view_layer.update()
    pass
    pass
    for i in range(1, 7):
        arm.pose.bones[f"rabo{i}"].rotation_quaternion = Quaternion(Z, math.radians(2.5 * math.sin(2 * math.pi * fase - 0.6 * i))) @ Quaternion(X, math.radians(RABO_P[i - 1]))
    bpy.context.view_layer.update()
    for pb in arm.pose.bones: pb.keyframe_insert("rotation_quaternion", frame=f); pb.keyframe_insert("location", frame=f)
ac.use_fake_user = True; ac.use_frame_range = True; ac.frame_start = 0; ac.frame_end = T - 1; ac.use_cyclic = True
print("parado gerado:", T, "quadros")
bpy.ops.wm.save_mainfile()
