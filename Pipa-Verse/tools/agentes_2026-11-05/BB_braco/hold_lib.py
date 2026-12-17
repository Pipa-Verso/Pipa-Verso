# BB (05/11/2026) — Prólogo, quarto: segurar a foto com a MÃO APONTADA PARA CIMA (pedido do Eduardo, vídeo
# "Braço e computador.mp4": "em vez dele ficar com a mão para baixo segurando a foto quero que fique a mão apontada pra cima").
# Antes (segurar_foto_APROVADA, 16/10): a mão vinha por CIMA e pinçava o canto SUPERIOR direito, a foto pendurada abaixo dela.
# Agora: a mesma pinça aprovada (polpa do POLEGAR na frente da imagem, polpa do INDICADOR atrás), no canto INFERIOR direito;
# dedos para cima, a mão fica abaixo da foto e a foto fica de pé acima das pontas dos dedos, de frente para os olhos.
# A mão é obtida da pinça aprovada girada em volta do eixo da pinça (o papel gira entre as polpas) e levada ao canto de baixo.
# Medições na malha do avatar ADULTO do jogo (v5/med5.py); conferidor biomecanica.py; torção do antebraço nos ossos Twist.
import json, math, os
from mathutils import Vector, Matrix, Quaternion
BB = "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/BB_braco"
T01 = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T01_foto_chao"
exec(open(T01 + "/pegar_foto_chao.py", encoding="utf-8").read())      # pinça aprovada: REL, PIN, BASE_OK, DEDOS_OK, BIO
exec(open(T01 + "/v5/med5.py", encoding="utf-8").read())               # malha do adulto do jogo: DONO, _avaliar, colisao_corpo

def foto_da_acao(act, fr):
    """matriz da foto lida direto das curvas da ação (no Blender 5 a ação da foto não tem slot ligado ao objeto e não
    avalia: MF0 do pegar_foto_chao.py saía identidade)"""
    from mathutils import Euler
    loc, rot = [0.0] * 3, [0.0] * 3; quat = None
    for c in _curvas(act):
        if c.data_path == "location": loc[c.array_index] = c.evaluate(fr)
        elif c.data_path == "rotation_euler": rot[c.array_index] = c.evaluate(fr)
        elif c.data_path == "rotation_quaternion":
            quat = quat or [1.0, 0, 0, 0]; quat[c.array_index] = c.evaluate(fr)
    R = Quaternion(quat).to_matrix() if quat else Euler(rot, 'XYZ').to_matrix()
    M = R.to_4x4(); M.translation = Vector(loc); return M

G.animation_data.action = A_OK; sc.frame_set(0); upd()
BASE_OK = {pb.name: pb.matrix_basis.copy() for pb in G.pose.bones}
HH0 = Wm(M_ + "Hand").copy(); MF0 = foto_da_acao(FA_OK, 0)
REL = HH0.inverted() @ MF0
DEDOS_OK = {n: G.pose.bones[n].matrix_basis.copy() for n in (f"{M_}Hand{d}{k}" for d in ("Thumb", "Index", "Middle", "Ring", "Pinky") for k in (1, 2, 3))}
PIN = MF0.inverted() @ ((ponta(M_ + "HandThumb3") + ponta(M_ + "HandIndex3")) * 0.5)
zerar()

def repartir_torcao(l):
    """torção do antebraço repartida nos ossos Twist (¼ ½ ¾), nunca girando o ForeArm inteiro (cópia de v5/gerar5.py)"""
    for k in (1, 2, 3):
        b = G.pose.bones.get(f"{l}ForeArmTwist{k}Bind")
        if b: b.matrix_basis.identity()
    upd()
    Rf = Wm(l + "ForeArm").to_3x3().normalized(); Rh = Wm(l + "Hand").to_3x3().normalized()
    q = (Rf.inverted() @ Rh).to_quaternion(); tw = 2 * math.atan2(q.y, q.w)
    if tw > math.pi: tw -= 2 * math.pi
    if tw < -math.pi: tw += 2 * math.pi
    eixo = (P(l + "Hand") - P(l + "ForeArm")).normalized(); Mh = Wm(l + "Hand")
    for k, f in ((1, 0.25), (2, 0.5), (3, 0.75)):
        b = f"{l}ForeArmTwist{k}Bind"
        if b in G.pose.bones: rotW(b, Quaternion(eixo, tw * f))
    setW(l + "Hand", Mh)
    return math.degrees(tw)

