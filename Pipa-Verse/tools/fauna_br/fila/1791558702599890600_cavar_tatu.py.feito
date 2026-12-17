# "tt_cavar" (96 q): desce a frente e o focinho perto do chão (16 q); patas da frente cavucam alternadas (64 q: pata vai à frente
# no ar, crava e puxa para trás rente ao chão); sobe (16 q). Traseiras e rabo parados. Escápula quase parada (casco rígido).
import bpy, math
from mathutils import Vector, Matrix, Quaternion
arm = bpy.data.objects["Tatu_rig"]; g = bpy.data.objects["Tatu"]; sc = bpy.context.scene
X = Vector((1, 0, 0)); Z = Vector((0, 0, 1)); T = 96
REST = {b.name: b.matrix_local.copy() for b in arm.data.bones}; COMP = {b.name: b.length for b in arm.data.bones}
def ss(t): t = max(0, min(1, t)); return t * t * (3 - 2 * t)
def apontar(nome, cab, alvo):
    R0 = REST[nome].to_3x3(); d0 = (R0 @ Vector((0, 1, 0))).normalized(); q = d0.rotation_difference((alvo - cab).normalized())
    M = (q.to_matrix() @ R0).to_4x4(); M.translation = cab; return M
def dois_ossos(a0, alvo, a, b, dobra):
    d = alvo - a0; dist = min(d.length, a + b - 1e-4); dn = d.normalized()
    x = (a * a - b * b + dist * dist) / (2 * dist); h = math.sqrt(max(0, a * a - x * x))
    perp = (dobra - dn * dobra.dot(dn)).normalized(); return a0 + dn * x + perp * h
def ang(n): d = (REST[n].to_3x3() @ Vector((0, 1, 0))).normalized(); return math.degrees(math.atan2(d.z, -d.y))
def dirang(a): return Vector((0, -math.cos(math.radians(a)), math.sin(math.radians(a))))
A0 = {n: ang(n) for n in ("torax", "pescoco", "cabeca")}
PRM = globals().get("PRM", {"t": 4, "n": 0, "h": 6, "cur": 0.015, "alt": 0.010})   # escolhida por busca_cavar.py (menos deformação)
def pata_f(l, u):
    """u 0..1 ciclo de cavucada: 0–0,35 no ar indo à frente, 0,35–1 cravada puxando para trás"""
    bola0 = REST[f"dedosf.{l}"].translation.copy(); c = PRM["cur"]
    if u < 0.35: s = u / 0.35; y = bola0.y + c / 2 - c * ss(s); z = bola0.z + PRM["alt"] * math.sin(math.pi * s)
    else: s = (u - 0.35) / 0.65; y = bola0.y - c / 2 + c * s; z = bola0.z
    return Vector((bola0.x, y, z))
def pose(s, uE, uD):
    for pb in arm.pose.bones: pb.rotation_mode = 'QUATERNION'; pb.location = (0, 0, 0); pb.rotation_quaternion = (1, 0, 0, 0)
    bpy.context.view_layer.update(); P = arm.pose.bones
    h = P["torax"].head.copy(); P["torax"].matrix = apontar("torax", h, h + dirang(A0["torax"] - PRM["t"] * s)); bpy.context.view_layer.update()
    for l, u in (("E", uE), ("D", uD)):
        om = P[f"escapula.{l}"].tail.copy(); bola = pata_f(l, u) if s > 0 else REST[f"dedosf.{l}"].translation.copy()
        bola = REST[f"dedosf.{l}"].translation.lerp(bola, s)
        dm = (REST[f"mao.{l}"].to_3x3() @ Vector((0, 1, 0))).normalized(); pu = bola - dm * COMP[f"mao.{l}"]
        cot = dois_ossos(om, pu, COMP[f"braco.{l}"], COMP[f"antebraco.{l}"], Vector((0, 1, 0)))
        for nm, a, b in ((f"braco.{l}", om, cot), (f"antebraco.{l}", cot, pu), (f"mao.{l}", pu, bola)):
            P[nm].matrix = apontar(nm, a, b); bpy.context.view_layer.update()
        Md = REST[f"dedosf.{l}"].copy(); Md.translation = bola; P[f"dedosf.{l}"].matrix = Md; bpy.context.view_layer.update()
    P["pescoco"].rotation_quaternion = Quaternion(X, math.radians(-PRM["n"] * s)); bpy.context.view_layer.update()
    P["cabeca"].rotation_quaternion = Quaternion(X, math.radians(-PRM["h"] * s)); bpy.context.view_layer.update()
    for i in range(1, 7): P[f"rabo{i}"].rotation_quaternion = Quaternion(X, math.radians(1 if i < 5 else 0))
    bpy.context.view_layer.update()
if globals().get("SO_POSE"): pose(1.0, 0.6, 0.1)
else:
    ac = bpy.data.actions.get("tt_cavar")
    if ac: bpy.data.actions.remove(ac)
    ac = bpy.data.actions.new("tt_cavar"); arm.animation_data.action = ac
    for f in range(T + 1):
        if f <= 16: s = ss(f / 16)
        elif f <= 80: s = 1.0
        else: s = 1 - ss((f - 80) / 16)
        k = max(0.0, min(1.0, (f - 16) / 64)) * 4      # 4 cavucadas por pata
        pose(s, k % 1.0, (k + 0.5) % 1.0)
        for pb in arm.pose.bones: pb.keyframe_insert("rotation_quaternion", frame=f); pb.keyframe_insert("location", frame=f)
    ac.use_fake_user = True; ac.use_frame_range = True; ac.frame_start = 0; ac.frame_end = T
    bpy.ops.wm.save_mainfile(); print("tt_cavar", T, "q")
