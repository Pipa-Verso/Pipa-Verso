# t06 (26/11/2026): pose aprovada "segurar_carretel" + PegadaNaMao.Afastar (mesmos números do JogoCenasLoja.cs) com o rolinho e o
# carretel novo. Mede: Biomecanica (todas as juntas, todos os quadros), torção da pele por junta, malha da mão × malha da peça
# (mm com sinal, paridade de raios em 3 direções), antebraço/mão × tronco/quadril. Roda no Blender visível (cópia do .blend).
import bpy, math, json
from mathutils import Vector, Matrix, Quaternion
from mathutils.bvhtree import BVHTree
RAIZ = r"D:\Pipa Verse\Pipa-Verse"
PASTA_FBX = RAIZ + r"\tools\pedidos_2026-11-26b\modelos\novo\Resources\Pipa"
exec(open(RAIZ + r"\tools\animacao\biomecanica.py", encoding="utf-8").read(), globals())
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; M = bpy.data.objects["Default"]; car = bpy.data.objects["carretel_manivela"]
APROVADA = "segurar_carretel"
# --- números do JogoCenasLoja.cs (t06)
PLANO_D, PLANO_E, FOLGA, ROL_ACIMA, GIRO_MAX, COT_MAX = 0.0460, 0.0483, 0.003, 0.015, 12.0, 145.0
ANDAR = {"Rolinho_Linha_Nivel1": (-0.0029, -0.0030), "Carretel_Novo": (0.0321, 0.0362)}
PECAS = globals().get("PECAS", ("Rolinho_Linha_Nivel1", "Carretel_Novo"))
SINAIS = globals().get("SINAIS", (1, -1))   # o FBX no Unity pode vir com X invertido: confere os dois lados da peça

def upd(): bpy.context.view_layer.update()
def Wm(b): return G.matrix_world @ G.pose.bones[b].matrix
def P(b): return Wm(b).translation.copy()
def setW(b, Mx): G.pose.bones[b].matrix = G.matrix_world.inverted() @ Mx; upd()
def rotW(b, q):
    Mx = Wm(b); p = Mx.translation.copy(); setW(b, Matrix.Translation(p) @ q.to_matrix().to_4x4() @ Matrix.Translation(-p) @ Mx)
def R3(b): return Wm(b).to_3x3().normalized()

GR = {g.index: g.name for g in M.vertex_groups}
dono = {v.index: GR[max(v.groups, key=lambda x: x.weight).group] for v in M.data.vertices if v.groups}
MAO = {l: [i for i, n in dono.items() if n.startswith(l + "Hand")] for l in ("Left", "Right")}
BRACO = [i for i, n in dono.items() if n.startswith(("LeftForeArm", "RightForeArm", "LeftHand", "RightHand"))]
TRONCO = {"HipsBind", "SpineBind", "Spine1Bind", "Spine2Bind"}
DIRS = [Vector((0.31, 0.52, 0.79)).normalized(), Vector((-0.7, 0.2, -0.68)).normalized(), Vector((0.1, -0.95, 0.3)).normalized()]
def cruz(bvh, p, d):
    n = 0; o = p.copy()
    for _ in range(60):
        h = bvh.ray_cast(o, d, 2.0)
        if h[0] is None: break
        n += 1; o = h[0] + d * 1e-5
    return n
def dentro(bvh, p): return all(cruz(bvh, p, d) % 2 == 1 for d in DIRS)

def eixo_carretel():
    """centro do tambor C, L (lado da mão esquerda = +X do referencial do carretel_manivela no Unity), U (cima, +Y)"""
    W = car.matrix_world; R = W.to_3x3()
    C = W @ Vector((0, 0, 0.049)); L = -(R @ Vector((0, 0, 1))).normalized(); U = (R @ Vector((0, 1, 0))).normalized()
    return C, L, U

def importar(nome):
    antes = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=PASTA_FBX + "\\" + nome + ".fbx")
    novos = [o for o in bpy.data.objects if o not in antes]
    malha = [o for o in novos if o.type == 'MESH'][0]
    # malha nos dados do FBX (eixo do tubo = X dos dados, como no Unity): junta tudo num objeto sem pai, sem giro
    me = malha.data.copy(); ob = bpy.data.objects.new("t06_" + nome, me); sc.collection.objects.link(ob)
    for o in novos: bpy.data.objects.remove(o, do_unlink=True)
    xs = [v.co.x for v in me.vertices]; ys = [v.co.y for v in me.vertices]; zs = [v.co.z for v in me.vertices]
    return ob, (min(xs), max(xs), min(ys), max(ys), min(zs), max(zs))