HREL_OLD = REL.inverted()                       # mão no referencial da foto (pinça aprovada)
PIN_OLD = PIN.copy()
CANTO_X = W / 2 - PIN.x                         # quanto a pinça aprovada fica para dentro da borda lateral
CANTO_Y = H / 2 - PIN.y                         # e da borda de cima
DEDOS_R = {n: m for n, m in DEDOS_OK.items()}

def hrel_novo(th, phi, sobe):
    """mão no referencial da foto: a pinça aprovada girada th° em volta do eixo da pinça (normal da foto) e inclinada phi°
    (em volta do eixo X da foto, pela pinça), com a pinça no canto INFERIOR direito (sobe = m acima da borda de baixo)"""
    pin_new = Vector((PIN_OLD.x, -H / 2 + sobe, PIN_OLD.z))
    R = Matrix.Rotation(math.radians(phi), 4, 'X') @ Matrix.Rotation(math.radians(th), 4, 'Z')
    return Matrix.Translation(pin_new) @ R @ Matrix.Translation(-PIN_OLD) @ HREL_OLD

def foto_frente(fr, dist, desce, lat):
    """foto centralizada à frente dos olhos, de pé e de frente para eles (+X direita, +Y cima, +Z para o rosto)"""
    fase = 2 * math.pi * fr / N
    o = olhos(); c = o + F * dist - U * (desce - 0.004 * math.sin(fase)) + (-L) * lat
    z = (o - c).normalized(); y = U - z * U.dot(z); y.normalize(); x = y.cross(z).normalized()
    M = Matrix((x, y, z)).transposed().to_4x4(); M.translation = c
    return M

TW = {}
def montar_cima(fr, v):
    """v = dict(dist, desce, lat, th, phi, sobe, cot_fora, cot_baixo); devolve (matriz da foto, erro de alcance)"""
    corpo3(fr)
    Mf = foto_frente(fr, v["dist"], v["desce"], v["lat"])
    Mh = Mf @ hrel_novo(v["th"], v["phi"], v["sobe"])
    l = M_; sh = P(l + "Arm")
    for k in (1, 2, 3):
        b = G.pose.bones.get(f"{l}ForeArmTwist{k}Bind")
        if b: b.matrix_basis.identity()
    polo = sh - U * v["cot_baixo"] + fora_de(l) * v["cot_fora"] - F * 0.05
    ik2(l + "Arm", l + "ForeArm", l + "Hand", Mh.translation, polo)
    Mh2 = Wm(l + "Hand"); Rn = Mh.to_3x3().normalized().to_4x4(); Rn.translation = Mh2.translation
    setW(l + "Hand", Rn @ Matrix.Diagonal(Mh2.to_scale().to_4d()))
    for n, m in DEDOS_R.items(): G.pose.bones[n].matrix_basis = m.copy()
    upd()
    TW[l] = repartir_torcao(l)
    erro = (Wm(l + "Hand").translation - Mh.translation).length
    return Wm(l + "Hand") @ hrel_novo(v["th"], v["phi"], v["sobe"]).inverted(), erro

