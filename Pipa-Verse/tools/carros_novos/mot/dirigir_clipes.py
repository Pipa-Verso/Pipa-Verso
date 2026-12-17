# Motorista — animações de dirigir com pedais e câmbio (06/10/2026, Eduardo: "A mão precisa segurar o volante e às vezes
# trocar a marcha... precisa também animar os pés nos pedais de acelerar, frear e embreagem").
# Base: dirigir.py (banco, mãos no aro, pés). Aqui o estado de cada quadro diz onde está cada membro e quanto cada peça
# do carro está acionada; o pé/a mão vão até a PEÇA (pedal/bola da alavanca) na posição em que ela está naquele quadro.
# Clipes (CARRO = bpy.app.driver_namespace["carro_motorista"]):
#   dirigir_<c>          laço 61 q: pé direito no acelerador (pedal a 6°), esquerdo descansando
#   frear_<c>            laço 61 q: pé direito no freio (pedal a 10°), acelerador solto
#   pe_acel_freio_<c>    13 q: pé passa do acelerador ao freio levantando 4 cm (o jogo toca ao contrário para voltar)
#   marcha_1_2_<c>, marcha_2_3_<c>, marcha_3_4_<c>   43 q (1,4 s): solta o acelerador, pisa a embreagem, mão direita
#                        vai à bola da alavanca, troca no H, volta ao volante, solta a embreagem, volta a acelerar
# As peças (Pedal_Acel/Freio/Embr, Alavanca) ganham as próprias ações (<peça>_<clipe>) para conferir no Blender; no jogo
# o ângulo delas vai junto no JSON da pose.
import bpy, math, json
from mathutils import Vector, Matrix, Quaternion
CARRO = bpy.app.driver_namespace.get("carro_motorista", "Chevette")
D = r"D:\Pipa Verse\Pipa-Verse\tools\carros_novos\mot"   # 16/10: carros sem marca (cópia)
src = open(D + r"\dirigir.py", encoding="utf-8").read()
src = src[:src.index("acao = bpy.data.actions.get(NOME)")]                # só as definições (aro, fechar_dedos, pose...)
g = {"__name__": "__lib__", "bpy": bpy}; exec(compile(src, "dirigir.py", "exec"), g)
G, P, Wm, setW, rotW, ik2, upd = g["G"], g["P"], g["Wm"], g["setW"], g["rotW"], g["ik2"], g["upd"]
O, F, L, U, EIXO, RF, quadro_mao, OFF, ss, DEDOS = g["O"], g["F"], g["L"], g["U"], g["EIXO"], g["RF"], g["quadro_mao"], g["OFF"], g["ss"], g["DEDOS"]
C = g["C"]; W = g["W"]; flexao = g["flexao"]; ANK_BOLA = g["ANK_BOLA"]; H_TORN = g["H_TORN"]
pose_base = g["pose"]
col = bpy.data.collections["Mot_" + CARRO]
PECA = {k: bpy.data.objects[f"{CARRO}_{k}"] for k in ("Pedal_Acel", "Pedal_Freio", "Pedal_Embr", "Alavanca")}
for o in PECA.values(): o.rotation_mode = 'XYZ'
# ---- geometria das peças (espaço local de cada peça, medido)
def sapata(o):
    """centro da face da sapata voltada para o motorista e a normal dela (espaço local da peça)"""
    vs = [v.co for v in o.data.vertices]; zmin = min(v.z for v in vs); zmax = max(v.z for v in vs)
    base = [v for v in vs if v.z < zmin + 0.06] if o.get("sinal", 1.0) > 0 else [v for v in vs if v.z > zmax - 0.06]   # sapata
    c = sum(base, Vector()) / len(base); ymin = min(v.y for v in base)
    p = Vector((c.x, ymin, c.z))
    ab = C.get("sapata_abaixo", 0.0)                                   # ônibus: bola abaixo do topo (dedos não entram no painel)
    if ab and o.get("sinal", 1.0) < 0:
        fundo = [v for v in vs if v.z < zmin + 0.06]; cf = sum(fundo, Vector()) / len(fundo)
        p = p + (Vector((c.x, min(v.y for v in fundo), cf.z)) - p).normalized() * ab   # desce pela face inclinada da sapata
    return p, Vector((0, -1, 0))                                       # -Y local = para o motorista
