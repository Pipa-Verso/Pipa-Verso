# 16/10/2026 — Eduardo: "a foto tem que ficar bem de frente para o rosto, centralizada e não apontada para a direita".
# A pega (dedos + foto na pinça) é a mesma; agora a FOTO é posta centralizada na linha dos olhos, de frente e reta, e a mão
# (que leva a foto presa) é calculada a partir dela: mão = foto × pega⁻¹. O braço vai até a mão; busca a maior distância
# que o braço alcança com o pulso dentro da lei.
import json
AQUI = "D:/Pipa Verse/Pipa-Verse/tools/historia/foto_maos"
_s = open(AQUI + "/pinca5_gerar.py", encoding="utf-8").read()
exec(_s.split("v = json.load(open(AQUI + \"/pinca5.json\"))")[0])
v = json.load(open(AQUI + "/pinca5.json"))
REL_T = REL @ Matrix.Translation((v[1], v[2], v[0]))      # foto no referencial da mão, com o ajuste do contato
DEDOS = [0, 0, 0, v[3], v[4], v[5], v[6]]

def foto_centro(fr, dist, desce):
    fase = 2 * math.pi * fr / N
    o = olhos()
    c = o + F * dist - U * (desce - 0.004 * math.sin(fase))
    z = (o - c).normalized()                                # a imagem olha direto para os olhos
    y = U - z * U.dot(z); y.normalize(); x = y.cross(z).normalized()
    M = Matrix((x, y, z)).transposed().to_4x4(); M.translation = c
    return M

def montar6(fr, dist, desce):
    corpo3(fr)
    Mf = foto_centro(fr, dist, desce)
    Mh = Mf @ REL_T.inverted()                               # mão que segura a foto ali
    l = M_; sh = P(l + "Arm"); polo = sh - U * 0.35 + fora_de(l) * 0.25 - F * 0.05
    ik2(l + "Arm", l + "ForeArm", l + "Hand", Mh.translation, polo)
    Mh2 = Wm(l + "Hand"); Rn = Mh.to_3x3().normalized().to_4x4(); Rn.translation = Mh2.translation
    setW(l + "Hand", Rn @ Matrix.Diagonal(Mh2.to_scale().to_4d()))
    pinca_formar(l, DEDOS); upd()
    erro = (Wm(l + "Hand").translation - Mh.translation).length   # o braço não alcançou?
    return Wm(l + "Hand") @ REL_T, erro

melhor = None
for dist in [0.36 - 0.01 * k for k in range(15)]:
    for desce in (0.08, 0.11, 0.14, 0.17, 0.20):
        Mp, err = montar6(0, dist, desce)
        tw, dob = pulso(M_)
        ok = err < 0.003 and dob <= 65 and tw <= 15
        if ok and (melhor is None or dist > melhor[0] or (dist == melhor[0] and dob < melhor[3])): melhor = (dist, desce, err, dob, tw)
    if melhor and melhor[0] > dist + 0.005: break
if melhor is None: raise SystemExit("o braço não alcança nenhuma posição centralizada com o pulso dentro da lei")
DIST6, DESCE6 = melhor[0], melhor[1]
t, i, c = medir(montar6(0, DIST6, DESCE6)[0])
print("foto centralizada a %.0f cm dos olhos, %.0f cm abaixo; pulso dobra %.0f° torção %.0f°; polegar %.1f mm, indicador %.1f mm, atravessando %d"
      % (DIST6 * 100, DESCE6 * 100, melhor[3], melhor[4], t * 1000, i * 1000, c))
json.dump([DIST6, DESCE6], open(AQUI + "/pinca6.json", "w"))
NOME = "segurar_foto"
old = bpy.data.actions.get(NOME)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new(NOME); acao.use_fake_user = True; G.animation_data.action = acao
foto.animation_data_clear()
rel, rel_cab, pior = [], [], (0, 0, 0, 0)
for fr in range(N):
    Mp, err = montar6(fr, DIST6, DESCE6)
    for pb in G.pose.bones:
        if pb.name.endswith("Bind"): continue
        pb.keyframe_insert("location", frame=fr)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=fr)
    foto.matrix_world = Mp; foto.keyframe_insert("location", frame=fr); foto.keyframe_insert("rotation_euler", frame=fr)
    if fr % 10 == 0:
        t, i, c = medir(Mp); pior = (max(pior[0], t), max(pior[1], i), max(pior[2], c), max(pior[3], err))
    Mo = Matrix((-L, U, F)).transposed().to_4x4(); Mo.translation = O
    loc, q, s = (Mo.inverted() @ Mp).decompose()
    rel.append(dict(pos=[round(loc.x, 5), round(loc.y, 5), round(loc.z, 5)], rot=[round(q.x, 6), round(q.y, 6), round(q.z, 6), round(q.w, 6)]))
    rel_cab.append([round(c, 5) for c in (Mo.inverted() @ olhos())])
sc.frame_start = 0; sc.frame_end = N - 1; sc.frame_set(0)
json.dump(dict(acao=NOME, quadros=N, largura_m=W, altura_m=H, quadros_foto=rel, olhos=rel_cab), open(AQUI + "/foto_na_mao.json", "w"))
Mp0, _ = montar6(0, DIST6, DESCE6); o = olhos(); zf = Vector(Mp0.to_3x3().col[2]).normalized()
print("CONFERIDOR (todos os quadros): polegar ≤ %.1f mm, indicador ≤ %.1f mm do papel, atravessando ≤ %d, mão fora do lugar ≤ %.1f mm; foto→olhos %.1f° (de frente), desvio lateral %.1f cm"
      % (pior[0] * 1000, pior[1] * 1000, pior[2], pior[3] * 1000, math.degrees(zf.angle((o - Mp0.translation).normalized())), (Mp0.translation - o).dot(-L) * 100))
