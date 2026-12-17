# 20/10/2026 — Loja Reelo Pipas: o avatar do jogador MOSTRA a rabiola (item à venda).
# Mão DIREITA segura a ponta da rabiola na pinça polpa do polegar × polpa do indicador (a pega aprovada da foto,
# segurar_foto_APROVADA: dorso para cima); a linha cai em laço até a mão ESQUERDA, que apoia um trecho deitado sobre as
# falanges médias (palma para cima, dedos em concha); dali a cauda cai até perto do chão.
# Rabiola = a aprovada da pipa realista (17/10): linha 0,8 mm, 46 tiras de sacola franzidas no nó, 2,0 m.
# Ajudantes do corpo = os da pose aprovada segurar_pipa (base/segurar_pipa_aprovada_fonte.py).
# Giro mão × antebraço repartido nos ForeArmTwist1/2/3Bind (1/4, 1/2, 3/4) — a pele do Genies só segue os *Twist*Bind.
import bpy, bmesh, math, json, os, random
from mathutils import Vector, Matrix, Quaternion, noise
from mathutils.bvhtree import BVHTree
RAIZ = "D:/Pipa Verse/Pipa-Verse"
AQUI = RAIZ + "/tools/loja/poses/rabiola"
BASE = RAIZ + "/tools/historia/foto_maos/base/segurar_pipa_aprovada_fonte.py"
TEXP = RAIZ + "/cenarios/pipa_realista/tex_APROVADO_2026-10-17"
g = {"SO_DEFINIR": True}
try: exec(compile(open(BASE, encoding="utf-8").read(), BASE, "exec"), g)
except RuntimeError as e:
    if str(e) != "SO_DEFINIR": raise
for k in ("G", "P", "Wm", "setW", "rotW", "ik2", "upd", "O", "F", "L", "U", "EIXO", "D_BOLA", "RF", "quadro_mao", "tornozelo_pitch",
          "tz_de", "fora_de", "HZ", "LAT_PE", "pulso", "MESH", "DONO"):
    globals()[k] = g[k]
for nome in ("pipa_loja_ref", "foto_ref"):
    o = bpy.data.objects.get(nome)
    if o:
        for c in list(o.children): bpy.data.objects.remove(c, do_unlink=True)
        bpy.data.objects.remove(o, do_unlink=True)
sc = bpy.context.scene
Wa = G.matrix_world
def PH(b): return Wa @ G.pose.bones[b].head
def ponta(b): return Wa @ G.pose.bones[b].tail
RL = 0.0004                                   # raio da linha da rabiola (aprovada)
COMP = 2.0                                    # comprimento da rabiola aprovada
TWB = ("ForeArmTwist1Bind", "ForeArmTwist2Bind", "ForeArmTwist3Bind"); TWF = (0.25, 0.5, 0.75)

# ---------------------------------------------------------------- corpo (igual à foto aprovada, cabeça olhando a rabiola)
def corpo():
    G.animation_data.action = None
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd()
    Mh = Wm("Hips"); Mh.translation = O + U * (HZ - O.z); setW("Hips", Mh)
    for b in ("Spine", "Spine1", "Spine2"): rotW(b, Quaternion(EIXO, math.radians(-1.5)))
    rotW("Neck", Quaternion(EIXO, math.radians(-8.0))); rotW("Head", Quaternion(EIXO, math.radians(-7.0)))
    for l in ("Left", "Right"):
        fora = fora_de(l); polo = P(l + "UpLeg") + F * 0.6 + fora * 0.12
        b = O + F * (D_BOLA + (0.02 if l == "Left" else -0.03)) + L * (LAT_PE if l == "Left" else -LAT_PE) + U * 0.014
        p = 0.0; a = tornozelo_pitch(b, p)
        for _ in range(40):
            ik2(l + "UpLeg", l + "Leg", l + "Foot", a, polo)
            if tz_de(l, p) <= 18.0 or p >= 40: break
            p += 1.0; a = tornozelo_pitch(b, p)
        Rf = Quaternion(EIXO, math.radians(-p)).to_matrix() @ RF[l]
        Mf = Wm(l + "Foot"); Rn = Rf.to_4x4(); Rn.translation = Mf.translation; setW(l + "Foot", Rn @ Matrix.Diagonal(Mf.to_scale().to_4d()))

