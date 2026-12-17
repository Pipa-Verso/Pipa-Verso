# 16/10/2026 — Prólogo, quarto do adulto: o jogador SEGURA a fotografia da equipe com as duas mãos e olha para ela meio de
# longe (Eduardo: "ele tem que pegar com as mãos"). Pose em pé, relaxada, ciclo de 2 s com respiração leve.
# A foto (15 × 10,8 cm, a imagem aprovada) fica a ~38 cm dos olhos, um pouco abaixo, inclinada para o rosto.
# Pega pelas laterais curtas: POLEGAR na frente (lado da imagem), dedos ATRÁS; pulso reto (giro passa para o antebraço).
# Reaproveita os ajudantes da pose aprovada segurar_pipa (IK de 2 ossos, quadro da mão, pés no chão).
import bpy, bmesh, math, json, os
AQUI = "D:/Pipa Verse/Pipa-Verse/tools/historia/foto_maos"
from mathutils import Vector, Matrix, Quaternion
BASE = "D:/Pipa Verse/Pipa-Verse/tools/historia/foto_maos/base/segurar_pipa_aprovada_fonte.py"
g = {"SO_DEFINIR": True}
try: exec(compile(open(BASE, encoding="utf-8").read(), BASE, "exec"), g)
except RuntimeError as e:
    if str(e) != "SO_DEFINIR": raise
for k in ("G", "P", "Wm", "setW", "rotW", "ik2", "upd", "O", "F", "L", "U", "EIXO", "D_BOLA", "RF", "quadro_mao", "tornozelo_pitch",
          "tz_de", "fora_de", "HZ", "LAT_PE", "pulso", "MESH", "DONO"):
    globals()[k] = g[k]
velho = bpy.data.objects.get("pipa_loja_ref")
if velho:
    for c in list(velho.children): bpy.data.objects.remove(c, do_unlink=True)
    bpy.data.objects.remove(velho, do_unlink=True)
sc = bpy.context.scene
N = 60
W, H = 0.15, 0.15 * 920 / 1280          # foto com a borda de papel, como a imagem aprovada
DIST = 0.28                              # dos olhos até a foto
ABAIXO = 0.17                            # a foto fica abaixo da linha dos olhos
INCL = 22.0                              # topo da foto inclinado para longe (a foto olha para o rosto, que está acima)
PRM = json.load(open(os.path.join(AQUI, "pega_foto.json"))) if os.path.exists(
    os.path.join(AQUI, "pega_foto.json")) else {
    "Left": dict(t=-0.12, fora=0.050, atras=0.020, curva=(18, 22, 12), pol=(10, 15, 15), giro=0.0),
    "Right": dict(t=-0.12, fora=0.050, atras=0.020, curva=(18, 22, 12), pol=(10, 15, 15), giro=0.0)}

def olhos():
    return P("Head") + U * 0.075 + F * 0.085

def foto_matriz(fr):
    """+X da foto = direita de quem olha, +Y = cima da imagem, +Z = para longe do rosto (as costas da foto)"""
    fase = 2 * math.pi * fr / N
    eixo_x = -L; eixo_z = Quaternion(L, math.radians(-INCL)) @ F; eixo_y = eixo_z.cross(eixo_x).normalized()
    eixo_z = eixo_x.cross(eixo_y).normalized()
    R = Matrix((eixo_x, eixo_y, eixo_z)).transposed()
    R = Quaternion(F, math.radians(1.2) * math.sin(fase + 0.6)).to_matrix() @ R
    M = R.to_4x4()
    M.translation = olhos() + F * DIST - U * (ABAIXO - 0.004 * math.sin(fase))
    return M

def eixos(M):
    R = M.to_3x3(); return [Vector(R.col[k]).normalized() for k in range(3)]

