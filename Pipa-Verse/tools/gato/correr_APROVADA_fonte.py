# Ação "correr" do gato (28/10/2026, pedido do Eduardo para a fuga da missão diária de terça). Ciclo fechado, no lugar.
# Galope ROTATÓRIO dos felinos (Biancardi & Minetti 2012; gato doméstico galopa a ~2,2 m/s com apoio de 120–140 ms):
# ordem das patas TE, TD, FD, FE; voo "reunido" depois da FE (traseiras passam por baixo do corpo, coluna fletida) e um voo
# curto "estendido" entre a TD e a FD (coluna esticada). Pés plantados no apoio (mesma função pe() do andar aprovado).
import bpy, math
from mathutils import Vector, Matrix, Quaternion
arm = bpy.data.objects["Gato_rig"]; sc = bpy.context.scene
T = globals().get("T_", 12)                 # 0,5 s por passada a 24 q/s
S = globals().get("S_", 0.66)               # passada: 0,66 m -> 1,32 m/s (maior que isso, a pele estica demais neste esqueleto)
D = globals().get("D_", 0.25)               # fração de apoio de cada pata (3 de 12 quadros = 125 ms)
CURSO = S * D
U = S / T
FRENTE = Vector((0, -1, 0)); X = Vector((1, 0, 0)); Z = Vector((0, 0, 1))
REST = {b.name: b.matrix_local.copy() for b in arm.data.bones}; COMP = {b.name: b.length for b in arm.data.bones}
FASE = {"TE": 0.0, "TD": 1 / 12, "FD": 5 / 12, "FE": 6 / 12}   # pousos e saídas caem em quadros inteiros (ciclo de 12 q)
EMP = globals().get("EMP_", 10)           # calcanhar no empurrão (graus)
FLEX_PICO = 0.88                            # coluna mais fletida (voo reunido); mais esticada meio ciclo depois
def ss(t): t = max(0, min(1, t)); return t * t * (3 - 2 * t)
def apontar(nome, cab, alvo):
    R0 = REST[nome].to_3x3(); d0 = (R0 @ Vector((0, 1, 0))).normalized(); q = d0.rotation_difference((alvo - cab).normalized())
    M = (q.to_matrix() @ R0).to_4x4(); M.translation = cab; return M
def dois_ossos(a0, alvo, a, b, dobra):
    d = alvo - a0; dist = min(d.length, a + b - 1e-4); dn = d.normalized()
    x = (a * a - b * b + dist * dist) / (2 * dist); h = math.sqrt(max(0, a * a - x * x))
    perp = (dobra - dn * dobra.dot(dn)).normalized(); return a0 + dn * x + perp * h, d.length > a + b
def pe(p, yc, z0, ergue, curva, pouso=0.0, dobra=55):
    """almofada (base dos dedos), ângulo extra da canela/metacarpo (graus, + = calcanhar sobe) e curva dos dedos"""
    if p < D:
        s = p / D; y = yc - CURSO / 2 + CURSO * s
        return Vector((0, y, z0)), pouso * (1 - ss(s / 0.35)) + EMP * ss((s - 0.3) / 0.7), 0.0   # pousa com o calcanhar alto, apoia, empurra
    s = (p - D) / (1 - D)
    y0, y1 = yc + CURSO / 2, yc - CURSO / 2; m = (CURSO / D) * (1 - D)
    h00, h10, h01, h11 = 2*s**3 - 3*s**2 + 1, s**3 - 2*s**2 + s, -2*s**3 + 3*s**2, s**3 - s**2
    y = h00 * y0 + h10 * m * 0.35 + h01 * y1 + h11 * m      # sai do chão já freando o recuo; pousa na velocidade do chão
    z = z0 + ergue * math.sin(math.pi * s)                  # sai e pousa decidida (sem raspar o chão antes do pouso)
    calc = EMP * (1 - ss(s / 0.3)) + dobra * math.sin(math.pi * s) ** 2 + pouso * ss((s - 0.6) / 0.4)
    return Vector((0, y, z)), calc, curva * math.sin(math.pi * s) ** 2