def zerar_braco(l):
    for pb in G.pose.bones:
        n = pb.name
        if n.startswith(l + "Arm") or n.startswith(l + "ForeArm") or n.startswith(l + "Hand"): pb.matrix_basis.identity()
    upd()

def por_mao(l, Rm):
    """mão na orientação Rm; o giro em volta do antebraço é repartido nos ForeArmTwist (pele), o ForeArm não gira"""
    Mh2 = Wm(l + "Hand"); Rn = Rm.to_4x4(); Rn.translation = Mh2.translation; setW(l + "Hand", Rn @ Matrix.Diagonal(Mh2.to_scale().to_4d()))
    Rf = Wm(l + "ForeArm").to_3x3().normalized(); q = (Rf.inverted() @ Wm(l + "Hand").to_3x3().normalized()).to_quaternion()
    tw = 2 * math.atan2(q.y, q.w)
    if tw > math.pi: tw -= 2 * math.pi
    if tw < -math.pi: tw += 2 * math.pi
    fa = (PH(l + "Hand") - PH(l + "ForeArm")).normalized()
    for b, fr in zip(TWB, TWF):
        pb = G.pose.bones[l + b]; pb.matrix_basis.identity(); upd(); rotW(l + b, Quaternion(fa, tw * fr))
    Mh2 = Wm(l + "Hand"); Rn = Rm.to_4x4(); Rn.translation = Mh2.translation; setW(l + "Hand", Rn @ Matrix.Diagonal(Mh2.to_scale().to_4d()))
    return math.degrees(tw)

def torcao_par(a, b):
    ra = G.data.bones[a].matrix_local.to_3x3().normalized(); rb = G.data.bones[b].matrix_local.to_3x3().normalized()
    wa = Wm(a).to_3x3().normalized(); wb = Wm(b).to_3x3().normalized()
    q = ((ra.inverted() @ rb).inverted() @ wa.inverted() @ wb).to_quaternion()
    t = math.degrees(2 * math.atan2(q.y, q.w)); return (t + 180) % 360 - 180

# ---------------------------------------------------------------- mão DIREITA: pinça aprovada (foto)
PINCA = [44.85, 35.12, -2.0, -4.52, 10.0]      # dobra do indicador, polegar fechar, opor, polegar 2-3, giro do polegar (pinca7 aprovada)
def pinca_formar(l, y):
    for d, cv in (("Index", (y[0], y[0] * 1.1, y[0] * 0.5)), ("Middle", (72, 85, 55)), ("Ring", (76, 88, 58)), ("Pinky", (78, 90, 60))):
        for k, ang in zip((1, 2, 3), cv):
            pb = G.pose.bones[f"{l}Hand{d}{k}"]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = (math.radians(ang), 0, 0)
    for k, rot in ((1, (y[1], y[4], y[2])), (2, (y[3], 0, 0)), (3, (y[3] * 0.8, 0, 0))):
        pb = G.pose.bones[f"{l}HandThumb{k}"]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = tuple(math.radians(v) for v in rot)
    upd()

def malha():
    dg = bpy.context.evaluated_depsgraph_get(); ev = MESH.evaluated_get(dg); me = ev.to_mesh(); Mx = MESH.matrix_world
    vs = [Mx @ v.co for v in me.vertices]; ps = [tuple(p.vertices) for p in me.polygons]; ev.to_mesh_clear(); return vs, ps
VT = [i for i, d in enumerate(DONO) if d == "RightHandThumb3Bind"]
VI = [i for i, d in enumerate(DONO) if d == "RightHandIndex3Bind"]
def polpas(vs):
    best = None
    for i in VT:
        for j in VI:
            d = (vs[i] - vs[j]).length
            if best is None or d < best[0]: best = (d, vs[i], vs[j])
    return best

def orientar_dir(y, alvo_dir):
    """y = [giro da palma, desvio dos dedos, inclinação dos dedos]; palma para baixo (dorso para cima), como na foto"""
    ante = (PH("RightHand") - PH("RightForeArm")).normalized()
    dedos = Quaternion(U, math.radians(y[1])) @ ante
    lado = dedos.cross(U).normalized()
    dedos = (Quaternion(lado, math.radians(y[2])) @ dedos).normalized()
    base = U - dedos * U.dot(dedos)
    palma = Quaternion(dedos, math.radians(y[0])) @ (-base.normalized())
    return por_mao("Right", quadro_mao("Right", dedos, palma))

