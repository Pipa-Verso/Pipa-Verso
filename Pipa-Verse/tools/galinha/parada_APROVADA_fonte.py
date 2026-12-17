# Ação "parada" (72 quadros = 3 s, ciclo fechado). Pés plantados; corpo respira (sobe/desce 2 mm, 2 vezes);
# cabeça imóvel com viradas em tranco (3 quadros) e inclinação para olhar com um olho; rabo balança de leve.
import bpy, math
from mathutils import Vector, Matrix, Quaternion
arm = bpy.data.objects["Galinha_rig"]; sc = bpy.context.scene
NOME = "parada"; T = 72
REST = {b.name: b.matrix_local.copy() for b in arm.data.bones}; COMP = {b.name: b.length for b in arm.data.bones}
FRENTE = Vector((0, -1, 0)); X = Vector((1, 0, 0)); Z = Vector((0, 0, 1))
def ss(t): t = max(0, min(1, t)); return t * t * (3 - 2 * t)
def apontar(nome, cab, alvo):
    R0 = REST[nome].to_3x3(); d0 = (R0 @ Vector((0, 1, 0))).normalized(); q = d0.rotation_difference((alvo - cab).normalized())
    M = (q.to_matrix() @ R0).to_4x4(); M.translation = cab; return M
def dois_ossos(quad, alvo, a, b, dobra):
    d = alvo - quad; dist = min(d.length, a + b - 1e-4); dn = d.normalized()
    x = (a * a - b * b + dist * dist) / (2 * dist); h = math.sqrt(max(0, a * a - x * x))
    perp = (dobra - dn * dobra.dot(dn)).normalized(); return quad + dn * x + perp * h
# viradas de cabeça: (quadro em que começa o tranco, guinada graus, inclinação graus); tranco dura 3 quadros; ciclo volta ao centro
VIRADAS = [(0, 0, 0), (10, 32, 14), (26, 32, 14), (29, -6, 0), (40, -38, -16), (55, -20, -8), (64, 0, 0)]
def cabeca_em(f):
    for i in range(len(VIRADAS) - 1, -1, -1):
        q0, g, inc = VIRADAS[i]
        if f >= q0:
            gp, ip = VIRADAS[i - 1][1:] if i > 0 else VIRADAS[-1][1:]
            s = ss((f - q0) / 3); return gp + (g - gp) * s, ip + (inc - ip) * s
    return 0, 0
ac = bpy.data.actions.get(NOME)
if ac: bpy.data.actions.remove(ac)
ac = bpy.data.actions.new(NOME); arm.animation_data.action = ac
for pb in arm.pose.bones: pb.rotation_mode = 'QUATERNION'; pb.location = (0,0,0); pb.rotation_quaternion = (1,0,0,0)
bpy.context.view_layer.update()
QUAD0 = {l: REST[f"coxa.{l}"].translation.copy() for l in "ED"}; JAR0 = {l: REST[f"canela.{l}"].translation.copy() for l in "ED"}
BOLA0 = {l: REST[f"dedos.{l}"].translation.copy() for l in "ED"}; DQJ = {l: (JAR0[l] - QUAD0[l]).length for l in "ED"}
for f in range(T + 1):
    fase = f / T
    dz = 0.002 * math.sin(4 * math.pi * fase)
    Tc = Matrix.Translation(Vector((0, 0, dz)))
    arm.pose.bones["corpo"].matrix = Tc @ REST["corpo"]; bpy.context.view_layer.update()
    for l in "ED":
        quad = Tc @ QUAD0[l]; bola = BOLA0[l].copy(); c = COMP[f"canela.{l}"]; dq = quad - bola; D = dq.length
        dqj = min(max(DQJ[l] + dz * 0.9, D - c + 0.002), COMP[f"coxa.{l}"] + COMP[f"perna.{l}"] - 0.003)
        x = (c * c - dqj ** 2 + D * D) / (2 * D); h = math.sqrt(max(0, c * c - x * x)); n = dq.normalized()
        perp = (Vector((0, 1, 0)) - n * n.y).normalized(); jar = bola + n * x + perp * h
        joe = dois_ossos(quad, jar, COMP[f"coxa.{l}"], COMP[f"perna.{l}"], FRENTE)
        for nm, a, b in ((f"coxa.{l}", quad, joe), (f"perna.{l}", joe, jar), (f"canela.{l}", jar, bola), (f"dedos.{l}", bola, bola + (REST[f"dedos.{l}"].to_3x3() @ Vector((0, 1, 0))))):
            arm.pose.bones[nm].matrix = apontar(nm, a, b); bpy.context.view_layer.update()
    gui, inc = cabeca_em(f)
    # pescoço leva 30% da guinada (gira em torno do eixo vertical na base), cabeça o resto + inclinação (rolo em torno do bico)
    Mp = Tc @ REST["pescoco"]; P = Mp.translation.copy()
    Rp = Quaternion(Z, math.radians(gui * 0.3)).to_matrix().to_4x4()
    arm.pose.bones["pescoco"].matrix = Matrix.Translation(P) @ Rp @ Matrix.Translation(-P) @ Mp; bpy.context.view_layer.update()
    H = arm.pose.bones["cabeca"].head.copy(); Mh = REST["cabeca"].copy(); Mh.translation = H
    dir_bico = (REST["cabeca"].to_3x3() @ Vector((0, 1, 0))).normalized()
    Rh = Quaternion(Z, math.radians(gui)) @ Quaternion(dir_bico, math.radians(inc))
    Mh = Matrix.Translation(H) @ Rh.to_matrix().to_4x4() @ Matrix.Translation(-H) @ Mh
    arm.pose.bones["cabeca"].matrix = Mh; bpy.context.view_layer.update()
    arm.pose.bones["rabo"].rotation_quaternion = Quaternion(Vector((0, 0, 1)), math.radians(3 * math.sin(2 * math.pi * fase))); bpy.context.view_layer.update()
    for pb in arm.pose.bones: pb.keyframe_insert("rotation_quaternion", frame=f); pb.keyframe_insert("location", frame=f)
ac.use_fake_user = True; ac.use_frame_range = True; ac.frame_start = 0; ac.frame_end = T - 1; ac.use_cyclic = True
print("viradas (quadro, guinada, inclinação):", VIRADAS)
bpy.ops.wm.save_mainfile()