VM_MAO = [i for i, d in enumerate(DONO) if d.startswith(M_ + "Hand")]
def medir_foto(Mf, pts=None):
    """na malha do adulto: polpa do polegar (frente) e do indicador (costas) junto da pinça; pele da mão POR CIMA da imagem
    (lado da frente, tampando a foto); arestas da mão atravessando o papel"""
    if pts is None: pts = malha_mundo()
    inv = Mf.inverted(); loc = {i: inv @ pts[i] for i in VM_MAO}
    pin = Vector((PIN.x, -H / 2 + V_SOBE[0], 0))
    perto = lambda q: abs(q.x - pin.x) < 0.02 and abs(q.y - pin.y) < 0.02
    dentro = lambda q, m=0.0: abs(q.x) <= W / 2 - m and abs(q.y) <= H / 2 - m
    pol = [q.z for i, q in loc.items() if DONO[i].startswith(M_ + "HandThumb") and perto(q)]
    ind = [q.z for i, q in loc.items() if DONO[i].startswith(M_ + "HandIndex") and perto(q)]
    zt = min([z for z in pol if z > -0.004] or [9.0])            # pele do polegar mais perto do papel (frente)
    zi = max([z for z in ind if z < 0.004] or [-9.0])             # pele do indicador mais perto do papel (costas)
    # tampando a imagem: pele da mão à frente do papel e dentro dele (fora a ponta do polegar junto da pinça)
    tampa = sum(1 for i, q in loc.items() if dentro(q, 0.004) and 0.0 < q.z < 0.06 and not (DONO[i].startswith(M_ + "HandThumb") and perto(q)))
    cruz = 0
    for i, q in loc.items():
        pass
    return dict(polegar_mm=round(zt * 1000, 2), indicador_mm=round(-zi * 1000, 2), tampa=tampa)

def cruzando(Mf):
    """arestas da malha da mão que atravessam o papel (dentro do retângulo) — tem de ser 0"""
    dg = bpy.context.evaluated_depsgraph_get(); inv = Mf.inverted(); n = 0
    for o in AVM:
        ev = o.evaluated_get(dg); me = ev.to_mesh(); Mw = o.matrix_world
        d = _dono(o); loc = {}
        for v in me.vertices:
            if d[v.index].startswith(M_ + "Hand"): loc[v.index] = inv @ (Mw @ v.co)
        for e in me.edges:
            a, b = e.vertices
            if a in loc and b in loc:
                pa, pb_ = loc[a], loc[b]
                if (pa.z > 0) != (pb_.z > 0):
                    t = pa.z / (pa.z - pb_.z); x = pa.x + (pb_.x - pa.x) * t; y = pa.y + (pb_.y - pa.y) * t
                    if abs(x) <= W / 2 and abs(y) <= H / 2: n += 1
        ev.to_mesh_clear()
    return n

V_SOBE = [0.0]
def dedos_para_cima():
    """ângulo (°) entre a direção da mão (punho → base do dedo médio) e o vertical"""
    d = (P(M_ + "HandMiddle1") - P(M_ + "Hand")).normalized()
    return math.degrees(d.angle(U))

def avaliar_cima(v, detalhe=False):
    V_SOBE[0] = v["sobe"]
    Mf, err = montar_cima(0, v)
    tw, dob = pulso(M_); m = BIO.medir(); fora = BIO.fora(m)
    pts, tris_ = _avaliar(); mf = medir_foto(Mf, pts)
    ang = dedos_para_cima()
    n = err * 300 + sum(10.0 for _ in fora)
    n += max(0.0, abs(m["Right_punho"]) - 55) * 0.03 + max(0.0, abs(m["Right_punho_lat"]) - 20) * 0.05
    n += max(0.0, abs(TW[M_]) - 30) * 0.05
    n += max(0.0, ang - 25) * 0.01 + mf["tampa"] * 0.002
    n += abs(v["lat"]) * 0.5 + abs(v["dist"] - 0.30) * 0.5
    if detalhe:
        cc = colisao_corpo(pts, tris_)
        return n, dict(err_mm=round(err * 1000, 1), punho=round(m["Right_punho"]), punho_lat=round(m["Right_punho_lat"]),
                       torcao=round(TW[M_]), cotovelo=round(m["Right_cotovelo_flex"]), dedos_vs_vertical=round(ang),
                       fora=fora, foto=mf, cruzando=cruzando(Mf), corpo={k: x for k, x in cc.items() if x[0] < 3})
    return n
