# Onça parada (vídeo do esturro, 4–8,5 s): respira, passa o peso, olha por cima do ombro, volta, cheira, olha o outro lado.
# Patas plantadas por IK; orelhas acompanham o olhar; rabo balança devagar. 144 q (6 s), fecha em loop.
import bpy, math
from mathutils import Vector, Matrix, Quaternion
arm = bpy.data.objects["Onca_rig"]; sc = bpy.context.scene
X = Vector((1, 0, 0)); Z = Vector((0, 0, 1)); T = globals().get("T_", 144)
REST = {b.name: b.matrix_local.copy() for b in arm.data.bones}; COMP = {b.name: b.length for b in arm.data.bones}
def ss(t): t = max(0, min(1, t)); return t * t * (3 - 2 * t)
def apontar(nome, cab, alvo):
    R0 = REST[nome].to_3x3(); d0 = (R0 @ Vector((0, 1, 0))).normalized(); q = d0.rotation_difference((alvo - cab).normalized())
    M = (q.to_matrix() @ R0).to_4x4(); M.translation = cab; return M
def dois_ossos(a0, alvo, a, b, dobra):
    d = alvo - a0; dist = min(d.length, a + b - 1e-4); dn = d.normalized()
    x = (a * a - b * b + dist * dist) / (2 * dist); h = math.sqrt(max(0, a * a - x * x))
    perp = (dobra - dn * dobra.dot(dn)).normalized(); return a0 + dn * x + perp * h
dirA = lambda a: Vector((0, -math.cos(math.radians(a)), math.sin(math.radians(a))))
def dirAY(a, yaw): return Quaternion(Z, math.radians(yaw)) @ dirA(a)
H = lambda n: REST[n].translation.copy()
A_N0 = globals().get("A_N0", -8); A_H0 = globals().get("A_H0", -32)
# trilha (quadro, guinada graus, inclinação graus): + guinada = cabeça para a esquerda da onça
TR = [(0, 0, 0), (18, 0, 0), (40, 52, 6), (62, 52, 4), (82, 0, -24), (96, 0, -26), (102, 0, -20), (118, -32, 2), (132, -32, 0), (144, 0, 0)]
def trilha(f):
    for (f0, y0, p0), (f1, y1, p1) in zip(TR, TR[1:]):
        if f0 <= f <= f1: u = ss((f - f0) / max(1, f1 - f0)); return y0 + (y1 - y0) * u, p0 + (p1 - p0) * u
    return 0.0, 0.0
