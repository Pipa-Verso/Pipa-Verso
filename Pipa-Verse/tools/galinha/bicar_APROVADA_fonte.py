# Ação "bicar" (36 quadros, começa e termina no repouso). Pés plantados; corpo inclina (pivô na cabeça do osso corpo) e abaixa;
# pescoço com comprimento fixo leva a ponta do bico (ponta do osso cabeca) até o chão; 3 bicadas rápidas.
import bpy, math
from mathutils import Vector, Matrix, Quaternion
arm = bpy.data.objects["Galinha_rig"]; sc = bpy.context.scene
NOME = "bicar"; T = 40
REST = {b.name: b.matrix_local.copy() for b in arm.data.bones}; COMP = {b.name: b.length for b in arm.data.bones}
FRENTE = Vector((0, -1, 0)); X = Vector((1, 0, 0))
CONTATO = globals().get("CONTATO", 0.0014)   # altura da ponta do osso do bico na bicada (corrigida pela malha)
def ss(t): t = max(0, min(1, t)); return t * t * (3 - 2 * t)
def apontar(nome, cab, alvo):
    R0 = REST[nome].to_3x3(); d0 = (R0 @ Vector((0, 1, 0))).normalized(); q = d0.rotation_difference((alvo - cab).normalized())
    M = (q.to_matrix() @ R0).to_4x4(); M.translation = cab; return M
def dois_ossos(quad, alvo, a, b, dobra):
    d = alvo - quad; dist = min(d.length, a + b - 1e-4); dn = d.normalized()
    x = (a * a - b * b + dist * dist) / (2 * dist); h = math.sqrt(max(0, a * a - x * x))
    perp = (dobra - dn * dobra.dot(dn)).normalized(); return quad + dn * x + perp * h
def curva(f):
    """d = quanto desceu (0..1) e lev = quanto a cabeça levanta entre bicadas (m)"""
    if f <= 12: d = ss(f / 12); lev = 0.0
    elif f <= 24:   # 3 bicadas de 4 quadros: sobe 2,5 cm e desce rápido
        d = 1.0; s = ((f - 12) % 4) / 4; lev = 0.025 * math.sin(math.pi * s) ** 2
    else: d = 1 - ss((f - 24) / 14); lev = 0.0
    return d, lev
ac = bpy.data.actions.get(NOME)
if ac: bpy.data.actions.remove(ac)
ac = bpy.data.actions.new(NOME); arm.animation_data.action = ac
for pb in arm.pose.bones: pb.rotation_mode = 'QUATERNION'; pb.location = (0,0,0); pb.rotation_quaternion = (1,0,0,0)
bpy.context.view_layer.update()
PIV = REST["corpo"].translation.copy()
QUAD0 = {l: REST[f"coxa.{l}"].translation.copy() for l in "ED"}; JAR0 = {l: REST[f"canela.{l}"].translation.copy() for l in "ED"}
BOLA0 = {l: REST[f"dedos.{l}"].translation.copy() for l in "ED"}; DQJ = {l: (JAR0[l] - QUAD0[l]).length for l in "ED"}
PESC0 = REST["pescoco"].translation.copy(); LP = COMP["pescoco"]; LC = COMP["cabeca"]
def _a1():
    Tc = Matrix.Translation(Vector((0, 0, -0.022))) @ Matrix.Translation(PIV) @ Quaternion(X, math.radians(30)).to_matrix().to_4x4() @ Matrix.Translation(-PIV)
    P = Tc @ PESC0; rd = (REST["cabeca"].to_3x3() @ Vector((0, 1, 0))).normalized(); dc = Quaternion(X, math.radians(72)) @ rd
    zH = CONTATO - dc.z * LC; dzH = zH - P.z; H = Vector((0, P.y - math.sqrt(LP * LP - dzH * dzH), zH))
    v = Tc.to_3x3().inverted() @ (H - P); return math.atan2(v.z, -v.y)