SAP = {k: sapata(PECA[k]) for k in ("Pedal_Acel", "Pedal_Freio", "Pedal_Embr")}
_av = PECA["Alavanca"].data.vertices; _zt = max(v.co.z for v in _av)
BOLA_L = sum((v.co for v in _av if v.co.z > _zt - 0.045), Vector()) / max(1, sum(1 for v in _av if v.co.z > _zt - 0.045))
R_BOLA = max((v.co - BOLA_L).length for v in _av if v.co.z > _zt - 0.045) * 0.92
H = {"N": (0, 0), 1: (-12, -10), 2: (12, -10), 3: (-12, 0), 4: (12, 0)}     # (frente/trás em X, lado em Y), graus
def por_peca(nome, rot_x=0.0, rot_y=0.0):
    o = PECA[nome]; sx = o.get("sinal", 1.0) if nome.startswith("Pedal") else 1.0     # pedal pendurado (+) ou de assoalho (-)
    o.rotation_euler = (math.radians(rot_x * sx), math.radians(rot_y), 0); upd()
def ponto_sapata(nome, folga=0.006):
    o = PECA[nome]; c, n = SAP[nome]; M = o.matrix_world
    return M @ (c + n * folga), (M.to_3x3() @ n).normalized()
def bola_mundo():
    return PECA["Alavanca"].matrix_world @ BOLA_L

def pe_no_pedal(l, nome, levanta=0.0, alvo_extra=None):
    """bola do pé na sapata (normal da sapata), calcanhar no assoalho atrás; levanta = cm acima (transição)"""
    b, n = ponto_sapata(nome)
    pe = C["pe_dir"] if l == "Right" else C["pe_esq"]
    cal = W(pe["calcanhar"]); cal = Vector((b.x, cal.y, cal.z))           # calcanhar alinhado com o pedal, no assoalho
    if alvo_extra is not None: b = alvo_extra
    b = b + U * levanta; cal = cal + U * levanta * 0.4
    return cal, b

def colocar_pe(l, cal, bola):
    """bola do pé fixa no alvo. Inclinação do pé = a da linha calcanhar->bola; se o tornozelo sair da lei
    (feedback-pe-humano: até 18° para cima, 33° para baixo), o pé gira em volta da bola (o calcanhar sai do assoalho)
    até o ângulo EXATO do limite — bisseção (contínua quadro a quadro, sem tremor). Inclinação maior = tornozelo menor."""
    d = (bola - cal).normalized(); ang0 = math.atan2(d.dot(U), d.dot(F))
    fora = C.get("joelho_esq_fora", 0.12) if l == "Left" else -C.get("joelho_dir_fora", 0.12)
    def aplicar(ang):
        Rq = Quaternion(EIXO, ang)
        tornozelo = bola + Rq @ (-F * ANK_BOLA + U * (H_TORN - 0.012))
        polo = P(l + "UpLeg") + F * 0.6 + U * 0.35 + L * fora
        ik2(l + "UpLeg", l + "Leg", l + "Foot", tornozelo, polo)
        Mf = Wm(l + "Foot"); Rn = (Rq.to_matrix() @ RF[l]).to_4x4(); Rn.translation = Mf.translation
        setW(l + "Foot", Rn @ Matrix.Diagonal(Mf.to_scale().to_4d()))
        return flexao(l)
    fx = aplicar(ang0)
    if fx > 18.0 or fx < -33.0:
        alvo = 18.0 if fx > 18.0 else -33.0
        a, b = (ang0, ang0 + math.radians(70)) if fx > 18.0 else (ang0 - math.radians(40), ang0)
        for _ in range(24):                                  # flexão cai quando a inclinação sobe
            m = (a + b) / 2
            if aplicar(m) > alvo: a = m
            else: b = m
        aplicar(b if fx > 18.0 else a)

