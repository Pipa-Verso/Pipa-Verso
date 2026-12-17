# Braço e mão SEM TORCER para os moradores (16/10/2026) — porte do solucionador do basquete (15/10, lei dos membros):
# cotovelo só na dobradiça do esqueleto (braco_ik), giro do antebraço limitado ao humano e repartido nos ForeArmTwist1/2/3,
# punho ≤ 65° de flexão e ≤ 10° de desvio, reduzido até caber na medida do conferidor (≤ 28° lateral, ≤ 75°).
# Rodar DEPOIS de lib_corpo.py, no mesmo globals().
PB = G.pose.bones; Wa = G.matrix_world; Wai = Wa.inverted()
def PH(b): return Wa @ PB[b].head
def rot_w(b): return (Wa @ PB[b].matrix).to_3x3().normalized()
def set_rot_w(b, R):
    mm = Wa @ PB[b].matrix; M = R.to_4x4(); M.translation = mm.translation; PB[b].matrix = Wai @ M; upd()
def girar_w(b, q): set_rot_w(b, q.to_matrix() @ rot_w(b))

_BIOF = "D:/Pipa Verse/Pipa-Verse/tools/animacao/biomecanica.py"
_nsb = {"__name__": "bio", "bpy": bpy}; exec(compile(open(_BIOF, encoding="utf-8").read(), "biomecanica.py", "exec"), _nsb)
_salvo = {pb.name: pb.matrix_basis.copy() for pb in PB}
for pb in PB: pb.matrix_basis.identity()
upd()
BIO = _nsb["Biomecanica"](G)
MAO = {}
for l, s_ in (("Right", 1.0), ("Left", -1.0)):
    e = (PH(l + "HandMiddle1") - PH(l + "Hand")).normalized(); lg = PH(l + "HandIndex1") - PH(l + "HandPinky1")
    pa = (-e.cross(lg) * s_).normalized(); lg = (lg - e * lg.dot(e) - pa * lg.dot(pa)).normalized()
    Rm = rot_w(l + "Hand").inverted()
    MAO[l] = dict(e=Rm @ e, l=Rm @ lg, p=Rm @ pa, sinal=1.0 if (pa.cross(e)).dot(lg) > 0 else -1.0)
BRACO0 = {}
for l in ("Right", "Left"):
    a0 = (PH(l + "ForeArm") - PH(l + "Arm")).normalized(); f0 = (PH(l + "Hand") - PH(l + "ForeArm")).normalized()
    h0 = a0.cross(f0)
    if h0.length < 1e-3: h0 = a0.cross(F)
    BRACO0[l] = dict(hinge=rot_w(l + "Arm").inverted() @ h0.normalized(), la=(PH(l + "ForeArm") - PH(l + "Arm")).length,
                     lb=(PH(l + "Hand") - PH(l + "ForeArm")).length)
for pb in PB: pb.matrix_basis = _salvo[pb.name]
upd()
TWB = ("ForeArmTwist1Bind", "ForeArmTwist2Bind", "ForeArmTwist3Bind"); TWF = (0.25, 0.5, 0.75)
SUP = {"Right": 1.0, "Left": -1.0}
TOR_LIM = (-75.0, 80.0); PUNHO_LIM = 65.0; DESVIO_LIM = 10.0
TORCAO = {}

def braco_dir(l, d, h, cot):
    """Braço na direção d, dobradiça do cotovelo no eixo h (⊥ d), cotovelo dobrado 'cot' graus."""
    for b in ("Arm", "ForeArm", "Hand") + TWB:
        if l + b in PB: PB[l + b].matrix_basis.identity()
    upd(); d = d.normalized()
    a = (PH(l + "ForeArm") - PH(l + "Arm")).normalized(); girar_w(l + "Arm", a.rotation_difference(d))
    hc = rot_w(l + "Arm") @ BRACO0[l]["hinge"]; hc = (hc - d * hc.dot(d)).normalized(); hp = (h - d * h.dot(d))
    if hp.length > 1e-4:
        hp.normalize(); ang = hc.angle(hp); girar_w(l + "Arm", Quaternion(d, ang if hc.cross(hp).dot(d) > 0 else -ang))
    else: hp = hc
    fa = (PH(l + "Hand") - PH(l + "ForeArm")).normalized(); alvo = Quaternion(hp, math.radians(max(0.0, min(140.0, cot)))) @ d
    girar_w(l + "ForeArm", fa.rotation_difference(alvo))

