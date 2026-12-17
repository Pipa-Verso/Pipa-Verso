# Ação "andar" da galinha (ciclo fechado, no lugar). Calculado: pés plantados no apoio, jarrete por distância fixa ao quadril,
# joelho para a frente, balanço de cabeça (fica parada no mundo e dá o tranco), corpo sobe/desce e balança para a perna de apoio.
import bpy, math
from mathutils import Vector, Matrix, Quaternion
arm = bpy.data.objects["Galinha_rig"]; sc = bpy.context.scene
T = 18; L = 0.12; BETA = 0.60; ERGUE = 0.035; v = L / (BETA * T)         # quadros, m por ciclo de um pé, fração no chão, altura do pé, m/quadro
FRENTE = Vector((0, -1, 0))
REST = {b.name: b.matrix_local.copy() for b in arm.data.bones}
COMP = {b.name: b.length for b in arm.data.bones}
def ss(t): t = max(0, min(1, t)); return t * t * (3 - 2 * t)
def pe(p, lado_y0):
    """posição da bola do pé (base dos dedos) e flexão dos dedos (graus) na fase p do pé"""
    if p < BETA:
        s = p / BETA; y = lado_y0 - L / 2 + L * s; z = 0.016; curva = 0
    else:
        s = (p - BETA) / (1 - BETA)
        # Hermite: sai e chega com a mesma velocidade do apoio (+L/BETA por ciclo), sem tranco no pouso/decolagem
        y0, y1 = lado_y0 + L / 2, lado_y0 - L / 2; m = (L / BETA) * (1 - BETA)
        h00, h10, h01, h11 = 2*s**3 - 3*s**2 + 1, s**3 - 2*s**2 + s, -2*s**3 + 3*s**2, s**3 - s**2
        y = h00 * y0 + h10 * m + h01 * y1 + h11 * m
        z = 0.016 + ERGUE * (math.sin(math.pi * s) ** 2)
        curva = 50 * math.sin(math.pi * s) ** 2  # fecha os dedos no ar e abre antes de pousar
    return Vector((0, y, z)), curva
def apontar(nome, cabeca, alvo, pai_rot=None):
    """matriz (espaço da armadura) do osso com a cabeça em 'cabeca' apontando para 'alvo', mantendo o rolo do repouso"""
    R0 = REST[nome].to_3x3(); d0 = (R0 @ Vector((0, 1, 0))).normalized(); d1 = (alvo - cabeca).normalized()
    q = d0.rotation_difference(d1); M = (q.to_matrix() @ R0).to_4x4(); M.translation = cabeca; return M
def dois_ossos(quad, alvo, a, b, dobra):
    """joelho de uma cadeia de 2 ossos (a,b) do quadril ao alvo, dobrando para 'dobra'"""
    d = (alvo - quad); dist = min(d.length, a + b - 1e-4); dn = d.normalized()
    x = (a * a - b * b + dist * dist) / (2 * dist); h = math.sqrt(max(0, a * a - x * x))
    perp = (dobra - dn * dobra.dot(dn)).normalized(); return quad + dn * x + perp * h
ac = bpy.data.actions.get("andar")
if ac: bpy.data.actions.remove(ac)
ac = bpy.data.actions.new("andar"); arm.animation_data_create(); arm.animation_data.action = ac
for pb in arm.pose.bones: pb.rotation_mode = 'QUATERNION'; pb.location = (0, 0, 0); pb.rotation_quaternion = (1, 0, 0, 0); pb.scale = (1, 1, 1)
bpy.context.view_layer.update()
QUAD0 = {l: REST[f"coxa.{l}"].translation.copy() for l in "ED"}
JARRETE0 = {l: REST[f"canela.{l}"].translation.copy() for l in "ED"}
BOLA0 = {l: REST[f"dedos.{l}"].translation.copy() for l in "ED"}
DQJ = {l: (JARRETE0[l] - QUAD0[l]).length for l in "ED"}  # distância quadril-jarrete do repouso, mantida
PESC0 = REST["pescoco"].translation.copy(); CAB0 = REST["cabeca"].translation.copy()
YC = -0.012   # centro do apoio, quase sob o quadril
log = []
def corpo_off(fase):
    dz = -0.005 * math.cos(4 * math.pi * fase) - 0.014
    dx = 0.006 * math.cos(2 * math.pi * (fase - BETA / 2))
    rolo = Quaternion(FRENTE, math.radians(-3 * math.cos(2 * math.pi * (fase - BETA / 2))))
    c0 = REST["corpo"].translation
    return Matrix.Translation(Vector((dx, 0, dz))) @ Matrix.Translation(c0) @ rolo.to_matrix().to_4x4() @ Matrix.Translation(-c0)
def dqj_alvo_bruto(fase, lado, desl):
    p = (fase + desl) % 1.0; bola, _ = pe(p, YC); bola.x = BOLA0[lado].x
    quad = corpo_off(fase) @ QUAD0[lado]; D = (quad - bola).length; c = COMP[f"canela.{lado}"]
    base = DQJ[lado]
    if p >= BETA: base -= 0.016 * math.sin(math.pi * (p - BETA) / (1 - BETA)) ** 2     # dobra mais no balanço
    return max(base, D - c + 0.004)
DQJ_T = {}
for lado, desl in (("E", 0.0), ("D", 0.5)):
    N = 160; bruto = [dqj_alvo_bruto(i / N, lado, desl) for i in range(N)]
    s = bruto[:]
    for _ in range(3):   # filtro circular (gaussiano aproximado) + nunca abaixo do necessário
        s = [max(bruto[i], sum(s[(i + k) % N] * w for k, w in ((-3,1),(-2,4),(-1,8),(0,10),(1,8),(2,4),(3,1))) / 36) for i in range(N)]
    s = [sum(s[(i + k) % N] * w for k, w in ((-2,1),(-1,2),(0,3),(1,2),(2,1))) / 9 for i in range(N)]
    DQJ_T[lado] = s