ac = bpy.data.actions.get("on_parado")
if ac: bpy.data.actions.remove(ac)
ac = bpy.data.actions.new("on_parado"); arm.animation_data_create(); arm.animation_data.action = ac
for pb in arm.pose.bones: pb.rotation_mode = 'QUATERNION'
for f in range(T + 1):
    for pb in arm.pose.bones: pb.location = (0, 0, 0); pb.rotation_quaternion = (1, 0, 0, 0)
    bpy.context.view_layer.update(); P = arm.pose.bones
    fase = f / T
    resp = math.sin(2 * math.pi * 4 * fase)                         # 4 respirações em 6 s
    peso = 0.006 * math.sin(2 * math.pi * fase)                       # passa o peso de um lado para o outro
    Mp = Matrix.Translation(Vector((peso, 0, -0.004 + 0.002 * resp))) @ REST["pelve"]
    P["pelve"].matrix = Mp; bpy.context.view_layer.update()
    h = P["torax"].head.copy(); P["torax"].matrix = Matrix.Translation(h) @ Quaternion(X, math.radians(0.8 * resp)).to_matrix().to_4x4() @ Matrix.Translation(-h) @ P["torax"].matrix; bpy.context.view_layer.update()
    for l in "ED":
        om = P[f"escapula.{l}"].tail.copy(); pu = H(f"mao.{l}"); bola = H(f"dedosf.{l}")
        cot = dois_ossos(om, pu, COMP[f"braco.{l}"] - 0.0005, COMP[f"antebraco.{l}"] - 0.0005, Vector((0, 1, 0)))
        for nm, a, b in ((f"braco.{l}", om, cot), (f"antebraco.{l}", cot, pu), (f"mao.{l}", pu, bola)): P[nm].matrix = apontar(nm, a, b); bpy.context.view_layer.update()
        Md = REST[f"dedosf.{l}"].copy(); P[f"dedosf.{l}"].matrix = Md; bpy.context.view_layer.update()
        if f"axila.{l}" in P: P[f"axila.{l}"].rotation_quaternion = Quaternion((1, 0, 0, 0)).slerp(P[f"braco.{l}"].rotation_quaternion, 0.5); bpy.context.view_layer.update()
        qd = P[f"coxa.{l}"].head.copy(); jar = H(f"canela.{l}"); bt = H(f"dedost.{l}")
        joe = dois_ossos(qd, jar, COMP[f"coxa.{l}"], COMP[f"perna.{l}"], Vector((0, -1, 0)))
        for nm, a, b in ((f"coxa.{l}", qd, joe), (f"perna.{l}", joe, jar), (f"canela.{l}", jar, bt)): P[nm].matrix = apontar(nm, a, b); bpy.context.view_layer.update()
        Md = REST[f"dedost.{l}"].copy(); P[f"dedost.{l}"].matrix = Md; bpy.context.view_layer.update()
    yaw, pit = trilha(f)
    cheira = max(0.0, -pit) / 26.0
    nar = 1.5 * math.sin(2 * math.pi * 10 * fase) * cheira               # fungadas curtas ao cheirar
    h0 = P["pescoco"].head.copy(); P["pescoco"].matrix = apontar("pescoco", h0, h0 + dirAY(A_N0 + pit * 0.6, yaw * 0.45)); bpy.context.view_layer.update()
    h1 = P["cabeca"].head.copy(); P["cabeca"].matrix = apontar("cabeca", h1, h1 + dirAY(A_H0 + pit + nar, yaw)); bpy.context.view_layer.update()
    if "orelha.E" in P:
        tw = 6 * math.sin(2 * math.pi * 3 * fase) ** 9                     # piscadinha rápida das orelhas
        for ln, s_ in (("E", 1), ("D", -1)):
            fora = max(0.0, -s_ * yaw) / 52.0                               # orelha do lado de fora vira para trás
            o = P[f"orelha.{ln}"]; o.rotation_mode = 'XYZ'
            o.rotation_euler = (math.radians(-8 * fora + 3 * cheira), math.radians(s_ * (30 * fora + tw - 8 * cheira)), 0)
            e = P[f"olho.{ln}"]; e.rotation_mode = 'XYZ'; e.rotation_euler = (math.radians(-pit * 0.2), 0, math.radians(min(15, max(-15, yaw * 0.3))))
        bpy.context.view_layer.update()
    for i in range(1, 7):
        P[f"rabo{i}"].rotation_quaternion = Quaternion(Z, math.radians(5 * math.sin(2 * math.pi * 2 * fase - 0.5 * i) + (6 * math.sin(2 * math.pi * 5 * fase) if i >= 5 else 0))) @ Quaternion(X, math.radians([-6, -2, 2, 6, 10, 14][i - 1]))
    bpy.context.view_layer.update()
    for pb in arm.pose.bones:
        pb.rotation_mode = 'QUATERNION'; pb.keyframe_insert("rotation_quaternion", frame=f); pb.keyframe_insert("location", frame=f)
ac.use_fake_user = True; ac.use_frame_range = True; ac.frame_start = 0; ac.frame_end = T - 1; ac.use_cyclic = True
sc.frame_start = 0; sc.frame_end = T - 1; bpy.ops.wm.save_mainfile(); print("on_parado", T, "q")