def mao_direita(C, y, pin):
    """punho por IK até a pinça cair em C; devolve (tw, vão, ponto do meio, eixo da pinça)"""
    l = "Right"; sh = P(l + "Arm"); polo = sh - U * 0.35 + fora_de(l) * 0.25 - F * 0.05
    alvo = C - F * 0.07 + U * 0.03
    for _ in range(4):
        zerar_braco(l); ik2(l + "Arm", l + "ForeArm", l + "Hand", alvo, polo)
        tw = orientar_dir(y, None); pinca_formar(l, pin)
        vs, _ = malha(); d, a, b = polpas(vs); meio = (a + b) * 0.5
        alvo = alvo + (C - meio)
    return tw, d, meio, (a - b).normalized()

# ---------------------------------------------------------------- mão ESQUERDA: concha, palma para cima
CONCHA = (18, 24, 12)
def mao_esquerda(C, y):
    """y = [desvio dos dedos (em volta do vertical, + para dentro), giro da palma (+ para dentro)]; C = punho"""
    l = "Left"; sh = P(l + "Arm"); polo = sh - U * 0.40 + fora_de(l) * 0.22 - F * 0.05
    zerar_braco(l); ik2(l + "Arm", l + "ForeArm", l + "Hand", C, polo)
    ante = (PH(l + "Hand") - PH(l + "ForeArm")).normalized(); ante_h = (ante - U * ante.dot(U)).normalized()
    dedos = (Quaternion(U, math.radians(-y[0])) @ ante_h).normalized()
    dedos = (dedos * math.cos(math.radians(y[2])) + U * math.sin(math.radians(y[2]))).normalized()
    palma = Quaternion(dedos, math.radians(-y[1])) @ U
    tw = por_mao(l, quadro_mao(l, dedos, palma))
    for d in ("Index", "Middle", "Ring", "Pinky"):
        for k, ang in zip((1, 2, 3), CONCHA):
            pb = G.pose.bones[f"{l}Hand{d}{k}"]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = (math.radians(ang), 0, 0)
    for k, rot in ((1, (8, 0, 10)), (2, (10, 0, 0)), (3, (8, 0, 0))):
        pb = G.pose.bones[f"{l}HandThumb{k}"]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = tuple(math.radians(v) for v in rot)
    upd()
    return tw

# ---------------------------------------------------------------- montar a pose (com busca curta nas mãos)
corpo()
upd()
import importlib, sys
def bezier(a, b, c, d, n):
    return [(1 - t) ** 3 * a + 3 * (1 - t) ** 2 * t * b + 3 * (1 - t) * t * t * c + t ** 3 * d for t in (k / n for k in range(n + 1))]
sys.path.insert(0, RAIZ + "/tools/animacao")
peito = P("Spine2"); ombroD = P("RightArm"); ombroE = P("LeftArm")
C_R = (ombroD + ombroE) * 0.5 + F * 0.32 - L * 0.08 - U * 0.08          # pinça: na frente do peito, um pouco à direita
PR = json.load(open(AQUI + "/busca.json")) if os.path.exists(AQUI + "/busca.json") else None
def nota_dir(y):
    tw, d, meio, eixo = mao_direita(C_R, y, PINCA)
    t, dob = pulso("Right")
    return abs(eixo.dot(U)) * 2 + max(0, dob - 55) * 0.02 + max(0, abs(tw) - 100) * 0.02 + (meio - C_R).length * 5, tw, dob, eixo
if PR is None:
    melhor = None
    for g0 in (-15, 0, 15):
        for g1 in (-30, -10, 10, 30):
            for g2 in (-50, -30, -10):
                r = nota_dir([g0, g1, g2])
                if melhor is None or r[0] < melhor[0][0]: melhor = (r, [g0, g1, g2])
    yR = melhor[1]; passo = [6, 8, 8]
    for _ in range(4):
        for i in range(3):
            for s in (1, -1):
                t = list(yR); t[i] += s * passo[i]; r = nota_dir(t)
                if r[0] < melhor[0][0]: melhor = (r, t); yR = t
        passo = [p * 0.6 for p in passo]
else:
    yR = PR["yR"]