A_B = {l: COMP[f'coxa.{l}'] + COMP[f'perna.{l}'] for l in 'ED'}
for f in range(T + 1):
    fase = f / T
    # corpo: desce no meio do apoio (2x por ciclo), balança para o lado da perna de apoio
    dz = -0.005 * math.cos(4 * math.pi * fase) - 0.014
    dx = 0.006 * math.cos(2 * math.pi * (fase - BETA / 2))      # E (+x) no chão no começo do ciclo
    arm.pose.bones["raiz"].location = (0, 0, 0)
    corpo = arm.pose.bones["corpo"]
    Mc = corpo_off(fase) @ REST["corpo"]
    corpo.matrix = Mc; bpy.context.view_layer.update()
    Tcorpo = Mc @ REST["corpo"].inverted()          # transformação do corpo em relação ao repouso
    # pernas
    for lado, desl in (("E", 0.0), ("D", 0.5)):
        p = (fase + desl) % 1.0
        bola, curva = pe(p, YC); bola.x = BOLA0[lado].x
        quad = Tcorpo @ QUAD0[lado]
        # jarrete: a 'canela' do comprimento certo a partir da bola, à distância DQJ do quadril, para trás (+y)
        c = COMP[f"canela.{lado}"]; dq = (quad - bola); D = dq.length
        dqj = min(max(DQJ_T[lado][int(round(fase * 160)) % 160], D - c + 0.001), A_B[lado] - 0.002)
        x = (c * c - dqj ** 2 + D * D) / (2 * D); h = math.sqrt(max(0, c * c - x * x))
        perp = (Vector((0, 1, 0)) - dq.normalized() * Vector((0, 1, 0)).dot(dq.normalized())).normalized()
        jar = bola + dq.normalized() * x + perp * h
        joelho = dois_ossos(quad, jar, COMP[f"coxa.{lado}"], COMP[f"perna.{lado}"], FRENTE)
        for nome, cab, alvo in ((f"coxa.{lado}", quad, joelho), (f"perna.{lado}", joelho, jar), (f"canela.{lado}", jar, bola)):
            arm.pose.bones[nome].matrix = apontar(nome, cab, alvo); bpy.context.view_layer.update()
        # dedos: deitados no chão no apoio (direção do repouso), fechando no ar
        R0 = REST[f"dedos.{lado}"].to_3x3(); dirr = R0 @ Vector((0, 1, 0))
        eixo = Vector((1, 0, 0)); dd = Quaternion(eixo, math.radians(-curva)) @ dirr
        arm.pose.bones[f"dedos.{lado}"].matrix = apontar(f"dedos.{lado}", bola, bola + dd); bpy.context.view_layer.update()
        if lado == "E": log.append((f, round(p, 3), tuple(round(k, 3) for k in bola), round((quad - jar).length, 4), round((joelho - quad).length, 4), round((jar - joelho).length, 4)))
    # cabeça: no mundo a galinha anda v por quadro; a cabeça fica parada 65% de cada meio ciclo e dá o tranco no resto
    meio = (fase * 2) % 1.0; HOLD = 0.65
    if meio < HOLD: rel = -v * (meio * T / 2) + 0.5 * v * HOLD * T / 2           # parada no mundo = vai para trás no corpo
    else: s = (meio - HOLD) / (1 - HOLD); rel = -v * HOLD * T / 2 * (1 - ss(s)) + 0.5 * v * HOLD * T / 2
    alvo_cab = Tcorpo @ CAB0 + Vector((0, -rel, 0)) * -1      # rel>0 = cabeça mais à frente (-y)
    alvo_cab = Tcorpo @ CAB0 + FRENTE * rel
    pesc = Tcorpo @ PESC0
    arm.pose.bones["pescoco"].matrix = apontar("pescoco", pesc, alvo_cab); bpy.context.view_layer.update()
    cab_real = (arm.pose.bones["pescoco"].matrix @ Vector((0, COMP["pescoco"], 0))).to_3d() if False else arm.pose.bones["cabeca"].head.copy()
    Mh = REST["cabeca"].copy(); Mh.translation = cab_real; arm.pose.bones["cabeca"].matrix = Mh; bpy.context.view_layer.update()  # cabeça nivelada
    # rabo balança com atraso
    rq = Quaternion(Vector((1, 0, 0)), math.radians(4 * math.sin(4 * math.pi * fase - 1.2)))
    arm.pose.bones["rabo"].rotation_quaternion = rq; bpy.context.view_layer.update()
    for pb in arm.pose.bones:
        pb.keyframe_insert("rotation_quaternion", frame=f); pb.keyframe_insert("location", frame=f)
for fc in ac.layers[0].strips[0].channelbag(ac.slots[0]).fcurves if hasattr(ac, "layers") and ac.layers else ac.fcurves:
    for k in fc.keyframe_points: k.interpolation = 'LINEAR'
ac.use_fake_user = True; ac.use_frame_range = True; ac.frame_start = 0; ac.frame_end = T - 1; ac.use_cyclic = True
sc.frame_start = 0; sc.frame_end = T - 1; sc.render.fps = 24
for l in log: print("E", l)
print(f"velocidade no jogo = {L / (BETA * T) * sc.render.fps:.3f} m/s")
bpy.ops.wm.save_mainfile()