def colocar_mao(l, Mp, prm):
    Xk, Yk, Zk = eixos(Mp)
    lado = -1.0 if l == "Left" else 1.0                 # mão esquerda na lateral esquerda da imagem (−X)
    E = Mp @ Vector((lado * W / 2, prm["t"] * H, 0))    # ponto da borda pego
    n_in = -Xk * lado                                   # da borda para o miolo da foto
    alvo = E - n_in * prm["fora"] + Zk * prm["atras"]   # punho fora da borda e um pouco atrás da foto
    sh = P(l + "Arm"); fora = fora_de(l)
    eixo = (alvo - sh).normalized()
    polo0 = sh - U * 0.35 + fora * 0.25 - F * 0.05
    polo = sh + Quaternion(eixo, math.radians(prm["giro"])) @ (polo0 - sh)
    ik2(l + "Arm", l + "ForeArm", l + "Hand", alvo, polo)
    # dedos atrás da foto: para o miolo, para longe do rosto (diagonal, como quem segura um cartão) e um pouco para cima
    dedos = (n_in * prm.get("min", 0.6) + Zk * prm.get("mz", 0.6) + Yk * prm.get("my", 0.2)).normalized()
    palma = -Zk                                         # palma virada para as costas da foto (para o rosto)
    palma = (palma - dedos * palma.dot(dedos)).normalized()
    Rm = quadro_mao(l, dedos, palma)
    def por_mao():
        Mh2 = Wm(l + "Hand"); Rn = Rm.to_4x4(); Rn.translation = Mh2.translation; setW(l + "Hand", Rn @ Matrix.Diagonal(Mh2.to_scale().to_4d()))
    por_mao()
    for _ in range(2):
        Rf = Wm(l + "ForeArm").to_3x3().normalized(); q = (Rf.inverted() @ Wm(l + "Hand").to_3x3().normalized()).to_quaternion()
        tw = 2 * math.atan2(q.y, q.w)
        eixo_ante = (P(l + "Hand") - P(l + "ForeArm")).normalized()
        rotW(l + "ForeArm", Quaternion(eixo_ante, tw)); por_mao()
    c1, c2, c3 = prm["curva"]
    for d in ("Index", "Middle", "Ring", "Pinky"):
        for k, ang in ((1, c1), (2, c2), (3, c3)):
            pb = G.pose.bones[f"{l}Hand{d}{k}"]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = (math.radians(ang), 0, 0)
    pt = prm["pol"]
    pb = G.pose.bones[f"{l}HandThumb1"]; pb.rotation_mode = 'XYZ'
    pb.rotation_euler = tuple(math.radians(x) for x in (pt[0], prm.get("poly", 0), prm.get("polz", 0)))
    for k, ang in ((2, pt[1]), (3, pt[2])):
        pb = G.pose.bones[f"{l}HandThumb{k}"]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = (math.radians(ang), 0, 0)
    upd()

def contato(l, Mp):
    """(arestas da mão que atravessam a foto, vértices de dedo atrás da foto, vértices do polegar na frente)"""
    dg = bpy.context.evaluated_depsgraph_get(); me = MESH.evaluated_get(dg).to_mesh(); Wmx = MESH.matrix_world; inv = Mp.inverted()
    loc = {i: inv @ (Wmx @ v.co) for i, v in enumerate(me.vertices) if DONO[i].startswith(l + "Hand")}
    dentro = lambda x, y: abs(x) <= W / 2 and abs(y) <= H / 2
    cruz = 0
    for e in me.edges:
        a, b = e.vertices
        if a in loc and b in loc:
            pa, pb_ = loc[a], loc[b]
            if (pa.z > 0) != (pb_.z > 0):
                t = pa.z / (pa.z - pb_.z)
                if dentro(pa.x + (pb_.x - pa.x) * t, pa.y + (pb_.y - pa.y) * t): cruz += 1
    atras = sum(1 for i, q in loc.items() if dentro(q.x, q.y) and 0 < q.z < 0.015 and DONO[i].startswith(tuple(l + "Hand" + d for d in ("Index", "Middle", "Ring", "Pinky"))))
    frente = sum(1 for i, q in loc.items() if dentro(q.x, q.y) and -0.015 < q.z < 0 and DONO[i].startswith(l + "HandThumb"))
    MESH.evaluated_get(dg).to_mesh_clear()
    return cruz, atras, frente

