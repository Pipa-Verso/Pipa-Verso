# BB (05/11) — a pose de segurar com a mão para cima: pega (dedos3.json) fixa na mão; a foto é posta à frente dos olhos e o
# braço vai até a mão que a segura (mão = foto × pega⁻¹), como na aprovada (pinca6), com a torção nos ossos Twist.
exec(open(BB + "/dedos_lib.py", encoding="utf-8").read())
XD = json.load(open(BB + "/dedos4.json"))
def rel_cima(xd=None):
    xd = xd or XD
    por_dedos(xd[:11]); pts = malha_mundo(); M, r = quadro_pega(xd[11:14], pts)
    Mf = M @ Matrix.Translation((-(W / 2 - CX), H / 2 - SOBE, 0))
    return Wm(M_ + "Hand").inverted() @ Mf                  # foto no referencial da mão
REL_C = None

def foto_olhos(fr, v):
    fase = 2 * math.pi * fr / N
    o = olhos(); c = o + F * v["dist"] - U * (v["desce"] - 0.004 * math.sin(fase)) + (-L) * v["lat"]
    z = (o - c).normalized(); y = U - z * U.dot(z); y.normalize(); x = y.cross(z).normalized()
    R = Matrix((x, y, z)).transposed()
    R = Quaternion(U, math.radians(v.get("yaw", 0))).to_matrix() @ Quaternion(x, math.radians(v.get("pitch", 0))).to_matrix() @ R
    R = Quaternion(z, math.radians(1.2) * math.sin(fase + 0.6)).to_matrix() @ R      # balanço leve (como a aprovada)
    M = R.to_4x4(); M.translation = c
    return M

def braco_esq_fora():
    """braço esquerdo solto (relaxar da aprovada), afastado da coxa até a pele não encostar (medido na malha)"""
    relaxar("Left")
    for k in range(12):
        pts, tris_ = _avaliar(); d = dist_regiao(pts, tris_, {"Left_mao", "Left_dedo", "Left_antebraco"}, {"Left_coxa", "tronco", "Right_coxa"})
        if d >= 0.004: return d
        sh = P("LeftArm"); alvo = P("LeftHand") + fora_de("Left") * 0.006 + F * 0.004
        ik2("LeftArm", "LeftForeArm", "LeftHand", alvo, sh - U * 0.25 - F * 0.3)
    return d

def montar_c(fr, v, esq=True):
    global REL_C
    corpo3(fr)
    if esq: braco_esq_fora()
    if REL_C is None: REL_C = rel_cima()
    Mf = foto_olhos(fr, v); Mh = Mf @ REL_C.inverted()
    l = M_; sh = P(l + "Arm")
    for k in (1, 2, 3):
        b = G.pose.bones.get(f"{l}ForeArmTwist{k}Bind")
        if b: b.matrix_basis.identity()
    polo = sh - U * v["cot_baixo"] + fora_de(l) * v["cot_fora"] - F * 0.05
    ik2(l + "Arm", l + "ForeArm", l + "Hand", Mh.translation, polo)
    Mh2 = Wm(l + "Hand"); Rn = Mh.to_3x3().normalized().to_4x4(); Rn.translation = Mh2.translation
    setW(l + "Hand", Rn @ Matrix.Diagonal(Mh2.to_scale().to_4d()))
    por_dedos(XD[:11])
    TW[l] = repartir_torcao(l)
    erro = (Wm(l + "Hand").translation - Mh.translation).length
    return Wm(l + "Hand") @ REL_C, erro

def nota_c(v, detalhe=False):
    Mf, err = montar_c(0, v, esq=detalhe)
    tw, dob = pulso(M_); m = BIO.medir(); fora = BIO.fora(m); ang = dedos_para_cima()
    n = err * 300 + 10.0 * len(fora)
    n += max(0.0, abs(m["Right_punho"]) - 55) * 0.05 + max(0.0, abs(m["Right_punho_lat"]) - 20) * 0.08
    n += max(0.0, abs(TW[M_]) - 40) * 0.15 + max(0.0, ang - 35) * 0.05
    n += abs(v["lat"]) * 0.3 + abs(v["dist"] - 0.26) * 0.5 + max(0.0, v["desce"] - 0.17) * 1 + abs(v.get("yaw", 0)) * 0.002 + abs(v.get("pitch", 0)) * 0.002
    if detalhe:
        pts, tris_ = _avaliar(); M = Mf @ Matrix.Translation(((W / 2 - CX), -(H / 2 - SOBE), 0))
        rt, ro, med = atravessa(M, pts); cc = colisao_corpo(pts, tris_)
        return n, dict(err_mm=round(err * 1000, 1), punho=round(m["Right_punho"]), punho_lat=round(m["Right_punho_lat"]), torcao=round(TW[M_]),
                       cotovelo=round(m["Right_cotovelo_flex"]), ombro_flex=round(m["Right_ombro_flex"]), ombro_abd=round(m.get("Right_ombro_abd", 0)),
                       dedos_vs_vertical=round(ang), fora=fora, polegar_atras=rt, dedos_atravessando=ro, cruzando=cruzando(Mf),
                       corpo={k: x for k, x in cc.items() if x[0] < 3})
    return n