# ---- pé x pedal pela MALHA (06/10, Eduardo: "os pés entrando dentro do pedal"): depois de posicionar o pé, mede quanto a
#      malha do pé passa da face da sapata de cada pedal (dentro da área da sapata) e recua o pé por essa medida + 3 mm
CORPO = bpy.data.objects["Default"]
_GR = {gr.index: gr.name for gr in CORPO.vertex_groups}
VPE = {l: [v.index for v in CORPO.data.vertices if v.groups and _GR[max(v.groups, key=lambda x: x.weight).group].startswith((l + "Foot", l + "Toe"))] for l in ("Left", "Right")}
def _sapata_caixa(o):
    vs = [v.co for v in o.data.vertices]; zmin = min(v.z for v in vs); zmax = max(v.z for v in vs)
    base = [v for v in vs if v.z < zmin + 0.06] if o.get("sinal", 1.0) > 0 else [v for v in vs if v.z > zmax - 0.06]
    return (min(v.x for v in base), max(v.x for v in base), min(v.y for v in base), min(v.z for v in base), max(v.z for v in base))
CAIXA = {k: _sapata_caixa(PECA[k]) for k in ("Pedal_Acel", "Pedal_Freio", "Pedal_Embr")}
def penetracao(l):
    """maior distância (m) que a malha do pé passa da face da sapata, e a normal da face (mundo) desse pedal"""
    dg = bpy.context.evaluated_depsgraph_get(); ev = CORPO.evaluated_get(dg); me = ev.to_mesh(); M = CORPO.matrix_world
    pts = [M @ me.vertices[i].co for i in VPE[l]]; ev.to_mesh_clear()
    pior = (0.0, None)
    for k, (x0, x1, yf, z0, z1) in CAIXA.items():
        o = PECA[k]; inv = o.matrix_world.inverted()
        for p in pts:
            q = inv @ p
            if x0 - 0.01 <= q.x <= x1 + 0.01 and z0 - 0.01 <= q.z <= z1 + 0.01 and yf - 0.012 < q.y < yf + 0.05:
                d = q.y - (yf - 0.012)                                   # face da sapata vista do motorista (pele de 1,2 cm)
                if d > pior[0]: pior = (d, (o.matrix_world.to_3x3() @ Vector((0, -1, 0))).normalized())
    return pior
# 16/10 (carros sem marca): pé x CARRO (assoalho, painel, interior) pela malha — na embreagem a ponta do pé entrava 4,7 cm
# no assoalho do carro novo. Mesma ideia do pé x pedal: mede e afasta o pé pela normal da face mais funda + 3 mm.
from mathutils.bvhtree import BVHTree
import bmesh as _bm
def _bvh_carro():
    # 16/10: lista fechada antes e malhas temporárias apagadas só no fim (apagar dentro do laço derrubava o Blender)
    objs = [o for o in col.all_objects if o.type == 'MESH' and o not in PECA.values() and "_Roda_" not in o.name
            and "Volante" not in o.name and "glass" not in o.name.lower()]
    bm = _bm.new(); tmp = []
    for o in objs:
        t = _bm.new(); t.from_mesh(o.data); t.transform(o.matrix_world)
        me = bpy.data.meshes.new("_tmp_carro"); t.to_mesh(me); t.free(); bm.from_mesh(me); tmp.append(me)
    for me in tmp: bpy.data.meshes.remove(me)
    bm.normal_update(); return BVHTree.FromBMesh(bm)