# --- IK do PegadaNaMao.Braco/Resolver (mesmo algoritmo: ombro e cotovelo no plano do cotovelo da pose, mão guarda o giro de mundo,
#     cotovelo ≤ COT_MAX, punho muda no máximo GIRO_MAX graus em relação ao antebraço; senão anda só a fração que cabe)
def resolver(l, alvo):
    S, E, H = P(l + "Arm"), P(l + "ForeArm"), P(l + "Hand")
    l1, l2 = (E - S).length, (H - E).length; d = alvo - S
    interno = math.radians(180 - COT_MAX); dmin = math.sqrt(max(0, l1 * l1 + l2 * l2 - 2 * l1 * l2 * math.cos(interno)))
    dist = min(max(d.length, dmin), l1 + l2 - 1e-4); dn = d.normalized()
    polo = E - S; n = polo - dn * polo.dot(dn)
    if n.length < 1e-8: return
    n.normalize(); ca = max(-1, min(1, (l1 * l1 + dist * dist - l2 * l2) / (2 * l1 * dist)))
    En = S + dn * (l1 * ca) + n * (l1 * math.sqrt(1 - ca * ca))
    rotW(l + "Arm", (E - S).rotation_difference(En - S))
    E2, H2 = P(l + "ForeArm"), P(l + "Hand")
    rotW(l + "ForeArm", (H2 - E2).rotation_difference((S + dn * dist) - E2))

def braco(l, delta):
    nomes = (l + "Arm", l + "ForeArm", l + "Hand")
    guard = {b: G.pose.bones[b].matrix.copy() for b in nomes}
    H0 = P(l + "Hand"); rM = R3(l + "Hand"); Mh0 = Wm(l + "Hand"); alvo = H0 + delta
    punho0 = R3(l + "ForeArm").inverted() @ rM
    peso = 1.0; giro = 0.0
    for it in range(6):
        for b in nomes: G.pose.bones[b].matrix = guard[b]
        upd()
        resolver(l, H0.lerp(alvo, peso))
        Mh = Wm(l + "Hand"); Rn = rM.to_4x4(); Rn.translation = Mh.translation; setW(l + "Hand", Rn @ Matrix.Diagonal(Mh0.to_scale().to_4d()))
        giro = math.degrees((punho0.to_quaternion()).rotation_difference((R3(l + "ForeArm").inverted() @ rM).to_quaternion()).angle)
        if giro > 180: giro = 360 - giro
        if giro <= GIRO_MAX + 0.01: break
        peso *= min(1, GIRO_MAX / giro) * 0.98
    return (alvo - P(l + "Hand")).length, giro

TWB = ("ForeArmTwist1Bind", "ForeArmTwist2Bind", "ForeArmTwist3Bind")
REST = {b.name: b.matrix_local.to_3x3().normalized() for b in G.data.bones}
def torcao(a, b):
    q = ((REST[a].inverted() @ REST[b]).inverted() @ R3(a).inverted() @ R3(b)).to_quaternion()
    t = math.degrees(2 * math.atan2(q.y, q.w)); return (t + 180) % 360 - 180
CADEIA = {l: [(l + "ForeArmTwist1Bind", l + "ForeArmTwist2Bind"), (l + "ForeArmTwist2Bind", l + "ForeArmTwist3Bind"),
              (l + "ForeArmTwist3Bind", l + "HandBind"), (l + "ArmTwist3Bind", l + "ForeArmTwist1Bind")] for l in ("Left", "Right")}

# --- Biomecanica no repouso
G.animation_data.action = None
for pb in G.pose.bones: pb.matrix_basis.identity()
upd(); bio = Biomecanica(G)
acao_ap = bpy.data.actions[APROVADA]
car_acao = car.animation_data.action

RES = {}
# linha de base: a pose aprovada (sem peça nova) — onde fica a face de dentro de cada mão ao longo do eixo
G.animation_data.action = acao_ap
base = {}
for fr in (0, 15, 30, 45):
    sc.frame_set(fr); upd(); C, L, U = eixo_carretel()
    dg = bpy.context.evaluated_depsgraph_get(); me = M.evaluated_get(dg).to_mesh(); W = M.matrix_world
    sE = min(((W @ me.vertices[i].co) - C).dot(L) for i in MAO["Left"]); sD = min(((W @ me.vertices[i].co) - C).dot(-L) for i in MAO["Right"])
    M.evaluated_get(dg).to_mesh_clear(); base[fr] = (round(sE * 1000, 1), round(sD * 1000, 1))
RES["plano_mao_aprovada_mm_E_D"] = base