def alcance(p, bola, calc, d0, comp, raiz, alc):
    """Junta do meio (punho/jarrete) ao alcance da perna. No apoio a almofada fica onde está e o metacarpo/canela fica mais
    em pé (3° por vez); no ar a pata recolhe: a junta vem para dentro do alcance e a almofada acompanha (perna dobrada)."""
    if p < D:
        for k in range(16):
            dd = Quaternion(X, math.radians(-calc + 3 * k)) @ d0; meio = bola - dd * comp
            if (meio - raiz).length <= alc: break
        return bola, meio, ("apoio %d°" % (3 * k)) if k else 0
    dd = Quaternion(X, math.radians(-calc)) @ d0; meio = bola - dd * comp
    v = meio - raiz; L0 = alc * 0.88; L1 = alc * 0.97
    if v.length <= L0: return bola, meio, 0
    L = L0 + (L1 - L0) * math.tanh((v.length - L0) / (L1 - L0))   # recolhe suave (sem tranco)
    falta = v.length - L
    meio = raiz + v.normalized() * L
    return meio + dd * comp, meio, "ar recolhe %.0f mm" % (falta * 1000)
def girar(nome, centro, ang):
    pb = arm.pose.bones[nome]
    pb.matrix = Matrix.Translation(centro) @ Quaternion(X, ang).to_matrix().to_4x4() @ Matrix.Translation(-centro) @ pb.matrix
    bpy.context.view_layer.update()

