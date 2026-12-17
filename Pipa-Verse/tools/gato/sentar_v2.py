# Pose sentada v2 pela foto de referência do Eduardo: tórax ~55° para cima, ombro sobre a pata da frente, patas a ~8 cm,
# traseiro (atrás/abaixo do quadril) no chão, pescoço erguido, cabeça nivelada. Resolve (pelve, lombar, tórax) e altura.
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\sentar_pose.py", encoding="utf-8").read().split("# busca:")[0])
PASSO_F = 0.05; PASSO_T = 0.07; ANG_TORAX = 55.0
globals()["PASSO_F"] = PASSO_F; globals()["PASSO_T"] = PASSO_T
INCL_CANELA[0] = 0.87
def corpo3(angp, kl, kt, hy, hz):
    for pb in arm.pose.bones: pb.rotation_mode = 'QUATERNION'; pb.location = (0, 0, 0); pb.rotation_quaternion = (1, 0, 0, 0)
    bpy.context.view_layer.update()
    alvo = Vector((QC.x, hy, hz)); P = arm.pose.bones
    P["pelve"].matrix = Matrix.Translation(alvo) @ Quaternion(X, math.radians(-angp)).to_matrix().to_4x4() @ Matrix.Translation(-QC) @ REST["pelve"]; bpy.context.view_layer.update()
    P["lombar"].rotation_quaternion = Quaternion(X, math.radians(-kl)); P["torax"].rotation_quaternion = Quaternion(X, math.radians(-kt)); bpy.context.view_layer.update()
    o = (P["escapula.E"].tail + P["escapula.D"].tail) / 2
    dt = (P["torax"].tail - P["torax"].head).normalized(); ang = math.degrees(math.atan2(dt.z, -dt.y))
    return o, ang
punhoF = (REST["mao.E"].translation + REST["mao.D"].translation) / 2 + Vector((0, PASSO_F, 0))
S = Vector((0, punhoF.y - 0.005, punhoF.z + 0.150))
RUMP = [v.index for v in g.data.vertices if v.co.y > 0.15 and v.co.z < 0.21 and v.index not in SR and not _dom(v).startswith(("dedos", "canela", "perna"))]
hy = QC.y - PASSO_T + 0.02; hz = 0.08
def custo(x, hy, hz):
    o, a = corpo3(x[0], x[1], x[2], hy, hz); return ((o.y - S.y) ** 2 + (o.z - S.z) ** 2) ** 0.5 + abs(a - ANG_TORAX) * 0.0015
def varrer(hy, hz, centro=None, passo=(4, 4, 4), raio=(40, 28, 28)):
    c = centro or (50, 0, 0); melhor = (9, None)
    for i in range(-int(raio[0] / passo[0]), int(raio[0] / passo[0]) + 1):
        for j in range(-int(raio[1] / passo[1]), int(raio[1] / passo[1]) + 1):
            for k in range(-int(raio[2] / passo[2]), int(raio[2] / passo[2]) + 1):
                x = (c[0] + i * passo[0], c[1] + j * passo[1], c[2] + k * passo[2])
                if not (0 <= x[0] <= 100): continue
                cc = custo(x, hy, hz)
                if cc < melhor[0]: melhor = (cc, x)
    return melhor
x = None
for volta in range(6):
    m1 = varrer(hy, hz, x, (5, 5, 5), (45, 30, 30) if x is None else (10, 10, 10))
    m2 = varrer(hy, hz, m1[1], (1, 1, 1), (5, 5, 5)); x = m2[1]
    corpo3(*x, hy, hz); pernas(1.0); zr = malha_min(RUMP)
    passo_z = -(zr - 0.002) * 0.9; hz += passo_z
    print(f"volta {volta}: custo {m2[0]:.4f} x {x} traseiro {zr*1000:.1f} mm -> hz {hz:.3f}")
    if abs(passo_z) < 0.0005: break
o, a = corpo3(*x, hy, hz); info = pernas(1.0)
# pescoço erguido (~70° acima da horizontal) e cabeça nivelada
P = arm.pose.bones; pc = P["pescoco"]; dn = Vector((0, -math.cos(math.radians(70)), math.sin(math.radians(70))))
pc.matrix = apontar("pescoco", pc.head.copy(), pc.head + dn); bpy.context.view_layer.update()
hc = P["cabeca"].head.copy(); Mh = REST["cabeca"].copy(); Mh.translation = hc; P["cabeca"].matrix = Mh; bpy.context.view_layer.update()
cabeca_e_rabo(1.0); m = ajustar_rabo(1.0, voltas=6)
pc.matrix = apontar("pescoco", pc.head.copy(), pc.head + dn); bpy.context.view_layer.update()
hc = P["cabeca"].head.copy(); Mh = REST["cabeca"].copy(); Mh.translation = hc; P["cabeca"].matrix = Mh; bpy.context.view_layer.update()
print(f"pelve {x[0]:.1f}° lombar {x[1]:.1f}° tórax {x[2]:.1f}° | tórax final {a:.1f}° | quadril y {hy:.3f} z {hz:.3f} | ombro ({o.y:.3f},{o.z:.3f}) alvo ({S.y:.3f},{S.z:.3f})")
print("ombro→punho", {l: round(info['F' + l], 4) for l in 'ED'}, "| quadril→jarrete", {l: round(info['T' + l], 4) for l in 'ED'}, "| traseiro", round(malha_min(RUMP) * 1000, 1), "mm | malha toda", round(malha_min(range(len(g.data.vertices))) * 1000, 1), "mm | topo da cabeça", round(max((g.matrix_world @ v.co).z for v in g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh().vertices), 3))
g["sentar2"] = [x[0], x[1], x[2], hy, hz]; g["raios_rabo"] = [RAIOS[j] for j in range(1, 7)]
from mathutils import Vector as V
OVERLAYS = False; SHADING = 'MATERIAL'
for v in ("lado", "rosto34"):
    COL="Gato"; VISTA=v; NOME="sentado2_" + v; OBJS=["Gato"]; FIXO=(V((-0.12, -0.3, 0.0)), V((0.12, 0.3, 0.40)))
    exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\foto.py", encoding="utf-8").read())