A1 = _a1()
log = []
for f in range(T + 1):
    d, lev = curva(f)
    inc = math.radians(30) * d; dz = -0.022 * d
    Tc = Matrix.Translation(Vector((0, 0, dz))) @ Matrix.Translation(PIV) @ Quaternion(X, inc).to_matrix().to_4x4() @ Matrix.Translation(-PIV)
    arm.pose.bones["corpo"].matrix = Tc @ REST["corpo"]; bpy.context.view_layer.update()
    for l in "ED":
        quad = Tc @ QUAD0[l]; bola = BOLA0[l].copy(); c = COMP[f"canela.{l}"]; dq = quad - bola; D = dq.length
        dqj = min(max(DQJ[l] - 0.012 * d, D - c + 0.002), COMP[f"coxa.{l}"] + COMP[f"perna.{l}"] - 0.003)
        x = (c * c - dqj ** 2 + D * D) / (2 * D); h = math.sqrt(max(0, c * c - x * x)); n = dq.normalized()
        perp = (Vector((0, 1, 0)) - n * n.y).normalized(); jar = bola + n * x + perp * h
        joe = dois_ossos(quad, jar, COMP[f"coxa.{l}"], COMP[f"perna.{l}"], FRENTE)
        for nm, a, b in ((f"coxa.{l}", quad, joe), (f"perna.{l}", joe, jar), (f"canela.{l}", jar, bola), (f"dedos.{l}", bola, bola + (REST[f"dedos.{l}"].to_3x3() @ Vector((0, 1, 0))))):
            arm.pose.bones[nm].matrix = apontar(nm, a, b); bpy.context.view_layer.update()
    # cabeça: bico aponta de 10° acima (repouso) a 70° para baixo; ponta do bico desce até CONTATO (+ levantada)
    P = Tc @ PESC0
    rest_dir = (REST["cabeca"].to_3x3() @ Vector((0, 1, 0))).normalized()
    ang = math.radians(72) * d - math.radians(12) * (lev / 0.025)   # + = bico para baixo
    dirc = (Quaternion(X, -ang) @ rest_dir) if False else (Quaternion(X, ang) @ rest_dir)
    # repouso: ponta do bico onde o pescoço em repouso (inclinado com o corpo) a põe; descida: alvo no chão
    H_rep = Tc @ REST["cabeca"].translation
    zB = CONTATO + lev
    zH = zB - dirc.z * LC
    dzH = zH - P.z
    if abs(dzH) < LP: H_chao = Vector((0, P.y - math.sqrt(LP * LP - dzH * dzH), zH))
    else: H_chao = Vector((0, P.y, P.z - LP))
    w = ss(d * 1.0)
    # ângulo do pescoço em relação ao corpo: repouso -> pose final (d=1, calculada uma vez); nas bicadas, solução exata
    def ang_corpo(vec): v = Tc.to_3x3().inverted() @ vec; return math.atan2(v.z, -v.y)
    a0 = ang_corpo(H_rep - P)
    if d >= 1.0 - 1e-6: a = ang_corpo(H_chao - P)
    else: a = a0 + (A1 - a0) * w
    vloc = Vector((0, -math.cos(a), math.sin(a))); H = P + (Tc.to_3x3() @ vloc).normalized() * LP
    arm.pose.bones["pescoco"].matrix = apontar("pescoco", P, H); bpy.context.view_layer.update()
    Hreal = arm.pose.bones["cabeca"].head.copy()
    dir_rep = (Tc.to_3x3() @ rest_dir) if False else rest_dir
    dfin = dir_rep.lerp(dirc, w).normalized()
    arm.pose.bones["cabeca"].matrix = apontar("cabeca", Hreal, Hreal + dfin); bpy.context.view_layer.update()
    arm.pose.bones["rabo"].rotation_quaternion = Quaternion(X, math.radians(-10 * d)); bpy.context.view_layer.update()
    for pb in arm.pose.bones: pb.keyframe_insert("rotation_quaternion", frame=f); pb.keyframe_insert("location", frame=f)
    log.append((f, round(d, 2), round(arm.pose.bones["cabeca"].tail.z * 1000, 1), round(arm.pose.bones["cabeca"].tail.y, 3)))
ac.use_fake_user = True; ac.use_frame_range = True; ac.frame_start = 0; ac.frame_end = T
sc.frame_start = 0; sc.frame_end = T
for x in log: print("q%2d desce %.2f ponta do bico z %5.1f mm y %.3f" % x)
bpy.ops.wm.save_mainfile()
