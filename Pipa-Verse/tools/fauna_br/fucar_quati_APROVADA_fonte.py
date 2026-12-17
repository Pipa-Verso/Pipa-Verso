# "cap_comer" (96 q): abaixa o pescoço até a boca tocar a grama (malha a 1 cm do chão), mastiga 2 s (cabeça puxa e solta,
# mandíbula simulada por pequenos acenos), levanta. Patas plantadas (dianteiras recalculadas), tórax desce um pouco.
import bpy, math
from mathutils import Vector, Matrix, Quaternion
arm = bpy.data.objects["Quati_rig"]; g = bpy.data.objects["Quati"]; sc = bpy.context.scene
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
def ang(nome): d = (REST[nome].to_3x3() @ Vector((0, 1, 0))).normalized(); return math.degrees(math.atan2(d.z, -d.y))
def dirang(a): return Vector((0, -math.cos(math.radians(a)), math.sin(math.radians(a))))
A0 = {n: ang(n) for n in ("lombar", "torax", "pescoco", "cabeca")}
BOCA = [v.index for v in g.data.vertices if v.co.y < -0.29]          # focinho
def pose(s, k, nod=0.0, lado=0.0):
    """k 0..1 = quanto abaixa (lombar −12°, tórax −28°, pescoço até −55°, cabeça até −78°, no mundo)"""
    for pb in arm.pose.bones: pb.rotation_mode = 'QUATERNION'; pb.location = (0, 0, 0); pb.rotation_quaternion = (1, 0, 0, 0)
    bpy.context.view_layer.update(); P = arm.pose.bones
    for nm, alvo in (("lombar", A0["lombar"] - PRM["l"] * k), ("torax", A0["torax"] - PRM["t"] * k)):
        h = P[nm].head.copy(); P[nm].matrix = apontar(nm, h, h + dirang(alvo)); bpy.context.view_layer.update()
    for l in "ED":   # dianteiras plantadas, cotovelo dobra o necessário
        om = P[f"escapula.{l}"].tail.copy(); bola = REST[f"dedosf.{l}"].translation.copy(); pu = REST[f"mao.{l}"].translation.copy()
        cot = dois_ossos(om, pu, COMP[f"braco.{l}"], COMP[f"antebraco.{l}"], Vector((0, 1, 0)))
        for nm, a, b in ((f"braco.{l}", om, cot), (f"antebraco.{l}", cot, pu), (f"mao.{l}", pu, bola)):
            P[nm].matrix = apontar(nm, a, b); bpy.context.view_layer.update()
        P[f"dedosf.{l}"].matrix = REST[f"dedosf.{l}"].copy(); bpy.context.view_layer.update()
    ap = A0["pescoco"] + (PRM["n"] - A0["pescoco"]) * k + nod * 0.4; ac_ = A0["cabeca"] + (PRM["h"] - A0["cabeca"]) * k + nod
    h = P["pescoco"].head.copy(); P["pescoco"].matrix = apontar("pescoco", h, h + Quaternion(Z, math.radians(lado * 0.4)) @ dirang(ap)); bpy.context.view_layer.update()
    h = P["cabeca"].head.copy(); P["cabeca"].matrix = apontar("cabeca", h, h + Quaternion(Z, math.radians(lado)) @ dirang(ac_)); bpy.context.view_layer.update()
PRM = globals().get("PRM", {"l": 6, "t": 16, "n": -40, "h": -75})   # pose natural escolhida (focinho a 1,7 cm, aponta para o chão à frente)
def boca_z():
    dg = bpy.context.evaluated_depsgraph_get(); me = g.evaluated_get(dg).to_mesh(); z = min(me.vertices[i].co.z for i in BOCA); g.evaluated_get(dg).to_mesh_clear(); return z
KI = 1.0; pose(1.0, KI); print(f"focinho a {boca_z()*1000:.1f} mm")
ac = bpy.data.actions.get("qt_fucar")
if ac: bpy.data.actions.remove(ac)
ac = bpy.data.actions.new("qt_fucar"); arm.animation_data.action = ac
RABO_P = [5, 5, 5, 4, 3, 2]
for f in range(T + 1):
    if f <= 16: s = ss(f / 16)
    elif f <= 80: s = 1.0
    else: s = 1 - ss((f - 80) / 16)
    nod = 0.0; lado = 0.0
    if 16 <= f <= 80:   # fuça: varre o chão de um lado ao outro (2 idas) e cavuca com o focinho (acenos curtos)
        u = (f - 16) / 64; env = math.sin(math.pi * u)
        lado = 14 * math.sin(2 * math.pi * 2 * u) * env; nod = 2.5 * math.sin(2 * math.pi * 8 * u) * env
    pose(s, KI * s, nod=nod, lado=lado)
    for i in range(1, 7): arm.pose.bones[f"rabo{i}"].rotation_quaternion = Quaternion(Z, math.radians(2 * math.sin(2 * math.pi * f / T * 2 - 0.6 * i))) @ Quaternion(X, math.radians(RABO_P[i - 1]))
    bpy.context.view_layer.update()
    for pb in arm.pose.bones: pb.keyframe_insert("rotation_quaternion", frame=f); pb.keyframe_insert("location", frame=f)
ac.use_fake_user = True; ac.use_frame_range = True; ac.frame_start = 0; ac.frame_end = T
zs = []
for f in range(0, T + 1, 4): sc.frame_set(f); bpy.context.view_layer.update(); zs.append((f, round(boca_z() * 1000, 1)))
print("boca (mm) por quadro:", zs)
bpy.ops.wm.save_mainfile()