# vão da pinça = diâmetro da linha (0,8 mm): pinça polpa com polpa — busca só nos dedos (polegar e indicador), braço parado
pin = PR.get("pin", list(PINCA)) if PR else list(PINCA)
mao_direita(C_R, yR, pin)
LIM = [(20, 75), (0, 75), (-35, 45), (-10, 45), (-40, 40)]
def nota_pin(y):
    pinca_formar("Right", y); vs_, ps_ = malha(); d, a, b = polpas(vs_)
    bv = BVHTree.FromPolygons(vs_, ps_); r = bv.find_nearest((a + b) * 0.5, 0.05)
    ds = r[3] if r[0] is not None else 0.05                              # pele (superfície) até o meio da pinça
    return abs(ds - (RL + 0.00015)) * 1000 + max(0.0, d - 0.003) * 1000, d
if not PR or "pin" not in PR:
    melhor = nota_pin(pin); passo = [8, 8, 8, 8, 10]
    for _ in range(9):
        for i in range(5):
            for s_ in (1, -1):
                t = list(pin); t[i] = max(LIM[i][0], min(LIM[i][1], t[i] + s_ * passo[i])); r = nota_pin(t)
                if r[0] < melhor[0]: melhor, pin = r, t
        passo = [p_ * 0.65 for p_ in passo]
twR, vaoR, PIN_C, PIN_EIXO = mao_direita(C_R, yR, pin)

C_L = (ombroD + ombroE) * 0.5 + F * 0.22 + L * 0.17 - U * 0.27         # punho esquerdo: mais baixo e à esquerda
def nota_esq(y):
    tw = mao_esquerda(C_L, y); t, dob = pulso("Left")
    return max(0, dob - 40) * 0.02 + abs(tw) * 0.004, tw, dob
if PR is None:
    melhor = None
    for a in (-20, 0, 20, 40):
        for b in (0, 20, 40):
            for c in (-10, 0, 10):
                r = nota_esq([a, b, c])
                if melhor is None or r[0] < melhor[0][0]: melhor = (r, [a, b, c])
    yL = melhor[1]
    json.dump(dict(yR=yR, yL=yL), open(AQUI + "/busca.json", "w"))
else:
    yL = PR["yL"]
twL = mao_esquerda(C_L, yL)
upd()

# ---------------------------------------------------------------- caminho da linha
vs, ps = malha()
BV_CORPO = BVHTree.FromPolygons(vs, ps)
mao_e = [i for i, d in enumerate(DONO) if d.startswith("LeftHand") and any(x in d for x in ("Index2", "Middle2", "Ring2", "Pinky2", "Index1", "Middle1", "Ring1", "Pinky1"))]
# apoio na esquerda: atravessa as falanges médias (Index2..Pinky2), linha deitada por cima da pele
eixo_dedos = (PH("LeftHandMiddle2") - PH("LeftHandMiddle1")).normalized()
cima_palma = U - eixo_dedos * U.dot(eixo_dedos); cima_palma.normalize()
atrav = eixo_dedos.cross(cima_palma).normalized()                        # de um lado ao outro da mão
c_ap = (PH("LeftHandIndex2") + PH("LeftHandPinky2")) * 0.5 + eixo_dedos * 0.004
if (PH("LeftHandPinky2") - c_ap).dot(atrav) < 0: atrav = -atrav          # atrav: do indicador para o mínimo (para a direita)
largura = (PH("LeftHandPinky2") - PH("LeftHandIndex2")).dot(atrav)
apoio = []
BV_M = BVHTree.FromPolygons(vs, ps)
pts_ap = []
for k in range(-12, 13):
    s_ = k / 12 * (largura * 0.5 + 0.010)
    base = c_ap + atrav * s_
    h = BV_M.ray_cast(base + cima_palma * 0.06, -cima_palma, 0.12)
    if h[0] is None: continue
    if (h[0] - base).dot(cima_palma) < -0.012: continue                 # caiu fora da mão
    pts_ap.append(h[0] + cima_palma * (RL + 0.0003))
# corda esticada pelos topos (a linha não afunda entre os dedos): casco convexo superior
def casco(pts):
    out = []
    for p in pts:
        while len(out) >= 2:
            a, b = out[-2], out[-1]
            ab = (b - a).dot(atrav); ap_ = (p - a).dot(atrav)
            hb = (b - a).dot(cima_palma); hp = (p - a).dot(cima_palma)
            if ab > 1e-9 and hb * ap_ <= hp * ab: out.pop()
            else: break
        out.append(p)
    return out
pts_ap = casco(pts_ap)
E_in = pts_ap[-1]            # lado do mínimo (de onde vem o laço)
E_out = pts_ap[0]            # lado do indicador (cauda)