BVH_CARRO = _bvh_carro()
# 16/10: também a canela (encostava no acabamento embaixo do painel) e a malha inteira dos pedais (não só a face da sapata)
VCANELA = {l: [v.index for v in CORPO.data.vertices if v.groups and _GR[max(v.groups, key=lambda x: x.weight).group].startswith(l + "Leg")] for l in ("Left", "Right")}
def _bvh_pecas():
    bm = _bm.new(); tmp = []
    for o in [PECA[k] for k in ("Pedal_Acel", "Pedal_Freio", "Pedal_Embr")]:
        t = _bm.new(); t.from_mesh(o.data); t.transform(o.matrix_world)
        me = bpy.data.meshes.new("_tmp_peca"); t.to_mesh(me); t.free(); bm.from_mesh(me); tmp.append(me)
    for me in tmp: bpy.data.meshes.remove(me)
    bm.normal_update(); bv = BVHTree.FromBMesh(bm); bm.free(); return bv
def penetracao_carro(l):
    dg = bpy.context.evaluated_depsgraph_get(); ev = CORPO.evaluated_get(dg); me = ev.to_mesh(); M = CORPO.matrix_world
    pior = (0.0, None); bv_p = _bvh_pecas()
    for i in VPE[l] + VCANELA[l]:
        p = M @ me.vertices[i].co
        for bv in ((BVH_CARRO, bv_p) if i not in VCANELA_SET[l] else (BVH_CARRO,)):
            loc, nor, idx, dist = bv.find_nearest(p, 0.06)
            if loc is None: continue
            d = -(p - loc).dot(nor) + 0.001                              # 1 mm de folga (lei: ≤ 1 mm)
            if bv is bv_p and nor.dot(F) > 0.5: nor = -nor; d = 0.004   # 17/10: sapata fina: face de trás mais perto (pé dentro dela) -> sai para o motorista, aos poucos
            if d > pior[0]: pior = (d, nor.normalized())
    ev.to_mesh_clear()
    return pior
VCANELA_SET = {l: set(v) for l, v in VCANELA.items()}
def colocar_pe_sem_entrar(l, cal, bola):
    colocar_pe(l, cal, bola)
    for _ in range(10):
        d, n = penetracao(l)
        dc, nc = penetracao_carro(l)
        if d <= 0.0005 and dc <= 0.0005: break
        if dc > d: d, n = dc, nc
        bola = bola + n * (d + 0.003); cal = cal + n * (d + 0.003)
        colocar_pe(l, cal, bola)

def dist_bola(p): return (p - bola_mundo()).length
def mao_na_bola(u_fecha):
    """mão direita por cima da bola: palma para baixo, dedos para a frente, fecham até encostar na bola"""
    K = bola_mundo()
    Rm = quadro_mao("Right", F, -U)
    junta = K + U * (R_BOLA + 0.012) + F * 0.025
    return junta - Rm @ OFF["Right"], Rm

def fechar_na_bola(fecha):
    for d in DEDOS:
        for k in (1, 2, 3):
            pb = G.pose.bones[f"RightHand{d}{k}"]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = (0, 0, 0)
        upd()
        for k, lim in ((1, 80), (2, 90), (3, 70)):
            pb = G.pose.bones[f"RightHand{d}{k}"]
            prox = (lambda: G.matrix_world @ G.pose.bones[f"RightHand{d}{k + 1}"].head) if k < 3 else (lambda: G.matrix_world @ G.pose.bones[f"RightHand{d}3"].tail)
            ang = 0.0
            while ang < lim * fecha:
                if dist_bola(prox()) <= R_BOLA + 0.014: break
                ang += 3.0; pb.rotation_euler = (math.radians(ang), 0, 0); upd()

LEVANTA = 0.0
POLO_REL = (0.5, 0.45, 0.25)                                              # (baixo, fora, trás) do cotovelo, relativo ao ombro
def mao_direita_para(alvo, Rm, w_=1.0):
    for b in ("RightArm", "RightForeArm", "RightHand"): G.pose.bones[b].matrix_basis.identity()   # IK sempre do repouso: torção contínua
    upd()
    fora = -L
    k_ = ss(seg(w_, 0.0, 0.7))                                         # 17/10: polo do aro (dirigir.py) -> polo da troca, aos poucos (virada de uma vez dava tranco no braço)
    pb_, pf_, pt_ = [lerp(a_, b_, k_) for a_, b_ in zip((0.5, 0.45, 0.25), POLO_REL)]
    polo = P("RightArm") - U * pb_ + fora * pf_ - F * pt_               # cotovelo para baixo, para fora e para trás (longe do caminho da mão)
    ik2("RightArm", "RightForeArm", "RightHand", alvo, polo)
    Mh2 = Wm("RightHand"); sc3 = Mh2.to_scale(); Rn = Rm.to_4x4(); Rn.translation = Mh2.translation
    setW("RightHand", Rn @ Matrix.Diagonal(sc3.to_4d()))

