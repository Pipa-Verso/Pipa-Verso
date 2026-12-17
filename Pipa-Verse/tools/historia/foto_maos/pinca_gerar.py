# gera a ação segurar_foto (pinça polegar + indicador), confere e exporta o referencial da foto para o Unity
import json
AQUI = "D:/Pipa Verse/Pipa-Verse/tools/historia/foto_maos"
exec(open(AQUI + "/segurar_foto_pinca.py", encoding="utf-8").read())
foto = criar_foto()
for FOLGA in (0.0065, 0.0075, 0.0085, 0.0095):
    x, e = buscar2(0)
    cz = contato(M_, pose2(0, x))[0]
    print("folga %.1f mm: pontas %.1f mm, pulso dobra %.0f° torção %.0f°, palma %.0f°, atravessa %d" % (FOLGA * 1000, e[1] * 1000, e[2], e[3], x[0], cz))
    if cz == 0: break
json.dump(x, open(AQUI + "/pinca.json", "w"))
print("busca:", [round(v, 4) for v in x], "erro pontas %.1f mm" % (e[1] * 1000), "pulso %.0f°" % e[2])
NOME = "segurar_foto"
old = bpy.data.actions.get(NOME)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new(NOME); acao.use_fake_user = True; G.animation_data.action = acao
foto.animation_data_clear()
rel, rel_cab, pior_e, pior_dob, cru = [], [], 0, 0, 0
for fr in range(N):
    Mp = pose2(fr, x)
    _, ee, dob, _tw = erro2(M_, Mp); pior_e = max(pior_e, ee); pior_dob = max(pior_dob, dob)
    for pb in G.pose.bones:
        if pb.name.endswith("Bind"): continue
        pb.keyframe_insert("location", frame=fr)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=fr)
    foto.matrix_world = Mp; foto.keyframe_insert("location", frame=fr); foto.keyframe_insert("rotation_euler", frame=fr)
    if fr % 15 == 0: cru = max(cru, contato(M_, Mp)[0])
    Mo = Matrix((-L, U, F)).transposed().to_4x4(); Mo.translation = O
    loc, q, s = (Mo.inverted() @ Mp).decompose()
    rel.append(dict(pos=[round(loc.x, 5), round(loc.y, 5), round(loc.z, 5)], rot=[round(q.x, 6), round(q.y, 6), round(q.z, 6), round(q.w, 6)]))
    rel_cab.append([round(c, 5) for c in (Mo.inverted() @ olhos())])
sc.frame_start = 0; sc.frame_end = N - 1; sc.frame_set(0)
json.dump(dict(acao=NOME, quadros=N, largura_m=W, altura_m=H, quadros_foto=rel, olhos=rel_cab), open(AQUI + "/foto_na_mao.json", "w"))
print("CONFERIDOR: pontas dos dedos até o papel (pior quadro) %.1f mm, pulso %.0f°, mão atravessando o papel: %d arestas" % (pior_e * 1000, pior_dob, cru))