def comp(pts): return sum((pts[i + 1] - pts[i]).length for i in range(len(pts) - 1))
# direção da linha na pinça: ⟂ ao eixo polegar–indicador, o mais para baixo possível
desce0 = -U - PIN_EIXO * (-U).dot(PIN_EIXO); desce0.normalize()
def folga_sinal(p):
    r = BV_M.find_nearest(p, 0.05)
    if r[0] is None: return 0.05
    return r[3] if (p - r[0]).dot(r[1]) >= 0 else -r[3]
def saida(ref, lim):
    """direção ⟂ à pinça (o mais perto de 'ref') com a maior folga da pele nos primeiros 2 cm"""
    best = None
    for th in range(-lim, lim + 1, 5):
        d = Quaternion(PIN_EIXO, math.radians(th)) @ ref
        f = min(folga_sinal(PIN_C + d * (k * 0.001)) for k in range(2, 21))
        nota = min(f, 0.004) - abs(th) * 0.00001
        if best is None or nota > best[0]: best = (nota, d, f)
    return best[1], best[2]
desce, f_desce = saida(desce0, 90)
fora_p = PIN_C - PH("RightHand"); fora_p = (fora_p - PIN_EIXO * fora_p.dot(PIN_EIXO)).normalized()
fora_p, f_fora = saida(fora_p, 90)
print(" saída da pinça: folga para baixo %.1f mm, pontinha %.1f mm" % (f_desce * 1000, f_fora * 1000))
topo = bezier(PIN_C + fora_p * 0.016 + desce * 0.004, PIN_C + fora_p * 0.010, PIN_C + fora_p * 0.004, PIN_C, 8)   # pontinha para FORA da pinça (à frente das pontas dos dedos)              # pontinha de 1,8 cm acima da pinça (com o nó de amarrar)
H_L = E_out.z
PROF = 0.24                                                              # laço raso entre as mãos (mostra a rabiola)
def laco(prof):
    sai = PIN_C + desce * 0.10
    chega = E_in + atrav * 0.03 - cima_palma * 0.06
    meio_b = (PIN_C + E_in) * 0.5 - U * prof
    a = bezier(PIN_C, sai, meio_b + (PIN_C - E_in) * 0.25, meio_b, 30)
    b = bezier(meio_b, meio_b + (E_in - PIN_C) * 0.25, chega, E_in, 30)
    return a + b[1:]
lc = laco(PROF)
cauda_len = COMP - comp(topo) - comp(pts_ap) - comp(lc)
def cauda():
    p0 = E_out; p1 = E_out - atrav * 0.025 - U * 0.005; p2 = E_out - atrav * 0.035 - U * 0.06
    cur = bezier(p0, p1, p2, p2 - U * 0.05, 20)
    base = cur[-1]; ch = Vector((base.x, base.y, 0.0))
    R0 = 0.07                                                            # curva macia até deitar no chão
    desce_v = base.z - R0 - RL
    nn = 80
    for k in range(1, nn + 1):
        t = k / nn; cur.append(base - U * desce_v * t + F * 0.006 * math.sin(t * 3.0) * t)
    a = cur[-1]; dir_chao = (F * 0.85 + L * 0.5).normalized()
    cur += bezier(a, a - U * R0 * 0.55, Vector((a.x, a.y, RL)) + dir_chao * R0 * 0.45, Vector((a.x, a.y, RL)) + dir_chao * R0, 16)[1:]
    resto = cauda_len - comp(cur)
    q = cur[-1]; ang = math.atan2(dir_chao.y, dir_chao.x); nn = max(10, int(resto / 0.01))
    for k in range(1, nn + 1):
        ang += 0.9 / nn * math.sin(k / nn * 5.0) * 2.2                       # deita em S no chão
        q = q + Vector((math.cos(ang), math.sin(ang), 0)) * (resto / nn); q.z = RL; cur.append(q.copy())
    return cur
caminho = topo + lc[1:] + list(reversed(pts_ap))[1:] + cauda()[1:]
# reamostra a cada 4 mm
def reamostrar(pts, passo=0.004):
    out = [pts[0]]; acc = 0.0
    for i in range(1, len(pts)):
        a, b = pts[i - 1], pts[i]; seg = (b - a).length
        while acc + seg >= passo:
            t = (passo - acc) / seg; a = a.lerp(b, t); out.append(a.copy()); seg = (b - a).length; acc = 0.0
        acc += seg
    out.append(pts[-1]); return out