ac = bpy.data.actions.get("correr")
if ac: bpy.data.actions.remove(ac)
ac = bpy.data.actions.new("correr"); arm.animation_data_create(); arm.animation_data.action = ac
for pb in arm.pose.bones: pb.rotation_mode = 'QUATERNION'; pb.location = (0, 0, 0); pb.rotation_quaternion = (1, 0, 0, 0)
bpy.context.view_layer.update()
H = lambda n: REST[n].translation.copy()
esticou = []; ajuste = {}
for f in range(T + 1):
    fase = f / T
    for pb in arm.pose.bones: pb.location = (0, 0, 0); pb.rotation_quaternion = (1, 0, 0, 0)   # cada quadro parte do repouso
    bpy.context.view_layer.update()
    flex = math.cos(2 * math.pi * (fase - FLEX_PICO))          # +1 fletida (reunida), −1 esticada
    if flex < 0: flex *= globals().get("EXT_", 0.4)            # a extensão estica a barriga: menor que a flexão
    dz = globals().get("DZ_", -0.01) + 0.010 * math.cos(2 * math.pi * (fase - 0.80))   # mais alto no voo reunido, mais baixo nos apoios
    # pelve: a garupa desce e entra sob o corpo na flexão (giro em volta da junta pelve/lombar)
    piv = REST["pelve"].to_3x3() @ Vector((0, COMP["pelve"], 0)) + H("pelve")
    Mp = Matrix.Translation(Vector((0, 0, dz))) @ Matrix.Translation(piv) @ Quaternion(X, math.radians(-globals().get("FP_", 12) * flex)).to_matrix().to_4x4() @ Matrix.Translation(-piv) @ REST["pelve"]
    arm.pose.bones["pelve"].matrix = Mp; bpy.context.view_layer.update()
    # coluna em arco: lombar e tórax dobram a frente para baixo na flexão (e para cima na extensão)
    girar("lombar", arm.pose.bones["lombar"].head.copy(), math.radians(globals().get("FL_", 6) * flex))
    girar("torax", arm.pose.bones["torax"].head.copy(), math.radians(globals().get("FT_", 5) * flex))
    for lado in "ED":
        # ---- dianteira
        p = (fase - FASE["F" + lado]) % 1
        ycF = REST[f"dedosf.{lado}"].translation.y + globals().get("YF_", -0.015)
        bola, calc, dedo = pe(p, ycF, 0.016, 0.050, globals().get("CURVA_F_", 30), 0.0, globals().get("DOBRA_F_", 30)); bola.x = REST[f"dedosf.{lado}"].translation.x
        esc = arm.pose.bones[f"escapula.{lado}"]
        sw = math.radians(globals().get("ESC_", 8)) * max(-1.3, min(1.3, (bola.y - ycF) / (CURSO / 2)))   # escápula acompanha a pata (+ = ombro para trás)
        Mt = arm.pose.bones["torax"].matrix @ REST["torax"].inverted()
        Me = Mt @ REST[f"escapula.{lado}"]; topo = Me.translation.copy()
        esc.matrix = Matrix.Translation(topo) @ Quaternion(X, sw).to_matrix().to_4x4() @ Matrix.Translation(-topo) @ Me; bpy.context.view_layer.update()
        ombro = esc.tail.copy()
        dmc0 = (REST[f"mao.{lado}"].to_3x3() @ Vector((0, 1, 0))).normalized()
        alc = COMP[f"braco.{lado}"] + COMP[f"antebraco.{lado}"] - 0.002
        bola, punho, k = alcance(p, bola, calc, dmc0, COMP[f"mao.{lado}"], ombro, alc)
        if k: ajuste[(f, "F" + lado)] = k
        cot, est = dois_ossos(ombro, punho, COMP[f"braco.{lado}"], COMP[f"antebraco.{lado}"], Vector((0, 1, 0)))
        if est: esticou.append((f, "F" + lado))
        for nm, a, b in ((f"braco.{lado}", ombro, cot), (f"antebraco.{lado}", cot, punho), (f"mao.{lado}", punho, bola)):
            arm.pose.bones[nm].matrix = apontar(nm, a, b); bpy.context.view_layer.update()
        dd = Quaternion(X, math.radians(-dedo)) @ (REST[f"dedosf.{lado}"].to_3x3() @ Vector((0, 1, 0)))
        arm.pose.bones[f"dedosf.{lado}"].matrix = apontar(f"dedosf.{lado}", bola, bola + dd); bpy.context.view_layer.update()
        # ---- traseira
        p = (fase - FASE["T" + lado]) % 1
        ycT = REST[f"dedost.{lado}"].translation.y + globals().get("YT_", -0.03)
        bola, calc, dedo = pe(p, ycT, 0.016, 0.055, 50, globals().get("POUSO_", 0)); bola.x = REST[f"dedost.{lado}"].translation.x
        if p >= D: bola.x *= 1 + globals().get("ABRE_", 0.25) * math.sin(math.pi * (p - D) / (1 - D))   # no ar as traseiras abrem (passam uma pela outra)
        quad = (arm.pose.bones["pelve"].matrix @ REST["pelve"].inverted() @ H(f"coxa.{lado}").to_4d()).to_3d()
        dmt0 = (REST[f"canela.{lado}"].to_3x3() @ Vector((0, 1, 0))).normalized()
        alcT = COMP[f"coxa.{lado}"] + COMP[f"perna.{lado}"] - 0.002
        bola, jar, k = alcance(p, bola, calc, dmt0, COMP[f"canela.{lado}"], quad, alcT)
        if k: ajuste[(f, "T" + lado)] = k
        joe, est = dois_ossos(quad, jar, COMP[f"coxa.{lado}"], COMP[f"perna.{lado}"], FRENTE)
        if est: esticou.append((f, "T" + lado))
        for nm, a, b in ((f"coxa.{lado}", quad, joe), (f"perna.{lado}", joe, jar), (f"canela.{lado}", jar, bola)):
            arm.pose.bones[nm].matrix = apontar(nm, a, b); bpy.context.view_layer.update()
        dd = Quaternion(X, math.radians(-dedo)) @ (REST[f"dedost.{lado}"].to_3x3() @ Vector((0, 1, 0)))
        arm.pose.bones[f"dedost.{lado}"].matrix = apontar(f"dedost.{lado}", bola, bola + dd); bpy.context.view_layer.update()
    # cabeça estável (olhar fixo à frente): pescoço aponta para a cabeça um pouco mais baixa e à frente; cabeça na orientação do repouso
    # a cabeça acompanha metade do sobe-e-desce da frente do tórax (presa no lugar, o pescoço dobrava demais)
    Mt = arm.pose.bones["torax"].matrix @ REST["torax"].inverted()
    alvo = H("cabeca") + ((Mt @ H("pescoco").to_4d()).to_3d() - H("pescoco")) * globals().get("SEGUE_", 0.6)
    pc = arm.pose.bones["pescoco"]
    pc.matrix = apontar("pescoco", pc.head.copy(), alvo); bpy.context.view_layer.update()
    # cabeça: orientação do repouso mais uma parte da inclinação do tórax (olhar quase fixo sem forçar o pescoço)
    d0 = REST["torax"].to_3x3() @ Vector((0, 1, 0)); d1 = arm.pose.bones["torax"].matrix.to_3x3() @ Vector((0, 1, 0))
    incl = math.atan2(d1.z, -d1.y) - math.atan2(d0.z, -d0.y)
    hc = arm.pose.bones["cabeca"].head.copy(); Mh = Quaternion(X, -incl * globals().get("GIRA_", 0.5)).to_matrix().to_4x4() @ REST["cabeca"]
    Mh.translation = hc; arm.pose.bones["cabeca"].matrix = Mh; bpy.context.view_layer.update()
    # orelhas um pouco para trás (fugindo); rabo esticado para trás, quase na linha das costas, contrabalança a coluna
    for o in ("orelha.E", "orelha.D"):
        if o in arm.pose.bones: arm.pose.bones[o].rotation_quaternion = Quaternion(X, math.radians(18))
    for i in range(1, 7):
        arm.pose.bones[f"rabo{i}"].rotation_quaternion = Quaternion(X, math.radians((-6 if i < 3 else -2) + 3.5 * flex * (1 if i < 4 else -0.6))) \
            @ Quaternion(Z, math.radians(2.5 * math.sin(2 * math.pi * fase - 0.6 * i)))
    bpy.context.view_layer.update()
    for pb in arm.pose.bones: pb.keyframe_insert("rotation_quaternion", frame=f); pb.keyframe_insert("location", frame=f)
