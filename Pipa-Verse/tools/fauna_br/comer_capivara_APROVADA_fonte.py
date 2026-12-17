# "cap_comer" (96 q): abaixa o pescoço até a boca tocar a grama (malha a 1 cm do chão), mastiga 2 s (cabeça puxa e solta,
# mandíbula simulada por pequenos acenos), levanta. Patas plantadas (dianteiras recalculadas), tórax desce um pouco.
import bpy, math
from mathutils import Vector, Matrix, Quaternion
arm = bpy.data.objects["Capivara_rig"]; g = bpy.data.objects["Capivara"]; sc = bpy.context.scene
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
BOCA = [v.index for v in g.data.vertices if v.co.y < -0.50]          # focinho
def pose(s, k, nod=0.0, lado=0.0):
    """k 0..1 = quanto abaixa (lombar −12°, tórax −28°, pescoço até −55°, cabeça até −78°, no mundo)"""
    for pb in arm.pose.bones: pb.rotation_mode = 'QUATERNION'; pb.location = (0, 0, 0); pb.rotation_quaternion = (1, 0, 0, 0)
    bpy.context.view_layer.update(); P = arm.pose.bones
    for nm, alvo in (("lombar", A0["lombar"] - 12 * k), ("torax", A0["torax"] - 28 * k)):
        h = P[nm].head.copy(); P[nm].matrix = apontar(nm, h, h + dirang(alvo)); bpy.context.view_layer.update()
    for l in "ED":   # dianteiras plantadas, cotovelo dobra o necessário
        om = P[f"escapula.{l}"].tail.copy(); bola = REST[f"dedosf.{l}"].translation.copy(); pu = REST[f"mao.{l}"].translation.copy()
        cot = dois_ossos(om, pu, COMP[f"braco.{l}"], COMP[f"antebraco.{l}"], Vector((0, 1, 0)))
        for nm, a, b in ((f"braco.{l}", om, cot), (f"antebraco.{l}", cot, pu), (f"mao.{l}", pu, bola)):
            P[nm].matrix = apontar(nm, a, b); bpy.context.view_layer.update()
        P[f"dedosf.{l}"].matrix = REST[f"dedosf.{l}"].copy(); bpy.context.view_layer.update()
    ap = A0["pescoco"] + (-55 - A0["pescoco"]) * k + nod * 0.4; ac_ = A0["cabeca"] + (-78 - A0["cabeca"]) * k + nod
    h = P["pescoco"].head.copy(); P["pescoco"].matrix = apontar("pescoco", h, h + Quaternion(Z, math.radians(lado * 0.4)) @ dirang(ap)); bpy.context.view_layer.update()
    h = P["cabeca"].head.copy(); P["cabeca"].matrix = apontar("cabeca", h, h + Quaternion(Z, math.radians(lado)) @ dirang(ac_)); bpy.context.view_layer.update()
def boca_z():
    dg = bpy.context.evaluated_depsgraph_get(); me = g.evaluated_get(dg).to_mesh(); z = min(me.vertices[i].co.z for i in BOCA); g.evaluated_get(dg).to_mesh_clear(); return z
lo, hi = 0.0, 1.0
for _ in range(16):
    mid = (lo + hi) / 2; pose(1.0, mid)
    if boca_z() > 0.010: lo = mid
    else: hi = mid
KI = (lo + hi) / 2; pose(1.0, KI); print(f"abaixar k={KI:.3f} (boca a {boca_z()*1000:.1f} mm); ombro z {arm.pose.bones['escapula.E'].tail.z:.3f}")
ac = bpy.data.actions.get("cap_comer")
if ac: bpy.data.actions.remove(ac)
ac = bpy.data.actions.new("cap_comer"); arm.animation_data.action = ac
for f in range(T + 1):
    if f <= 22: s = ss(f / 22)
    elif f <= 74: s = 1.0
    else: s = 1 - ss((f - 74) / 22)
    mast = 0.0; lado = 0.0
    if 24 <= f <= 72:   # puxa a grama e mastiga: aceno de 4° a ~2,5 Hz e leve torção
        u = (f - 24) / 48; mast = 4 * math.sin(2 * math.pi * 5 * u) * math.sin(math.pi * u); lado = 6 * math.sin(2 * math.pi * 1 * u)
    pose(s, KI * s, nod=mast, lado=lado)
    for pb in arm.pose.bones: pb.keyframe_insert("rotation_quaternion", frame=f); pb.keyframe_insert("location", frame=f)
ac.use_fake_user = True; ac.use_frame_range = True; ac.frame_start = 0; ac.frame_end = T
zs = []
for f in range(0, T + 1, 4): sc.frame_set(f); bpy.context.view_layer.update(); zs.append((f, round(boca_z() * 1000, 1)))
print("boca (mm) por quadro:", zs)
bpy.ops.wm.save_mainfile()