def quadro(t_laco, est):
    """est: acel (graus), freio, embr, pe_dir ('acel'|'freio'|('troca', u)), pe_esq ('chao'|('embr', u)),
            mao_dir ('volante'|('ida', u)|('bola', u)|('volta', u)), alav (x, y)"""
    por_peca("Pedal_Acel", est["acel"]); por_peca("Pedal_Freio", est["freio"]); por_peca("Pedal_Embr", est["embr"])
    por_peca("Alavanca", *est["alav"])
    md = est["mao_dir"]
    w_tronco = 0.0 if md == "volante" else (1.0 if md[0] == "bola" else (ss(md[1]) if md[0] == "ida" else 1 - ss(md[1])))
    g["EXTRA_TRONCO"]["w"] = w_tronco
    pose_base(t_laco)                                                    # corpo, mãos no aro, pés na posição de descanso
    # ---- pé direito
    pd = est["pe_dir"]
    if isinstance(pd, str): pd = (pd,)
    if pd[0] == "acel": colocar_pe_sem_entrar("Right", *pe_no_pedal("Right", "Pedal_Acel"))
    elif pd[0] == "freio": colocar_pe_sem_entrar("Right", *pe_no_pedal("Right", "Pedal_Freio"))
    elif pd[0] == "solto":                                              # ("solto", w): w 0..1 = quanto a ponta saiu do pedal
        c, b = pe_no_pedal("Right", "Pedal_Acel"); w = ss(pd[1]); colocar_pe_sem_entrar("Right", c, b + (U * 0.015 - F * 0.02) * w)
    else:
        u = pd[1]; c0, b0 = pe_no_pedal("Right", "Pedal_Acel"); c1, b1 = pe_no_pedal("Right", "Pedal_Freio")
        ui = ss(u); lev = 0.04 * math.sin(math.pi * u)
        colocar_pe_sem_entrar("Right", c0.lerp(c1, ui) + U * lev * 0.4, b0.lerp(b1, ui) + U * lev - F * 0.02 * math.sin(math.pi * u))
    # ---- pé esquerdo: descanso no assoalho (pose_base) ou na embreagem
    pe_ = est["pe_esq"]
    if pe_ != "chao":
        u = pe_[1]                                                       # 0 = descanso, 1 = na embreagem
        if u > 0:
            pe = C["pe_esq"]; c0, b0 = W(pe["calcanhar"]), W(pe["bola"]); c1, b1 = pe_no_pedal("Left", "Pedal_Embr")
            b1 = b1 - F * 0.015; c1 = c1 - F * 0.015                   # 16/10: ponta do pé passava da sapata da embreagem
            ui = ss(u); lev = 0.035 * math.sin(math.pi * min(1.0, u))
            colocar_pe_sem_entrar("Left", c0.lerp(c1, ui) + U * lev * 0.4, b0.lerp(b1, ui) + U * lev)
    # ---- mão direita
    md = est["mao_dir"]
    if md != "volante":
        fase, u = md
        alvo_v = Wm("RightHand").translation.copy(); Rv = Wm("RightHand").to_3x3().normalized()   # pegada no aro (pose_base)
        alvo_b, Rb = mao_na_bola(1.0)
        if fase == "bola": w_ = 1.0
        else: w_ = ss(u) if fase == "ida" else 1 - ss(u)
        # 16/10: além de subir, recua 8 cm para o motorista no meio do caminho (em linha reta a mão atravessava o painel)
        recuo = 0.09 * ss(seg(w_, 0.0, 0.3)) * (1 - ss(seg(w_, 0.7, 1.0)))     # sai do aro para trás logo de cara
        arco = (U * 0.06 * math.sin(math.pi * w_) - F * recuo) if fase != "bola" else Vector()
        if fase != "bola": arco += U * LEVANTA * ss(seg(w_, 0.0, 0.3)) * (1 - ss(seg(w_, 0.8, 1.0)))   # 17/10: sobe ao sair da bola (a mão raspava nela)
        alvo = alvo_v.lerp(alvo_b, w_) + arco
        Rm = Quaternion(Rv.to_quaternion()).slerp(Rb.to_quaternion(), w_).to_matrix()
        mao_direita_para(alvo, Rm, w_)
        if w_ > 0.6: fechar_na_bola((w_ - 0.6) / 0.4)
        elif w_ < 0.25: pass                                              # dedos ainda na pegada (abrir colado ao aro furava o painel)
        else:
            for d in DEDOS:
                for k in (1, 2, 3):
                    pb = G.pose.bones[f"RightHand{d}{k}"]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = (math.radians((0, 10, 12, 8)[k]), 0, 0)
    upd()