for nome in PECAS:
    ob, caixa = importar(nome)
    meia = max(abs(caixa[0]), abs(caixa[1]))
    acima = ROL_ACIMA if nome.startswith("Rolinho") else 0.0
    if nome.startswith("Rolinho"):   # Unity: RolinhosLinha.Criar recentra a caixa
        cx = 0.5 * (caixa[0] + caixa[1]); cy = 0.5 * (caixa[2] + caixa[3]); cz = 0.5 * (caixa[4] + caixa[5])
        for v in ob.data.vertices: v.co -= Vector((cx, cy, cz))
        meia = 0.5 * (caixa[1] - caixa[0])
    # andar de cada mão = os números do JogoCenasLoja.cs (medidos por t06_busca.py: malha da mão a 3 mm da malha da peça)
    aE, aD = ANDAR[nome]
    for sinal in SINAIS:
        chave = f"{nome}|X{'+' if sinal > 0 else '-'}"
        acao = bpy.data.actions.new("t06_" + chave.replace("|", "_")); acao.use_fake_user = True
        log = {"meia_mm": round(meia * 1000, 1), "andar_E_mm": round(aE * 1000, 1), "andar_D_mm": round(aD * 1000, 1), "giro_punho_ik": [0, 0], "falta_ik_mm": [0, 0]}
        mats = {}
        for f in range(0, 61):
            G.animation_data.action = acao_ap; sc.frame_set(f); upd()
            C, L, U = eixo_carretel()
            for l, dlt in (("Left", L * aE), ("Right", -L * aD)):
                falta, giro = braco(l, dlt)
                k = 0 if l == "Left" else 1
                log["giro_punho_ik"][k] = max(log["giro_punho_ik"][k], round(giro, 1)); log["falta_ik_mm"][k] = max(log["falta_ik_mm"][k], round(falta * 1000, 1))
            mats[f] = {pb.name: pb.matrix_basis.copy() for pb in G.pose.bones}
            X = L * sinal; Y = U; Z = X.cross(Y)
            mats[f]["__peca"] = Matrix.Translation(C + U * acima) @ Matrix((X, Y, Z)).transposed().to_4x4()
        G.animation_data.action = acao
        for f in range(0, 61):
            for pb in G.pose.bones:
                pb.matrix_basis = mats[f][pb.name]
                pb.keyframe_insert("location", frame=f)
                pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=f)
        # Biomecanica
        G.animation_data.action = None
        for pb in G.pose.bones: pb.matrix_basis.identity()
        upd()
        pior, fora = bio.conferir_acao(acao.name)
        log["bio"] = Biomecanica.resumo(pior, fora)
        log["bio_bracos"] = {k: v for k, v in sorted(pior.items()) if any(s in k for s in ("cotovelo", "punho", "ombro"))}
        # torção e malhas
        G.animation_data.action = acao
        TOR = {}; pior_m = {"Left": 9.0, "Right": 9.0}; dentro_peca = 0; dentro_tronco = 0; pior_tronco = 9.0; corpo_dentro = 0; pior_corpo = 9.0
        for f in range(0, 61, 3):
            sc.frame_set(f); upd()
            for l in ("Left", "Right"):
                for a, b in CADEIA[l]:
                    v = abs(torcao(a, b)); kk = b.replace(l, l[0] + "_")
                    TOR[kk] = max(TOR.get(kk, 0), round(v, 1))
            ob.matrix_world = mats[f]["__peca"]; upd()
            dg = bpy.context.evaluated_depsgraph_get(); me = M.evaluated_get(dg).to_mesh(); W = M.matrix_world
            vw = [W @ v.co for v in me.vertices]
            bvh = BVHTree.FromPolygons([ob.matrix_world @ v.co for v in ob.data.vertices], [tuple(p.vertices) for p in ob.data.polygons])
            for l in ("Left", "Right"):
                for i in MAO[l]:
                    r = bvh.find_nearest(vw[i], 0.05)
                    if r[0] is None: continue
                    ins = dentro(bvh, vw[i]); d = -r[3] if ins else r[3]
                    dentro_peca += ins; pior_m[l] = min(pior_m[l], d)
            tri = [tuple(p.vertices) for p in me.polygons if all(dono.get(x) in TRONCO for x in p.vertices)]
            bt = BVHTree.FromPolygons(vw, tri)
            for i in BRACO:
                r = bt.find_nearest(vw[i], 0.03)
                if r[0] is None: continue
                ins = dentro(bt, vw[i]); dentro_tronco += ins; pior_tronco = min(pior_tronco, -r[3] if ins else r[3])
            # peça × corpo (tronco/quadril/pernas/braços fora as mãos): menor distância e vértices do corpo dentro da peça
            for i, n in dono.items():
                if n.startswith(("LeftHand", "RightHand")): continue
                r = bvh.find_nearest(vw[i], 0.05)
                if r[0] is None: continue
                ins = dentro(bvh, vw[i]); corpo_dentro += ins; pior_corpo = min(pior_corpo, -r[3] if ins else r[3])
            M.evaluated_get(dg).to_mesh_clear()
        log["torcao_max"] = TOR
        log["mao_x_peca_menor_mm"] = {k: round(v * 1000, 1) for k, v in pior_m.items()}
        log["mao_dentro_peca_vertices"] = dentro_peca
        log["antebraco_mao_x_tronco_menor_mm"] = round(pior_tronco * 1000, 1); log["antebraco_mao_dentro_tronco"] = dentro_tronco
        log["corpo_sem_maos_x_peca_menor_mm"] = round(pior_corpo * 1000, 1); log["corpo_dentro_peca"] = corpo_dentro
        RES[chave] = log
    ob.hide_set(False)
G.animation_data.action = acao_ap; car.animation_data.action = car_acao; sc.frame_set(0)
json.dump(RES, open(RAIZ + r"\tools\pedidos_2026-11-26b\t06_rolinhos\blender\t06_conferencia.json", "w", encoding="utf-8"), ensure_ascii=False, indent=1)
result = RES