caminho = reamostrar(caminho)
for _ in range(3):                                                         # nenhum ponto da linha dentro da pele
    for i, p in enumerate(caminho):
        if (p - PIN_C).length < 0.0012: continue                           # o meio da pinça (entre as polpas) fica
        r = BV_M.find_nearest(p, 0.03)
        if r[0] is None: continue
        sd = r[3] if (p - r[0]).dot(r[1]) >= 0 else -r[3]
        if sd < RL + 0.0002: caminho[i] = r[0] + r[1] * (RL + 0.0003)

# ---------------------------------------------------------------- objetos da rabiola (materiais da pipa aprovada)
def img(c, cor=True):
    i = bpy.data.images.load(c, check_existing=True)
    if not cor: i.colorspace_settings.name = 'Non-Color'
    return i
def material(nome, rug, tex_cor, tex_normal=None, forca=1.0, escala_n=None):
    if nome in bpy.data.materials: return bpy.data.materials[nome]
    m = bpy.data.materials.new(nome); m.use_nodes = True; nt = m.node_tree; bs = nt.nodes["Principled BSDF"]
    bs.inputs["Roughness"].default_value = rug
    uv = nt.nodes.new("ShaderNodeTexCoord"); t = nt.nodes.new("ShaderNodeTexImage"); t.image = tex_cor
    nt.links.new(uv.outputs["UV"], t.inputs["Vector"]); nt.links.new(t.outputs["Color"], bs.inputs["Base Color"])
    if tex_normal:
        tn = nt.nodes.new("ShaderNodeTexImage"); tn.image = tex_normal; nm = nt.nodes.new("ShaderNodeNormalMap"); nm.inputs["Strength"].default_value = forca
        if escala_n:
            mp = nt.nodes.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = (escala_n, escala_n, 1)
            nt.links.new(uv.outputs["UV"], mp.inputs["Vector"]); nt.links.new(mp.outputs["Vector"], tn.inputs["Vector"])
        else: nt.links.new(uv.outputs["UV"], tn.inputs["Vector"])
        nt.links.new(tn.outputs["Color"], nm.inputs["Color"]); nt.links.new(nm.outputs["Normal"], bs.inputs["Normal"])
    return m
M_LINHA = material("Pipa_linha", 0.88, img(TEXP + "/linha_cor.png"), img(TEXP + "/linha_normal.png", False))
N_PAPEL = img(TEXP + "/papel_normal.png", False)
def plastico(n): return material(f"Pipa_sacola_{n}", 0.3, img(TEXP + f"/sacola_{n}_cor.png"), N_PAPEL, 0.7, 3)

col = bpy.data.collections.get("rabiola_loja")
if col:
    for o in list(col.objects): bpy.data.objects.remove(o, do_unlink=True)
else:
    col = bpy.data.collections.new("rabiola_loja"); sc.collection.children.link(col)
def objeto(nome, bm, mat):
    me = bpy.data.meshes.new(nome); bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth = True
    me.materials.append(mat); o = bpy.data.objects.new(nome, me); col.objects.link(o); return o
def tubo(nome, pts, raio, lados=8, mat=None):
    bm = bmesh.new(); uvl = bm.loops.layers.uv.new("UV"); aneis = []; ac = [0.0]
    for i in range(1, len(pts)): ac.append(ac[-1] + (pts[i] - pts[i - 1]).length)
    for i, p in enumerate(pts):
        t = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
        ref = Vector((0, 1, 0)) if abs(t.y) < 0.9 else Vector((1, 0, 0))
        e1 = t.cross(ref).normalized(); e2 = t.cross(e1).normalized()
        aneis.append([bm.verts.new(p + (e1 * math.cos(2 * math.pi * k / lados) + e2 * math.sin(2 * math.pi * k / lados)) * raio) for k in range(lados)])
    for i in range(len(pts) - 1):
        for k in range(lados):
            k2 = (k + 1) % lados
            f = bm.faces.new((aneis[i][k], aneis[i][k2], aneis[i + 1][k2], aneis[i + 1][k]))
            for lp, (u, v) in zip(f.loops, ((k / lados, ac[i] * 20), ((k + 1) / lados, ac[i] * 20), ((k + 1) / lados, ac[i + 1] * 20), (k / lados, ac[i + 1] * 20))): lp[uvl].uv = (u, v)
    bm.faces.new(list(reversed(aneis[0]))); bm.faces.new(aneis[-1]); bm.normal_update()
    return objeto(nome, bm, mat or M_LINHA)