# suavização 1-2-1 das pernas SÓ nos quadros em que a pata está no ar (o apoio fica intacto): tira o tranco da saída do chão
from bpy_extras import anim_utils
FCS = anim_utils.action_get_channelbag_for_slot(ac, arm.animation_data.action_slot).fcurves   # Blender 5: ações em camadas
CADEIA = {"F": ("braco", "antebraco", "mao", "dedosf"), "T": ("coxa", "perna", "canela", "dedost")}
def no_ar(f, perna): return (f / T - FASE[perna]) % 1 >= D + 1e-6
for passada in range(globals().get("SUAVE_", 2)):
    for perna in FASE:
        for osso in CADEIA[perna[0]]:
            nm = f"{osso}.{perna[1]}"
            cs = [fc for fc in FCS if fc.data_path == f'pose.bones["{nm}"].rotation_quaternion']
            if len(cs) != 4: continue
            cs.sort(key=lambda c: c.array_index)
            q = [Quaternion([c.evaluate(f) for c in cs]) for f in range(T)]
            novo = list(q)
            for f in range(T):
                if not no_ar(f, perna): continue
                a_, b_, c_ = q[(f - 1) % T], q[f], q[(f + 1) % T]
                if a_.dot(b_) < 0: a_ = -a_
                if c_.dot(b_) < 0: c_ = -c_
                m = Quaternion(a_ * 0.25 + b_ * 0.5 + c_ * 0.25).normalized(); novo[f] = m
            for f in range(T + 1):
                for c in cs: c.keyframe_points.insert(f, novo[f % T][c.array_index], options={'REPLACE'})
ac.use_fake_user = True; ac.use_frame_range = True; ac.frame_start = 0; ac.frame_end = T - 1; ac.use_cyclic = True
sc.frame_start = 0; sc.frame_end = T - 1; sc.render.fps = 24
print(f"ciclo {T} q, passada {S} m, apoio {D*T/24*1000:.0f} ms, curso no apoio {CURSO:.3f} m, velocidade {U * 24:.3f} m/s")
print("ajuste (graus) por quadro:", ajuste or "nenhum")
print("pernas que não alcançaram:", sorted(set(esticou)) or "nenhuma")