# ---------------------------------------------------------------- clipes
def lerp(a, b, x): return a + (b - a) * x
def seg(t, a, b): return max(0.0, min(1.0, (t - a) / (b - a)))
TEMPO_MAO = (3, 16, 26, 39)                                                # ida i0-i1, bola, volta v0-v1 (quadros)
if CARRO == "Onibus":                                                       # 17/10: alavanca longe do aro (55 cm): cotovelo mais atrás e mão com mais tempo (salto do antebraço 38° -> 18°)
    POLO_REL = (-0.3, 0.4, 0.7); TEMPO_MAO = (1, 16, 25, 42); LEVANTA = 0.025
def troca(de, para):
    def est(q):                                                          # q = 0..42
        e = {"acel": 6.0, "freio": 0.0, "embr": 0.0, "pe_dir": "acel", "pe_esq": "chao", "mao_dir": "volante", "alav": H[de]}
        # pé direito solta o acelerador (0-6) e volta (34-42)
        a = 6.0 * (1 - ss(seg(q, 0, 6))) + 6.0 * ss(seg(q, 34, 42))
        e["acel"] = a; e["pe_dir"] = ("solto", seg(q, 0, 6) * (1 - seg(q, 34, 42)))
        # embreagem: pé vai (3-10), pisa até o fundo (8-12), segura, solta (28-36), volta ao descanso (34-40)
        e["embr"] = 18.0 * ss(seg(q, 7, 12)) * (1 - ss(seg(q, 28, 36)))
        e["pe_esq"] = ("embr", ss(seg(q, 3, 10)) * (1 - ss(seg(q, 33, 40))))
        # mão: ida (5-14), na bola (14-27), volta (27-36)
        i0, i1, v0, v1 = TEMPO_MAO
        if i0 <= q < i1: e["mao_dir"] = ("ida", seg(q, i0, i1))           # 0,43 s (a mão vira ~100°: mais rápido dava tranco no antebraço)
        elif i1 <= q < v0: e["mao_dir"] = ("bola", 1.0)
        elif v0 <= q < v1: e["mao_dir"] = ("volta", seg(q, v0, v1))
        # alavanca: de -> N (15-20) -> plano novo (20-22) -> para (22-26)
        xd, yd = H[de]; xp, yp = H[para]
        if q < 17: e["alav"] = (xd, yd)
        elif q < 21: u = ss(seg(q, 17, 21)); e["alav"] = (lerp(xd, 0, u), yd)
        elif q < 22: u = ss(seg(q, 21, 22)); e["alav"] = (0, lerp(yd, yp, u))
        elif q < 25: u = ss(seg(q, 22, 25)); e["alav"] = (lerp(0, xp, u), yp)
        else: e["alav"] = (xp, yp)
        return e
    return est