def braco_ik(l, alvo, polo):
    """Punho em 'alvo' com o cotovelo para o lado do 'polo'; monta pela dobradiça (braco_dir)."""
    A = PH(l + "Arm"); la, lb = BRACO0[l]["la"], BRACO0[l]["lb"]
    dv = alvo - A; dist = max(0.05, min(dv.length, (la + lb) * 0.995)); n = dv.normalized()
    ca = max(-1.0, min(1.0, (la * la + dist * dist - lb * lb) / (2 * la * dist))); sa = math.sqrt(1 - ca * ca)
    pp = polo - A; pp = (pp - n * pp.dot(n)).normalized()
    cot_p = A + n * la * ca + pp * la * sa; d = (cot_p - A).normalized(); fd = (A + n * dist - cot_p).normalized()
    h = d.cross(fd)
    if h.length < 1e-4: h = d.cross(pp)
    braco_dir(l, d, h.normalized(), math.degrees(d.angle(fd)))
    return (PH(l + "Hand") - alvo).length

def mao_orientar(l, e_des, pa_des, so_palma=False):
    """Dedos para e_des e palma para pa_des DENTRO do humano (giro do antebraço em TOR_LIM repartido nos Twist; punho limitado)."""
    for b in ("Hand",) + TWB:
        if l + b in PB: PB[l + b].matrix_basis.identity()
    upd(); fa = (PH(l + "Hand") - PH(l + "ForeArm")).normalized(); Rc = rot_w(l + "Hand"); m = MAO[l]
    e = e_des.normalized(); pa = (pa_des - e * pa_des.dot(e)).normalized(); lg = pa.cross(e).normalized() * m["sinal"]
    Rn = Matrix((e, lg, pa)).transposed() @ Matrix((m["e"], m["l"], m["p"])).transposed().inverted()
    if so_palma: Rn = (Rc @ m["p"]).normalized().rotation_difference(pa).to_matrix() @ Rc
    qd = (Rn @ Rc.inverted()).to_quaternion()
    if qd.w < 0: qd.negate()
    v = Vector((qd.x, qd.y, qd.z)); pj = fa * v.dot(fa)
    t = 2 * math.atan2(pj.dot(fa), qd.w)
    tsup = max(TOR_LIM[0], min(TOR_LIM[1], math.degrees(t) * SUP[l])); t = math.radians(tsup * SUP[l]); qt = Quaternion(fa, t)
    qs = qd @ Quaternion(fa, 2 * math.atan2(pj.dot(fa), qd.w)).inverted()
    ax, ang = qs.to_axis_angle(); rv = ax * ang
    if ang > math.pi: rv = ax * (ang - 2 * math.pi)
    lg_t = (qt.to_matrix() @ Rc) @ m["l"]; pa_t = (qt.to_matrix() @ Rc) @ m["p"]
    fl = max(-math.radians(PUNHO_LIM), min(math.radians(PUNHO_LIM), rv.dot(lg_t))); dvv = max(-math.radians(DESVIO_LIM), min(math.radians(DESVIO_LIM), rv.dot(pa_t)))
    rv2 = lg_t * fl + pa_t * dvv; qs2 = Quaternion(rv2.normalized(), rv2.length) if rv2.length > 1e-6 else Quaternion()
    for b, fr_ in zip(TWB, TWF):
        if l + b in PB: girar_w(l + b, Quaternion(fa, t * fr_))
    ffa, rfa, _ = BIO._frame(l + "ForeArm"); sg = 1 if l == "Right" else -1
    for esc in (1.0, 0.85, 0.7, 0.55, 0.4, 0.25, 0.1, 0.0):
        qe = Quaternion().slerp(qs2, esc); set_rot_w(l + "Hand", (qe @ qt).to_matrix() @ Rc)
        hd = (PH(l + "HandMiddle1") - PH(l + "Hand")).normalized(); angp = math.degrees(fa.angle(hd)); db = hd - fa * fa.dot(hd)
        if db.length < 1e-6: break
        db.normalize()
        if abs(angp * db.dot(rfa) * sg) <= 28 and abs(angp * db.dot(ffa)) <= 75: break
    TORCAO.setdefault(l, {}).update(antebraco=tsup, punho=math.degrees(fl), desvio=math.degrees(dvv))
    e_now = (PH(l + "HandMiddle1") - PH(l + "Hand")).normalized()
    return math.degrees(e_now.angle(e))