tubo("rabiola_linha", caminho, RL)
# nó de amarrar na pontinha de cima (onde amarra na pipa)
nk = [topo[0] + (Vector((math.cos(a) * 0.0022, math.sin(a) * 0.0016, math.sin(2 * a) * 0.001))) for a in [2 * math.pi * k / 16 for k in range(17)]]
tubo("rabiola_no_ponta", nk, RL * 1.3, 6)

# tiras: a cada 1,93/46 m (como a aprovada), fora das mãos; pontas caem com o peso (gravidade)
ac = [0.0]
for i in range(1, len(caminho)): ac.append(ac[-1] + (caminho[i] - caminho[i - 1]).length)
def ponto_em(s):
    for i in range(1, len(ac)):
        if ac[i] >= s:
            t = (s - ac[i - 1]) / max(1e-9, ac[i] - ac[i - 1]); return caminho[i - 1].lerp(caminho[i], t), (caminho[i] - caminho[i - 1]).normalized()
    return caminho[-1], (caminho[-1] - caminho[-2]).normalized()
MAOS = [PIN_C, (E_in + E_out) * 0.5]
random.seed(7)
CORES = [0, 1, 2]
pele_mao = [vs[i] for i, d in enumerate(DONO) if "Hand" in d]
BV_PELE = BVHTree.FromPolygons(vs, ps)
tiras = []; pulos = 0
NT = 46
def tira_pts(c, t, giro, k):
    lado = Vector((math.cos(giro), math.sin(giro), 0.3 * math.sin(giro * 2))); lado = (lado - t * lado.dot(t)).normalized()
    cima = t.cross(lado).normalized(); grade = []
    for a in range(15):
        ua = a / 14 * 2 - 1; larg = 0.034 * (0.18 + 0.82 * abs(ua) ** 0.6); fil = []
        for b in range(5):
            vb = b / 4 - 0.5
            p = c + lado * (ua * 0.065) + t * (vb * larg)
            p += -U * (0.022 * ua * ua)                            # as pontas caem com o peso
            p += cima * (0.004 * noise.noise(Vector((ua * 6, vb * 6, k + 1))) + 0.006 * ua * math.sin(vb * 3))
            if p.z < 0.0008 + 0.0003: p.z = 0.0011 + 0.0002 * abs(ua)
            fil.append(p)
        grade.append(fil)
    return grade
def folga(grade):
    m = 9.0
    for fil in grade:
        for p in fil:
            r = BV_CORPO.find_nearest(p, 0.05)
            if r[0] is not None: m = min(m, r[3])
    return m
for k in range(NT):
    s0 = (k + 1) * (1.93 / NT) + comp(topo)
    melhor = None
    for tent in range(36):
        s = s0 + (0, 0.006, -0.006, 0.012, -0.012, 0.018)[tent // 6]
        c, t = ponto_em(s)
        if any((c - m).length < 0.035 for m in MAOS): continue
        giro = random.uniform(0, math.pi)
        gr = tira_pts(c, t, giro, k); f = folga(gr)
        if melhor is None or f > melhor[0]: melhor = (f, gr, c, t)
        if f > 0.010: break
    if melhor is None or melhor[0] < 0.003: pulos += 1; continue
    c, t = melhor[2], melhor[3]
    f, gr = melhor[0], melhor[1]
    bm = bmesh.new(); uvl = bm.loops.layers.uv.new("UV")
    vv = [[bm.verts.new(p) for p in fil] for fil in gr]
    for a in range(14):
        for b in range(4):
            fc = bm.faces.new((vv[a][b], vv[a + 1][b], vv[a + 1][b + 1], vv[a][b + 1]))
            for lp, (uu, vq) in zip(fc.loops, ((a, b), (a + 1, b), (a + 1, b + 1), (a, b + 1))): lp[uvl].uv = (uu / 14, vq / 4 * 0.4)
    bm.normal_update()
    o = objeto(f"rabiola_tira_{k:02d}", bm, plastico(CORES[k % 3])); o.modifiers.new("espessura", 'SOLIDIFY').thickness = 0.0003
    lado = (gr[14][2] - gr[0][2]).normalized(); cima = t.cross(lado).normalized()
    tubo(f"rabiola_no_{k:02d}", [c + lado * math.cos(a) * 0.0028 + cima * math.sin(a) * 0.0028 for a in [2 * math.pi * j / 12 for j in range(13)]], RL * 1.2, 6)
    tiras.append((k, f))

# ---------------------------------------------------------------- grava a pose (todos os ossos, inclusive *Bind)
NOME = "segurar_rabiola"
old = bpy.data.actions.get(NOME)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new(NOME); acao.use_fake_user = True; G.animation_data.action = acao
for fr in (0, 59):
    for pb in G.pose.bones:
        pb.keyframe_insert("location", frame=fr)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=fr)