CLIPES = {
    f"dirigir_{CARRO.lower()}": (61, lambda q: {"acel": 6.0, "freio": 0.0, "embr": 0.0, "pe_dir": "acel", "pe_esq": "chao", "mao_dir": "volante", "alav": H[3]}),
    f"frear_{CARRO.lower()}": (61, lambda q: {"acel": 0.0, "freio": 10.0, "embr": 0.0, "pe_dir": "freio", "pe_esq": "chao", "mao_dir": "volante", "alav": H[3]}),
    f"pe_acel_freio_{CARRO.lower()}": (13, lambda q: {"acel": 6.0 * (1 - ss(q / 12)), "freio": 10.0 * ss(max(0.0, (q - 8) / 4)), "embr": 0.0,
                                                    "pe_dir": ("troca", q / 12), "pe_esq": "chao", "mao_dir": "volante", "alav": H[3]}),
    f"marcha_1_2_{CARRO.lower()}": (43, troca(1, 2)),
    f"marcha_2_3_{CARRO.lower()}": (43, troca(2, 3)),
    f"marcha_3_4_{CARRO.lower()}": (43, troca(3, 4)),
}
SO = bpy.app.driver_namespace.get("clipes_motorista")                    # só alguns (teste)
FILA = [(nome, n, est) for nome, (n, est) in CLIPES.items() if not SO or nome in SO]
ESTADO = {"i": 0, "q": 0, "curvas": None}
# a sequência de mostrar (NLA) sobrescreve a pose calculada: fica muda durante a geração e volta no fim
_NLA = [t for o in [G] + list(PECA.values()) if o.animation_data for t in o.animation_data.nla_tracks]
for t in _NLA: t.mute = True
def _passo():
    """um quadro por chamada do temporizador: o Blender redesenha entre eles (dá para acompanhar ao vivo)"""
    if ESTADO["i"] >= len(FILA):
        for t in _NLA: t.mute = False
        G.animation_data.action = None
        for o in PECA.values(): o.animation_data.action = None
        bpy.context.scene.frame_start = 0; print("CLIPES PRONTOS"); bpy.ops.wm.save_mainfile(); return None
    nome, n, est = FILA[ESTADO["i"]]; q = ESTADO["q"]
    if q == 0:
        # 16/10: apagar a ação antiga derrubava o Blender (faixas da NLA ainda apontavam para ela): renomeia, cria a nova e repõe nas faixas
        def _nova(o, an):
            velha = bpy.data.actions.get(an)
            if velha: velha.name = an + "_velha"; velha.use_fake_user = False
            nova = bpy.data.actions.new(an); nova.use_fake_user = True
            o.animation_data_create(); o.animation_data.action = nova
            if velha:
                for t in o.animation_data.nla_tracks:
                    for st in t.strips:
                        if st.action == velha: st.action = nova
            return nova
        _nova(G, nome)
        for k, o in PECA.items(): _nova(o, f"{k}_{nome}")
        ESTADO["curvas"] = {k: [] for k in PECA}
    e = est(q); quadro(q / 60.0, e)
    for pb in G.pose.bones:
        pb.rotation_mode = 'QUATERNION'; pb.keyframe_insert("rotation_quaternion", frame=q)
        if pb.name == "Hips": pb.keyframe_insert("location", frame=q)
    for k, o in PECA.items():
        o.keyframe_insert("rotation_euler", frame=q); ESTADO["curvas"][k].append([round(math.degrees(o.rotation_euler.x), 2), round(math.degrees(o.rotation_euler.y), 2)])
    bpy.context.scene.frame_current = q
    ESTADO["q"] += 1
    if ESTADO["q"] >= n:
        json.dump(ESTADO["curvas"], open(D + rf"\pecas_{nome}.json", "w")); print(nome, "pronto")
        ESTADO["i"] += 1; ESTADO["q"] = 0
    return 0.01
bpy.app.timers.register(_passo, first_interval=0.1)
print("geração quadro a quadro iniciada:", [f[0] for f in FILA])
