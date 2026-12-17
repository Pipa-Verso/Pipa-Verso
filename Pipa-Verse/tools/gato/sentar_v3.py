# Pose sentada v3 (direta, pela foto): ângulos da coluna no MUNDO; patas encaixadas no corpo; altura pela malha.
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\sentar_pose.py", encoding="utf-8").read().split("# busca:")[0])
A_PELVE, A_LOMBAR, A_TORAX, A_PESC = globals().get("ANGS3", (60, 62, 58, 70))
INCL_CANELA[0] = 0.87
def dir_ang(a): return Vector((0, -math.cos(math.radians(a)), math.sin(math.radians(a))))
def corpo_v3(hz, hy):
    for pb in arm.pose.bones: pb.rotation_mode = 'QUATERNION'; pb.location = (0, 0, 0); pb.rotation_quaternion = (1, 0, 0, 0)
    bpy.context.view_layer.update(); P = arm.pose.bones
    d0 = (REST["pelve"].to_3x3() @ Vector((0, 1, 0))).normalized(); a0 = math.degrees(math.atan2(d0.z, -d0.y))
    alvo = Vector((QC.x, hy, hz))
    P["pelve"].matrix = Matrix.Translation(alvo) @ Quaternion(X, math.radians(-(A_PELVE - a0))).to_matrix().to_4x4() @ Matrix.Translation(-QC) @ REST["pelve"]; bpy.context.view_layer.update()
    for nm, ang in (("lombar", A_LOMBAR), ("torax", A_TORAX)):
        h = P[nm].head.copy(); P[nm].matrix = apontar(nm, h, h + dir_ang(ang)); bpy.context.view_layer.update()
    for l in "ED":   # escápula desliza sobre as costelas: fica com a orientação de pé (mundo), só a cabeça acompanha o tórax
        h = P[f"escapula.{l}"].head.copy(); q_mundo = REST[f"escapula.{l}"].to_quaternion(); q_tor = P[f"escapula.{l}"].matrix.to_quaternion()
        Me = q_mundo.slerp(q_tor, globals().get("ESC_MISTURA", 0.5)).to_matrix().to_4x4(); Me.translation = h; P[f"escapula.{l}"].matrix = Me   # meio-termo: não rasga a pele
    bpy.context.view_layer.update()
    return (P["escapula.E"].tail + P["escapula.D"].tail) / 2
def pescoco_cabeca():
    P = arm.pose.bones; pc = P["pescoco"]; pc.matrix = apontar("pescoco", pc.head.copy(), pc.head + dir_ang(A_PESC)); bpy.context.view_layer.update()
    hc = P["cabeca"].head.copy(); Mh = REST["cabeca"].copy(); Mh.translation = hc; P["cabeca"].matrix = Mh; bpy.context.view_layer.update()
CORPO_IDX = [v.index for v in g.data.vertices if not _dom(v).startswith(("rabo", "dedos", "canela", "mao", "antebraco"))]
hy = QC.y; hz = 0.07
def ombro_em(A, hz, hy):
    global A_PELVE, A_LOMBAR, A_TORAX
    A_PELVE, A_LOMBAR, A_TORAX = A + 2, A + 4, A
    return corpo_v3(hz, hy)
for volta in range(10):
    lo, hi = 0.0, 80.0          # bisseção: ângulo da coluna com o ombro a 0,195 m
    for _ in range(18):
        mid = (lo + hi) / 2
        if ombro_em(mid, hz, hy).z > 0.195: hi = mid
        else: lo = mid
    o = ombro_em((lo + hi) / 2, hz, hy)
    globals()["PASSO_F"] = o.y - REST["mao.E"].translation.y - 0.012     # punho logo abaixo e um pouco à frente do ombro
    qc = (arm.pose.bones["coxa.E"].head + arm.pose.bones["coxa.D"].head) / 2
    globals()["PASSO_T"] = REST["dedost.E"].translation.y - (qc.y - 0.02)  # pata de trás 2 cm à frente do quadril
    info = pernas(1.0); pescoco_cabeca()
    z = malha_min(CORPO_IDX); dz = -(z - 0.002) * 0.9; hz += dz
    if abs(dz) < 0.0004: break
o = ombro_em((lo + hi) / 2, hz, hy); info = pernas(1.0); pescoco_cabeca(); cabeca_e_rabo(1.0); m = ajustar_rabo(1.0, voltas=6); pescoco_cabeca()
P = arm.pose.bones
print(f"coluna pelve/lombar/tórax/pescoço {A_PELVE}/{A_LOMBAR}/{A_TORAX}/{A_PESC}° | quadril z {hz:.3f} | ombro ({o.y:.3f},{o.z:.3f}) | patas: frente recua {PASSO_F*100:.1f} cm, trás avança {PASSO_T*100:.1f} cm")
print("ombro→punho", {l: round(info['F' + l], 4) for l in 'ED'}, "(alcance 0.1567) | quadril→jarrete", {l: round(info['T' + l], 4) for l in 'ED'}, "(0.028..0.170)")
print("corpo mais baixo", round(malha_min(CORPO_IDX) * 1000, 1), "mm | malha toda", round(malha_min(range(len(g.data.vertices))) * 1000, 1), "mm | distância pata frente→trás", round((P["dedost.E"].head - P["dedosf.E"].head).y, 3), "m")
g["sentar3"] = [A_PELVE, A_LOMBAR, A_TORAX, A_PESC, hy, hz, PASSO_F, PASSO_T]; g["raios_rabo"] = [RAIOS[j] for j in range(1, 7)]
from mathutils import Vector as V
OVERLAYS = False; SHADING = 'MATERIAL'
for v in ("lado", "rosto34"):
    COL="Gato"; VISTA=v; NOME="sentado3_" + v; OBJS=["Gato"]; FIXO=(V((-0.12, -0.3, 0.0)), V((0.12, 0.3, 0.42)))
    exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\foto.py", encoding="utf-8").read())