sc.frame_start = 0; sc.frame_end = 59; sc.frame_set(0)

# ---------------------------------------------------------------- medidas
vs, ps = malha()
BV = BVHTree.FromPolygons(vs, ps)
def dist_linha_pele(pts):
    m = 9.0
    for p in pts:
        r = BV.find_nearest(p, 0.05)
        if r[0] is not None: m = min(m, r[3] - RL)
    return m
perto_R = [p for p in caminho if (p - PIN_C).length < 0.012]
perto_L = [p for p in caminho if (p - (E_in + E_out) * 0.5).length < largura * 0.5 + 0.004]
dR = dist_linha_pele(perto_R); dL = dist_linha_pele(perto_L)
# dentro do corpo? centro da linha com a pele mais perto que o raio, ou do lado de dentro da normal
dentro = 0; menor_long = 9.0
for p in caminho:
    r = BV.find_nearest(p, 0.2)
    if r[0] is None: continue
    DIRS6 = [Vector(v) for v in ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1))]
    if sum(1 for dd in DIRS6 if (h := BV.ray_cast(p + dd * 0.00005, dd, 0.5))[0] is not None and h[1].dot(dd) > 0) >= 5:
        dentro += 1; print("  dentro:", [round(x, 4) for x in p], "perto da pinça" if (p - PIN_C).length < 0.03 else "", round(r[3] * 1000, 2), "mm")
    if all((p - m).length > 0.05 for m in MAOS): menor_long = min(menor_long, r[3])
print("RESULTADO")
print(" pinça direita: vão polpa-polpa %.2f mm (linha %.1f mm); polegar fechar %.1f°" % (vaoR * 1000, 2 * RL * 1000, pin[1]))
print(" linha × pele: mão direita %.2f mm, mão esquerda %.2f mm (superfície a superfície)" % (dR * 1000, dL * 1000))
print(" pontos da linha dentro do corpo: %d; menor folga linha × corpo fora das mãos: %.1f mm" % (dentro, menor_long * 1000))
print(" menor altura: linha %.2f mm, tiras %.2f mm (chão z=0)" % (min(p.z for p in caminho) * 1000, min(v.co.z for o in col.objects if o.name.startswith("rabiola_tira") for v in o.data.vertices) * 1000))
print(" laço: profundidade %.0f cm; cauda %.0f cm; ponta a %.0f cm do chão; tiras %d (puladas nas mãos %d); menor folga tira × corpo %.1f mm"
      % (PROF * 100, cauda_len * 100, caminho[-1].z * 100, len(tiras), pulos, min(f for k, f in tiras) * 1000))
print(" giro antebraço→mão: direita %.0f°, esquerda %.0f° (repartido em 4 juntas = %.0f° / %.0f° por junta)" % (twR, twL, abs(twR) / 4, abs(twL) / 4))
for l in ("Right", "Left"):
    tt = [torcao_par(l + "ForeArm", l + "ForeArmTwist1Bind"), torcao_par(l + "ForeArmTwist1Bind", l + "ForeArmTwist2Bind"),
          torcao_par(l + "ForeArmTwist2Bind", l + "ForeArmTwist3Bind"), torcao_par(l + "ForeArmTwist3Bind", l + "Hand"),
          torcao_par(l + "Arm", l + "ForeArm")]
    t, dob = pulso(l)
    print(f" {l}: torção FT1 {tt[0]:.0f}° FT2 {tt[1]:.0f}° FT3 {tt[2]:.0f}° mão {tt[3]:.0f}° cotovelo {tt[4]:.0f}°; pulso dobra {dob:.0f}°")
json.dump(dict(yR=yR, yL=yL, pin=pin, prof=PROF), open(AQUI + "/busca.json", "w"))