def pose(fr):
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd()
    fase = 2 * math.pi * fr / N
    Mh = Wm("Hips"); Mh.translation = O + U * (HZ + 0.003 * math.sin(fase) - O.z); setW("Hips", Mh)
    for b in ("Spine", "Spine1", "Spine2"): rotW(b, Quaternion(EIXO, math.radians(-(1.0 + 0.5 * math.sin(fase)))))
    rotW("Neck", Quaternion(EIXO, math.radians(-9.0)))     # olhando para baixo, para a foto
    rotW("Head", Quaternion(EIXO, math.radians(-8.0)))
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
    Mp = foto_matriz(fr)
    for l in ("Left", "Right"): colocar_mao(l, Mp, PRM[l])
    return Mp

def criar_foto():
    velho = bpy.data.objects.get("foto_ref")
    if velho: bpy.data.objects.remove(velho, do_unlink=True)
    me = bpy.data.meshes.new("foto_ref")
    bm = bmesh.new()
    vs = [bm.verts.new((x * W / 2, y * H / 2, 0)) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    f = bm.faces.new(vs); uv = bm.loops.layers.uv.new()
    for lp, (u, v) in zip(f.loops, ((0, 0), (1, 0), (1, 1), (0, 1))): lp[uv].uv = (u, v)   # vista de +Z (frente da foto): imagem direita
    bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new("foto_ref", me); sc.collection.objects.link(ob)
    mat = bpy.data.materials.get("foto_equipe_ref") or bpy.data.materials.new("foto_equipe_ref"); mat.use_nodes = True
    nt = mat.node_tree; bsdf = nt.nodes.get("Principled BSDF")
    img = bpy.data.images.load(r"D:\Pipa Verse\Pipa-Verse\tools\historia\foto_equipe\foto_equipe_APROVADO_2026-10-16.png", check_existing=True)
    tx = nt.nodes.new("ShaderNodeTexImage"); tx.image = img; nt.links.new(tx.outputs["Color"], bsdf.inputs["Base Color"])
    me.materials.append(mat)
    return ob

foto = criar_foto()
NOME = "segurar_foto"
old = bpy.data.actions.get(NOME)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new(NOME); acao.use_fake_user = True; G.animation_data.action = acao
foto.animation_data_clear()
rel, rel_cab, piores = [], [], {}
for fr in range(N):
    Mp = pose(fr)
    for pb in G.pose.bones:
        if pb.name.endswith("Bind"): continue
        pb.keyframe_insert("location", frame=fr)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=fr)
    foto.matrix_world = Mp; foto.keyframe_insert("location", frame=fr); foto.keyframe_insert("rotation_euler", frame=fr)
    if fr % 15 == 0:
        for l in ("Left", "Right"):
            cz, at, fr_ = contato(l, Mp); tw, dob = pulso(l)
            k = piores.setdefault(l, [0, 9999, 9999, 0, 0]); k[0] = max(k[0], cz); k[1] = min(k[1], at); k[2] = min(k[2], fr_); k[3] = max(k[3], tw); k[4] = max(k[4], dob)
    Mo = Matrix((-L, U, F)).transposed().to_4x4(); Mo.translation = O
    loc, q, s = (Mo.inverted() @ Mp).decompose()
    rel.append(dict(pos=[round(loc.x, 5), round(loc.y, 5), round(loc.z, 5)], rot=[round(q.x, 6), round(q.y, 6), round(q.z, 6), round(q.w, 6)]))
    rel_cab.append([round(c, 5) for c in (Mo.inverted() @ olhos())])
sc.frame_start = 0; sc.frame_end = N - 1; sc.frame_set(0)
json.dump(dict(acao=NOME, quadros=N, largura_m=W, altura_m=H, quadros_foto=rel, olhos=rel_cab),
          open(os.path.join(AQUI, "foto_na_mao.json"), "w"))
for l, (cz, at, fr_, tw, dob) in piores.items():
    print(f"{l}: atravessa={cz} dedos_atras={at} polegar_frente={fr_} pulso torção={tw:.0f}° dobra={dob:.0f}°")
print(NOME, N, "quadros")
